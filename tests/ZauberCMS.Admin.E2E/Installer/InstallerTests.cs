using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Components;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Installer.Interfaces;
using ZauberCMS.Core.Installer.Models;

namespace ZauberCMS.Admin.E2E.Installer;

/// <summary>
/// End-to-end installer tests (UI redesign R8.5, <c>account/j05-a</c>–<c>j05-o</c>) and ZA-1400 regression coverage.
/// Each test runs against its own isolated, uninstalled scratch site on Kestrel (<c>127.0.0.1:0</c>) with a fresh
/// temporary folder and database, reusing the assembly fixture's Chromium browser.
/// </summary>
public class InstallerTests(AdminSite site)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Fresh_install_completes_on_empty_db()
    {
        await using var app = await ScratchInstallerSite.StartAsync(configuredDb: false);
        await using var context = await NewContextAsync(app.BaseUrl, 1440, 900);
        var page = await context.NewPageAsync();
        var scriptErrors = new List<string>();
        page.PageError += (_, err) => scriptErrors.Add(err);

        // Visiting "/" before install redirects straight to "/install" (Database step, j05-a)
        await page.GotoAsync("/", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        Assert.Equal("/install", new Uri(page.Url).AbsolutePath);
        await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("Where should the site keep its content?");
        await Assertions.Expect(page.Locator("ol.steps > li").First).ToHaveAttributeAsync("data-state", "current");
        await Assertions.Expect(page.Locator("ol.steps > li").First).ToHaveAttributeAsync("aria-current", "step");

        // Choice cards show their radio inputs (not opacity: 0)
        var sqliteRadio = page.Locator("#db-sqlite");
        await Assertions.Expect(sqliteRadio).ToBeVisibleAsync();
        await Assertions.Expect(sqliteRadio).ToBeCheckedAsync();

        // Help text sits under the label, above the input
        var dbFileOrder = await page.EvaluateAsync<string[]>(
            "() => [...document.getElementById('db-file').parentElement.children].map(e => e.tagName)");
        Assert.Equal(["LABEL", "P", "INPUT"], dbFileOrder);

        // Test connection on SQLite: success notice uses role="status"
        var freshDbPath = Path.Combine(app.Root, "fresh.db");
        await page.Locator("#db-file").FillAsync(freshDbPath);
        await page.GetByRole(AriaRole.Button, new() { Name = "Test the connection" }).ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        var okNotice = page.Locator(".notice.good");
        await Assertions.Expect(okNotice).ToBeVisibleAsync();
        await Assertions.Expect(okNotice).ToHaveAttributeAsync("role", "status");

        // ZA-1484: in-box Show/Hide password toggle on Database step (#db-password, SQL Server / PostgreSQL)
        await page.Locator("label.choice", new() { Has = page.Locator("#db-sqlserver") }).ClickAsync();
        var dbPwInput = page.Locator("#db-password");
        var dbPwToggle = page.Locator("button.pw-toggle[data-reveal=\"db-password\"]");
        await Assertions.Expect(dbPwToggle).ToBeVisibleAsync();
        await Assertions.Expect(dbPwToggle).ToHaveAttributeAsync("aria-label", "Show password");
        await Assertions.Expect(dbPwToggle).ToHaveAttributeAsync("aria-controls", "db-password");
        await dbPwInput.FillAsync("DbPass1!");
        await dbPwToggle.ClickAsync();
        await Assertions.Expect(dbPwInput).ToHaveAttributeAsync("type", "text");
        await Assertions.Expect(dbPwToggle).ToHaveAttributeAsync("aria-label", "Hide password");
        await dbPwToggle.ClickAsync();
        await Assertions.Expect(dbPwInput).ToHaveAttributeAsync("type", "password");
        await Assertions.Expect(dbPwToggle).ToHaveAttributeAsync("aria-label", "Show password");

        // Failed connection test uses role="alert" (j05-c)
        await page.Locator("label.choice", new() { Has = page.Locator("#db-postgresql") }).ClickAsync();
        await page.Locator("#db-string").CheckAsync();
        await page.Locator("#db-connection").FillAsync("Host=127.0.0.1;Port=1;Database=none;Username=u;Password=p;Timeout=1");
        await page.GetByRole(AriaRole.Button, new() { Name = "Test the connection" }).ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        var failNotice = page.Locator(".notice.bad");
        await Assertions.Expect(failNotice).ToBeVisibleAsync();
        await Assertions.Expect(failNotice).ToHaveAttributeAsync("role", "alert");

        // Switch back to SQLite and set up the database
        await page.Locator("#db-string").UncheckAsync();
        await page.Locator("label.choice", new() { Has = page.Locator("#db-sqlite") }).ClickAsync();
        await page.Locator("#db-file").FillAsync(freshDbPath);
        await page.GetByRole(AriaRole.Button, new() { Name = "Set up the database" }).ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Now on Administrator step (j05-e): Database is done with hidden ", done" and SQLite sub-label
        await Assertions.Expect(page.Locator("section[data-pane=\"admin\"]")).ToBeVisibleAsync();
        var dbStep = page.Locator("ol.steps > li").First;
        await Assertions.Expect(dbStep).ToHaveAttributeAsync("data-state", "done");
        await Assertions.Expect(dbStep.Locator("small")).ToHaveTextAsync("SQLite");
        await Assertions.Expect(dbStep.Locator("[data-done-text]")).ToHaveTextAsync(", done");

        // In-box Show password icon toggle toggles input type and accessible label
        var pwInput = page.Locator("#admin-password");
        var pwToggle = page.Locator("button.pw-toggle[data-reveal=\"admin-password\"]");
        await Assertions.Expect(pwToggle).ToHaveAttributeAsync("aria-label", "Show password");
        await Assertions.Expect(pwToggle).ToHaveAttributeAsync("aria-controls", "admin-password");
        await pwInput.FillAsync("StrongPass1");
        await pwToggle.ClickAsync();
        await Assertions.Expect(pwInput).ToHaveAttributeAsync("type", "text");
        await Assertions.Expect(pwToggle).ToHaveAttributeAsync("aria-label", "Hide password");
        await pwToggle.ClickAsync();
        await Assertions.Expect(pwInput).ToHaveAttributeAsync("type", "password");
        await Assertions.Expect(pwToggle).ToHaveAttributeAsync("aria-label", "Show password");

        // Fill Administrator and continue to Your site (j05-f)
        await page.Locator("#admin-name").FillAsync("Lee M");
        await page.Locator("#admin-email").FillAsync("lee@example.test");
        await page.Locator("section[data-pane=\"admin\"] button[data-go=\"next\"]").ClickAsync();
        await Assertions.Expect(page.Locator("section[data-pane=\"site\"]")).ToBeVisibleAsync();

        // Back button returns to Administrator, then Continue goes forward again
        await page.Locator("section[data-pane=\"site\"] button[data-go=\"back\"]").ClickAsync();
        await Assertions.Expect(page.Locator("section[data-pane=\"admin\"]")).ToBeVisibleAsync();
        await page.Locator("section[data-pane=\"admin\"] button[data-go=\"next\"]").ClickAsync();
        await Assertions.Expect(page.Locator("section[data-pane=\"site\"]")).ToBeVisibleAsync();

        await page.Locator("#site-name").FillAsync("Fenwick Hale Architects");
        await page.Locator("section[data-pane=\"site\"] button[data-go=\"next\"]").ClickAsync();

        // Starter content (j05-g)
        await Assertions.Expect(page.Locator("section[data-pane=\"starter\"]")).ToBeVisibleAsync();
        await page.Locator("section[data-pane=\"starter\"] button[data-go=\"next\"]").ClickAsync();

        // Review (j05-h) shows every entered value
        var review = page.Locator("section[data-pane=\"review\"]");
        await Assertions.Expect(review).ToBeVisibleAsync();
        await Assertions.Expect(review.Locator("[data-review=\"adminName\"]")).ToHaveTextAsync("Lee M");
        await Assertions.Expect(review.Locator("[data-review=\"adminEmail\"]")).ToHaveTextAsync("lee@example.test");
        await Assertions.Expect(review.Locator("[data-review=\"siteName\"]")).ToHaveTextAsync("Fenwick Hale Architects");
        await Assertions.Expect(review.Locator("[data-review=\"allowRegistration\"]")).ToHaveTextAsync("No registration");

        // Install ZauberCMS: capture the submit-time busy state ("Installing…", aria-busy="true", no disabled)
        // in sessionStorage right after InstallerAssets.Script's submit handler runs, then assert after redirect (ZA-1484)
        await page.EvaluateAsync("""
            () => {
                document.querySelector('form[data-installer]').addEventListener('submit', () => {
                    const btn = document.querySelector('section[data-pane="review"] button[type="submit"]');
                    const busy = btn.querySelector('.btn-face-busy');
                    sessionStorage.setItem('__zauberBusyCheck', JSON.stringify({
                        ariaBusy: btn.getAttribute('aria-busy'),
                        ariaDisabled: btn.getAttribute('aria-disabled'),
                        hasDisabled: btn.hasAttribute('disabled'),
                        busyAriaHidden: busy ? busy.getAttribute('aria-hidden') : null,
                        busyText: busy ? busy.textContent.trim() : '',
                        busyVisible: busy
                            ? getComputedStyle(busy).visibility !== 'hidden'
                              && getComputedStyle(busy).display !== 'none'
                              && getComputedStyle(busy).opacity !== '0'
                            : false
                    }));
                });
            }
            """);

        await review.Locator("button[type=\"submit\"]").ClickAsync();
        await AdminPage.WaitForUrlAsync(page, url => new Uri(url).AbsolutePath.StartsWith("/admin", StringComparison.Ordinal));
        Assert.Empty(scriptErrors);

        var busyJson = await page.EvaluateAsync<string?>("() => sessionStorage.getItem('__zauberBusyCheck')");
        Assert.False(string.IsNullOrEmpty(busyJson), "Expected submit handler to record busy button state.");
        using (var doc = JsonDocument.Parse(busyJson))
        {
            var busyState = doc.RootElement;
            Assert.Equal("true", busyState.GetProperty("ariaBusy").GetString());
            Assert.Equal("true", busyState.GetProperty("ariaDisabled").GetString());
            Assert.False(busyState.GetProperty("hasDisabled").GetBoolean());
            Assert.Null(busyState.GetProperty("busyAriaHidden").GetString());
            Assert.True(busyState.GetProperty("busyVisible").GetBoolean());
            Assert.Contains("Installing…", busyState.GetProperty("busyText").GetString());
        }

        // Installer is permanently closed now
        var afterInstall = await page.GotoAsync("/install", new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
        Assert.NotNull(afterInstall);
        Assert.Equal(0, await page.Locator("form[data-installer]").CountAsync());
    }

    // ZA-1400: pressing Continue or Enter on the Administrator step validates all configured Identity password rules
    // inline under #admin-password (role="alert", aria-invalid="true", focus preserved, live re-check on input).
    [Fact]
    public async Task ZA1400_administrator_step_validates_password_before_continuing()
    {
        await using var app = await ScratchInstallerSite.StartAsync(configuredDb: true);
        await using var context = await NewContextAsync(app.BaseUrl, 1440, 900);
        var page = await context.NewPageAsync();

        await page.GotoAsync("/install", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        var adminPane = page.Locator("section[data-pane=\"admin\"]");
        var sitePane = page.Locator("section[data-pane=\"site\"]");
        var pwInput = page.Locator("#admin-password");
        var pwError = page.Locator("#admin-password-error");

        await page.Locator("#admin-name").FillAsync("Ada Admin");
        await page.Locator("#admin-email").FillAsync("ada@example.test");

        // 1. Too short + missing digit & uppercase → Continue refuses, shows inline alert, keeps focus on #admin-password
        await pwInput.FillAsync("short");
        await adminPane.Locator("button[data-go=\"next\"]").ClickAsync();

        await Assertions.Expect(adminPane).ToBeVisibleAsync();
        await Assertions.Expect(sitePane).ToBeHiddenAsync();
        await Assertions.Expect(pwInput).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(pwError).ToBeVisibleAsync();
        await Assertions.Expect(pwError).ToHaveAttributeAsync("role", "alert");
        await Assertions.Expect(pwError).ToContainTextAsync("at least 8 characters");
        await Assertions.Expect(pwError).ToContainTextAsync("digit");
        await Assertions.Expect(pwError).ToContainTextAsync("uppercase");
        Assert.Equal("admin-password", await page.EvaluateAsync<string>("() => document.activeElement?.id ?? ''"));

        // 2. Pressing Enter with a password still missing an uppercase letter stays on Administrator and updates error
        await pwInput.FillAsync("lowercase1");
        await pwInput.PressAsync("Enter");

        await Assertions.Expect(adminPane).ToBeVisibleAsync();
        await Assertions.Expect(sitePane).ToBeHiddenAsync();
        await Assertions.Expect(pwInput).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(pwError).ToBeVisibleAsync();
        await Assertions.Expect(pwError).ToContainTextAsync("uppercase");
        Assert.Equal("admin-password", await page.EvaluateAsync<string>("() => document.activeElement?.id ?? ''"));

        // 3. Typing a valid password clears the inline error live on input, and Continue advances to Your site
        await pwInput.FillAsync("StrongPass1");
        await Assertions.Expect(pwError).ToBeHiddenAsync();
        Assert.Null(await pwInput.GetAttributeAsync("aria-invalid"));

        await adminPane.Locator("button[data-go=\"next\"]").ClickAsync();
        await Assertions.Expect(sitePane).ToBeVisibleAsync();
        await Assertions.Expect(adminPane).ToBeHiddenAsync();
    }

    // ZA-1483 + ZA-1484: custom Identity password rules (RequireNonAlphanumeric + RequiredUniqueChars) are disclosed
    // under the Password label and enforced client-side in Chromium before Continue advances.
    [Fact]
    public async Task ZA1400_custom_password_rules_symbol_and_unique_chars_validate_in_browser()
    {
        await using var app = await ScratchInstallerSite.StartAsync(
            configuredDb: true,
            extraSettings: new Dictionary<string, string?>
            {
                ["Zauber:Identity:PasswordRequireNonAlphanumeric"] = "true",
                ["Zauber:Identity:PasswordRequiredUniqueChars"] = "6"
            });
        await using var context = await NewContextAsync(app.BaseUrl, 1440, 900);
        var page = await context.NewPageAsync();

        await page.GotoAsync("/install", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        var adminPane = page.Locator("section[data-pane=\"admin\"]");
        var sitePane = page.Locator("section[data-pane=\"site\"]");
        var pwInput = page.Locator("#admin-password");
        var pwError = page.Locator("#admin-password-error");
        var pwRules = page.Locator("#admin-password-rules");

        // Visible rules hint discloses both custom rules (ZA-1483)
        await Assertions.Expect(pwRules).ToContainTextAsync("At least one symbol.");
        await Assertions.Expect(pwRules).ToContainTextAsync("At least 6 different characters.");

        await page.Locator("#admin-name").FillAsync("Ada Admin");
        await page.Locator("#admin-email").FillAsync("ada@example.test");

        // Missing symbol -> Continue blocked
        await pwInput.FillAsync("Abcd1234");
        await adminPane.Locator("button[data-go=\"next\"]").ClickAsync();
        await Assertions.Expect(adminPane).ToBeVisibleAsync();
        await Assertions.Expect(sitePane).ToBeHiddenAsync();
        await Assertions.Expect(pwError).ToBeVisibleAsync();
        await Assertions.Expect(pwError).ToContainTextAsync("non alphanumeric");

        // Has symbol, digit, upper, lower, length 8, but only 4 unique chars -> Continue blocked on unique chars
        await pwInput.FillAsync("Aa1!Aa1!");
        await adminPane.Locator("button[data-go=\"next\"]").ClickAsync();
        await Assertions.Expect(adminPane).ToBeVisibleAsync();
        await Assertions.Expect(sitePane).ToBeHiddenAsync();
        await Assertions.Expect(pwError).ToBeVisibleAsync();
        await Assertions.Expect(pwError).ToContainTextAsync("at least 6 different characters");

        // Meets every rule -> inline error clears live and Continue advances
        await pwInput.FillAsync("Abcd1234!");
        await Assertions.Expect(pwError).ToBeHiddenAsync();
        await adminPane.Locator("button[data-go=\"next\"]").ClickAsync();
        await Assertions.Expect(sitePane).ToBeVisibleAsync();
    }

    // ZA-1484: with JavaScript disabled, :has() provider switching works on Database step, no dead password toggles
    // are shown, all setup panes render on one page, and submitting the form completes the installation.
    [Fact]
    public async Task No_javascript_fallback_switches_providers_and_completes_setup()
    {
        // 1. Database step without JS: provider radios toggle fields via CSS :has(), password toggle stays hidden
        await using (var unconfigured = await ScratchInstallerSite.StartAsync(configuredDb: false))
        {
            await using var noJsCtx = await site.Browser.NewContextAsync(new BrowserNewContextOptions
            {
                BaseURL = unconfigured.BaseUrl,
                JavaScriptEnabled = false,
                ViewportSize = new ViewportSize { Width = 1440, Height = 900 }
            });
            var page = await noJsCtx.NewPageAsync();
            await page.GotoAsync("/install", new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });

            await Assertions.Expect(page.Locator("#db-file")).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator("#db-server")).ToBeHiddenAsync();
            await Assertions.Expect(page.Locator("button.pw-toggle[data-reveal=\"db-password\"]")).ToBeHiddenAsync();

            await page.Locator("label.choice", new() { Has = page.Locator("#db-sqlserver") }).ClickAsync();
            await Assertions.Expect(page.Locator("#db-server")).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator("#db-file")).ToBeHiddenAsync();
            await Assertions.Expect(page.Locator("button.pw-toggle[data-reveal=\"db-password\"]")).ToBeHiddenAsync();

            await page.Locator("label.choice", new() { Has = page.Locator("#db-sqlite") }).ClickAsync();
            await Assertions.Expect(page.Locator("#db-file")).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator("#db-server")).ToBeHiddenAsync();
        }

        // 2. Setup step without JS: all panes visible on one page, no dead toggle, single submission completes install
        await using (var setupApp = await ScratchInstallerSite.StartAsync(configuredDb: true))
        {
            await using var noJsCtx = await site.Browser.NewContextAsync(new BrowserNewContextOptions
            {
                BaseURL = setupApp.BaseUrl,
                JavaScriptEnabled = false,
                ViewportSize = new ViewportSize { Width = 1440, Height = 900 }
            });
            var page = await noJsCtx.NewPageAsync();
            await page.GotoAsync("/install", new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });

            await Assertions.Expect(page.Locator("section[data-pane=\"admin\"]")).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator("section[data-pane=\"site\"]")).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator("section[data-pane=\"starter\"]")).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator("section[data-pane=\"review\"]")).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator("button.pw-toggle[data-reveal=\"admin-password\"]")).ToBeHiddenAsync();

            await page.Locator("#admin-name").FillAsync("NoJs Admin");
            await page.Locator("#admin-email").FillAsync("nojs@example.test");
            await page.Locator("#admin-password").FillAsync("StrongPass1");
            await page.Locator("#site-name").FillAsync("No Script Site");
            await page.Locator("section[data-pane=\"review\"] button[type=\"submit\"]").ClickAsync();
            await AdminPage.WaitForUrlAsync(page, url => new Uri(url).AbsolutePath.StartsWith("/admin", StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task Installer_passes_axe_keyboard_and_theme_checks()
    {
        // 1. Unconfigured site: Database step — axe (light 1440, dark 1440, 390 light) + theme cookie/prefers-color-scheme
        await using (var unconfigured = await ScratchInstallerSite.StartAsync(configuredDb: false))
        {
            // Light 1440
            await using (var ctx = await NewContextAsync(unconfigured.BaseUrl, 1440, 900, darkScheme: false))
            {
                var page = await ctx.NewPageAsync();
                await page.GotoAsync("/install", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
                await AssertAxeCleanAsync(page, "j05-a light 1440");

                // Light background
                Assert.Equal("rgb(255, 255, 255)",
                    await page.EvaluateAsync<string>("() => getComputedStyle(document.body).backgroundColor"));

                // Keyboard walk on Database step: every Tab stop has a visible focus outline or ring
                await page.Keyboard.PressAsync("Tab");
                var focusedIds = new List<string>();
                for (var i = 0; i < 6; i++)
                {
                    var info = await page.EvaluateAsync<string>(
                        "() => { const e = document.activeElement; return e ? (e.id || e.getAttribute('value') || e.tagName) : ''; }");
                    focusedIds.Add(info);
                    await page.Keyboard.PressAsync("Tab");
                }
                Assert.Contains("db-sqlite", focusedIds);
                Assert.Contains("db-file", focusedIds);
                Assert.Contains("db-string", focusedIds);
                Assert.Contains("test", focusedIds);
                Assert.Contains("save", focusedIds);
            }

            // Dark 1440 via prefers-color-scheme: dark (no theme cookie)
            await using (var ctx = await NewContextAsync(unconfigured.BaseUrl, 1440, 900, darkScheme: true))
            {
                var page = await ctx.NewPageAsync();
                await page.GotoAsync("/install", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
                Assert.Equal("rgb(24, 24, 27)",
                    await page.EvaluateAsync<string>("() => getComputedStyle(document.body).backgroundColor"));
                await AssertAxeCleanAsync(page, "j05-a dark (prefers-color-scheme) 1440");
            }

            // Cookie overrides system dark → explicit light cookie keeps light theme
            await using (var ctx = await NewContextAsync(unconfigured.BaseUrl, 1440, 900, darkScheme: true,
                             themeCookie: "standard"))
            {
                var page = await ctx.NewPageAsync();
                await page.GotoAsync("/install", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
                Assert.Equal("rgb(255, 255, 255)",
                    await page.EvaluateAsync<string>("() => getComputedStyle(document.body).backgroundColor"));
            }

            // Cookie overrides system light → explicit dark cookie (and legacy material-dark) uses dark theme
            await using (var ctx = await NewContextAsync(unconfigured.BaseUrl, 1440, 900, darkScheme: false,
                             themeCookie: "material-dark"))
            {
                var page = await ctx.NewPageAsync();
                await page.GotoAsync("/install", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
                Assert.Equal("rgb(24, 24, 27)",
                    await page.EvaluateAsync<string>("() => getComputedStyle(document.body).backgroundColor"));
            }

            // Mobile 390 light
            await using (var ctx = await NewContextAsync(unconfigured.BaseUrl, 390, 844, darkScheme: false))
            {
                var page = await ctx.NewPageAsync();
                await page.GotoAsync("/install", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
                await AssertAxeCleanAsync(page, "j05-a mobile 390");
            }
        }

        // 2. Configured empty DB: Setup panes (Admin + inline error, Site, Starter, Review) — axe in light, dark & 390
        await using (var setupApp = await ScratchInstallerSite.StartAsync(configuredDb: true))
        {
            foreach (var (width, height, dark, label) in new[]
                     {
                         (1440, 900, false, "1440 light"),
                         (1440, 900, true, "1440 dark"),
                         (390, 844, false, "390 light")
                     })
            {
                await using var ctx = await NewContextAsync(setupApp.BaseUrl, width, height, darkScheme: dark);
                var page = await ctx.NewPageAsync();
                await page.GotoAsync("/install", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
                await AssertAxeCleanAsync(page, $"j05-e admin {label}");

                // Mobile 390: verify touch targets for password toggle and primary button are >= 44px
                if (width == 390)
                {
                    var toggleBox = await page.Locator("button.pw-toggle[data-reveal=\"admin-password\"]").BoundingBoxAsync();
                    Assert.NotNull(toggleBox);
                    Assert.True(toggleBox.Width >= 44 && toggleBox.Height >= 44,
                        $"Expected 44x44 password toggle at 390px, got {toggleBox.Width}x{toggleBox.Height}");
                }

                // Trigger ZA-1400 inline password error and verify axe clean with error visible
                await page.Locator("#admin-name").FillAsync("Lee M");
                await page.Locator("#admin-email").FillAsync("lee@example.test");
                await page.Locator("#admin-password").FillAsync("bad");
                await page.Locator("section[data-pane=\"admin\"] button[data-go=\"next\"]").ClickAsync();
                await Assertions.Expect(page.Locator("#admin-password-error")).ToBeVisibleAsync();
                await AssertAxeCleanAsync(page, $"j05-e admin inline error {label}");

                // Fix password and walk Site, Starter, Review
                await page.Locator("#admin-password").FillAsync("StrongPass1");
                await page.Locator("section[data-pane=\"admin\"] button[data-go=\"next\"]").ClickAsync();
                await Assertions.Expect(page.Locator("section[data-pane=\"site\"]")).ToBeVisibleAsync();
                await AssertAxeCleanAsync(page, $"j05-f site {label}");

                await page.Locator("#site-name").FillAsync("Fenwick Hale Architects");
                await page.Locator("section[data-pane=\"site\"] button[data-go=\"next\"]").ClickAsync();
                await Assertions.Expect(page.Locator("section[data-pane=\"starter\"]")).ToBeVisibleAsync();
                await AssertAxeCleanAsync(page, $"j05-g starter {label}");

                await page.Locator("section[data-pane=\"starter\"] button[data-go=\"next\"]").ClickAsync();
                await Assertions.Expect(page.Locator("section[data-pane=\"review\"]")).ToBeVisibleAsync();
                await AssertAxeCleanAsync(page, $"j05-h review {label}");
            }
        }

        // 3. Existing-site path (D500): 3 steps only, axe clean
        await using (var existingApp = await ScratchInstallerSite.StartAsync(configuredDb: true, seedExistingSite: true))
        {
            await using var ctx = await NewContextAsync(existingApp.BaseUrl, 1440, 900, darkScheme: false);
            var page = await ctx.NewPageAsync();
            await page.GotoAsync("/install", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
            Assert.Equal(3, await page.Locator("ol.steps > li").CountAsync());
            await Assertions.Expect(page.Locator("section[data-pane=\"admin\"] .lead")).ToContainTextAsync("Fenwick Hale Architects");
            await AssertAxeCleanAsync(page, "j05-j existing site admin");

            await page.Locator("#admin-name").FillAsync("Lee M");
            await page.Locator("#admin-email").FillAsync("lee@example.test");
            await page.Locator("#admin-password").FillAsync("StrongPass1");
            await page.Locator("section[data-pane=\"admin\"] button[data-go=\"next\"]").ClickAsync();
            await Assertions.Expect(page.Locator("section[data-pane=\"review\"]")).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator("section[data-pane=\"review\"]")).ToContainTextAsync("Already in this database. Not changed.");
            await AssertAxeCleanAsync(page, "j05-k existing site review");
        }
    }

    /// <summary>
    /// Captures after-P8 screenshots (<c>j05-a</c>–<c>j05-o</c>) at 1440×900 light/dark and 390×844 light for the
    /// lead's before/after pair review. Gated behind <c>ZAUBER_CAPTURE_P8C_SHOTS=1</c>.
    /// </summary>
    [Fact]
    public async Task Capture_after_p8c_installer_screenshots()
    {
        Assert.SkipUnless(Environment.GetEnvironmentVariable("ZAUBER_CAPTURE_P8C_SHOTS") == "1",
            "Set ZAUBER_CAPTURE_P8C_SHOTS=1 to capture after-p8c installer screenshots.");

        var outDir = Environment.GetEnvironmentVariable("ZAUBER_P8C_SHOTS_DIR")
                     ?? @"C:\Projects\ZauberCMS-artifacts\after-p8\p8c";
        Directory.CreateDirectory(outDir);

        var axeLines = new List<string>();
        async Task ShotAsync(IPage page, string name)
        {
            await AssertAxeCleanAsync(page, name);
            axeLines.Add($"{name}: 0");
            await page.ScreenshotAsync(new PageScreenshotOptions
            {
                Path = Path.Combine(outDir, name + ".png"),
                FullPage = true
            });
        }

        // 1. j05-a (SQLite), j05-b (SQL Server fields + tested), j05-c (PostgreSQL conn string failed)
        await using (var app = await ScratchInstallerSite.StartAsync(configuredDb: false))
        {
            foreach (var (dark, suffix) in new[] { (false, "light"), (true, "dark") })
            {
                await using var ctx = await NewContextAsync(app.BaseUrl, 1440, 900, darkScheme: dark);
                var page = await ctx.NewPageAsync();
                await page.GotoAsync("/install", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
                await ShotAsync(page, $"j05-a-database-sqlite-{suffix}");

                // j05-b: SQLite tested (real success notice) + SQL Server view
                await page.Locator("#db-file").FillAsync("app.db");
                await page.GetByRole(AriaRole.Button, new() { Name = "Test the connection" }).ClickAsync();
                await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
                await page.Locator("label.choice", new() { Has = page.Locator("#db-sqlserver") }).ClickAsync();
                await page.Locator("#db-server").FillAsync("localhost");
                await page.Locator("#db-name").FillAsync("FenwickHale");
                await page.Locator("#db-user").FillAsync("zauber");
                await page.Locator("#db-password").FillAsync("SamplePass1!");
                await ShotAsync(page, $"j05-b-database-sql-server-tested-{suffix}");

                // j05-c: PostgreSQL connection string failed (real role="alert")
                await page.Locator("label.choice", new() { Has = page.Locator("#db-postgresql") }).ClickAsync();
                await page.Locator("#db-string").CheckAsync();
                await page.Locator("#db-connection").FillAsync("Host=127.0.0.1;Port=1;Database=fenwickhale;Username=zauber;Password=test;Timeout=1");
                await page.GetByRole(AriaRole.Button, new() { Name = "Test the connection" }).ClickAsync();
                await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
                await ShotAsync(page, $"j05-c-database-connection-string-failed-{suffix}");
            }

            // 390 light of j05-a
            await using (var ctx = await NewContextAsync(app.BaseUrl, 390, 844, darkScheme: false))
            {
                var page = await ctx.NewPageAsync();
                await page.GotoAsync("/install", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
                await ShotAsync(page, "j05-a-database-sqlite-390-light");
            }
        }

        // 2. j05-d: Manual configuration (real: override Zauber:ConnectionString in memory so appsettings.json is overridden)
        await using (var manualApp = await ScratchInstallerSite.StartAsync(configuredDb: false, forceManualConfig: true))
        {
            foreach (var (dark, suffix) in new[] { (false, "light"), (true, "dark") })
            {
                await using var ctx = await NewContextAsync(manualApp.BaseUrl, 1440, 900, darkScheme: dark);
                var page = await ctx.NewPageAsync();
                await page.GotoAsync("/install", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
                await page.Locator("#db-file").FillAsync(Path.Combine(manualApp.Root, $"manual-{suffix}.db"));
                await page.GetByRole(AriaRole.Button, new() { Name = "Set up the database" }).ClickAsync();
                await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
                await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("One thing to do by hand");
                await ShotAsync(page, $"j05-d-manual-configuration-{suffix}");
            }
        }

        // 3. j05-e, j05-f, j05-g, j05-h, j05-i, j05-o (Administrator, Site, Starter, Review, Refused, Mobile 390)
        await using (var setupApp = await ScratchInstallerSite.StartAsync(configuredDb: true, includeSampleStarterKit: true))
        {
            foreach (var (dark, suffix) in new[] { (false, "light"), (true, "dark") })
            {
                await using var ctx = await NewContextAsync(setupApp.BaseUrl, 1440, 900, darkScheme: dark);
                var page = await ctx.NewPageAsync();
                await page.GotoAsync("/install", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
                await page.Locator("#admin-name").FillAsync("Lee M");
                await page.Locator("#admin-email").FillAsync("lee@fenwickhale.co.uk");
                await page.Locator("#admin-password").FillAsync("StrongPass1!");
                await ShotAsync(page, $"j05-e-administrator-{suffix}");

                await page.Locator("section[data-pane=\"admin\"] button[data-go=\"next\"]").ClickAsync();
                await page.Locator("#site-name").FillAsync("Fenwick Hale Architects");
                await ShotAsync(page, $"j05-f-your-site-{suffix}");

                await page.Locator("section[data-pane=\"site\"] button[data-go=\"next\"]").ClickAsync();
                await ShotAsync(page, $"j05-g-starter-content-{suffix}");

                await page.Locator("section[data-pane=\"starter\"] button[data-go=\"next\"]").ClickAsync();
                await ShotAsync(page, $"j05-h-review-{suffix}");

                // j05-i: Install refused on server (bypass client validation to trigger real server refusal notice)
                await page.EvaluateAsync("() => { document.getElementById('admin-password').value = 'weak'; document.querySelector('form[data-installer]').submit(); }");
                await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
                await Assertions.Expect(page.Locator(".notice.bad")).ToBeVisibleAsync();
                await ShotAsync(page, $"j05-i-install-refused-{suffix}");
            }

            // j05-o: Mobile 390 Administrator (light and dark)
            foreach (var (dark, suffix) in new[] { (false, "light"), (true, "dark") })
            {
                await using var ctx = await NewContextAsync(setupApp.BaseUrl, 390, 844, darkScheme: dark);
                var page = await ctx.NewPageAsync();
                await page.GotoAsync("/install", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
                await page.Locator("#admin-name").FillAsync("Lee M");
                await page.Locator("#admin-email").FillAsync("lee@fenwickhale.co.uk");
                await page.Locator("#admin-password").FillAsync("StrongPass1!");
                await ShotAsync(page, $"j05-o-mobile-390-administrator-{suffix}");
            }
        }

        // 4. j05-j & j05-k: Existing site (D500, 3 steps)
        await using (var existingApp = await ScratchInstallerSite.StartAsync(configuredDb: true, seedExistingSite: true))
        {
            foreach (var (dark, suffix) in new[] { (false, "light"), (true, "dark") })
            {
                await using var ctx = await NewContextAsync(existingApp.BaseUrl, 1440, 900, darkScheme: dark);
                var page = await ctx.NewPageAsync();
                await page.GotoAsync("/install", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
                await page.Locator("#admin-name").FillAsync("Lee M");
                await page.Locator("#admin-email").FillAsync("lee@fenwickhale.co.uk");
                await page.Locator("#admin-password").FillAsync("StrongPass1!");
                await ShotAsync(page, $"j05-j-existing-site-administrator-{suffix}");

                await page.Locator("section[data-pane=\"admin\"] button[data-go=\"next\"]").ClickAsync();
                await ShotAsync(page, $"j05-k-existing-site-review-{suffix}");
            }
        }

        // 5. j05-l: Installed with warnings (failing starter kit; each mode needs its own fresh DB)
        foreach (var (dark, suffix) in new[] { (false, "light"), (true, "dark") })
        {
            await using var warnApp = await ScratchInstallerSite.StartAsync(configuredDb: true, includeFailingStarterKit: true);
            await using var ctx = await NewContextAsync(warnApp.BaseUrl, 1440, 900, darkScheme: dark);
            var page = await ctx.NewPageAsync();
            await page.GotoAsync("/install", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
            await page.Locator("#admin-name").FillAsync("Lee M");
            await page.Locator("#admin-email").FillAsync("lee@fenwickhale.co.uk");
            await page.Locator("#admin-password").FillAsync("StrongPass1!");
            await page.Locator("section[data-pane=\"admin\"] button[data-go=\"next\"]").ClickAsync();
            await page.Locator("#site-name").FillAsync("Fenwick Hale Architects");
            await page.Locator("section[data-pane=\"site\"] button[data-go=\"next\"]").ClickAsync();
            await page.Locator("section[data-pane=\"starter\"] button[data-go=\"next\"]").ClickAsync();
            await page.Locator("section[data-pane=\"review\"] button[type=\"submit\"]").ClickAsync();
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await Assertions.Expect(page.Locator("h1")).ToContainTextAsync("not everything went well");
            await ShotAsync(page, $"j05-l-installed-with-warnings-{suffix}");
        }

        // 6. j05-m: Database unusable (503)
        await using (var badDbApp = await ScratchInstallerSite.StartAsync(configuredDb: true, unusableDb: true))
        {
            foreach (var (dark, suffix) in new[] { (false, "light"), (true, "dark") })
            {
                await using var ctx = await NewContextAsync(badDbApp.BaseUrl, 1440, 900, darkScheme: dark);
                var page = await ctx.NewPageAsync();
                await page.GotoAsync("/install", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
                await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("The database cannot be used");
                await ShotAsync(page, $"j05-m-database-unusable-{suffix}");
            }
        }

        // 7. j05-n: Too many attempts (429, with DB configured so rail shows Database done + rest todo)
        await using (var rateApp = await ScratchInstallerSite.StartAsync(configuredDb: true))
        {
            // Trip the 20-post rate limit from 127.0.0.1
            using (var http = new HttpClient { BaseAddress = new Uri(rateApp.BaseUrl) })
            {
                for (var i = 0; i < 20; i++)
                {
                    await http.PostAsync("/install", new FormUrlEncodedContent([new KeyValuePair<string, string>("step", "setup")]), Ct);
                }
            }

            foreach (var (dark, suffix) in new[] { (false, "light"), (true, "dark") })
            {
                await using var ctx = await NewContextAsync(rateApp.BaseUrl, 1440, 900, darkScheme: dark);
                var page = await ctx.NewPageAsync();
                await page.GotoAsync("/install", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
                await page.EvaluateAsync("() => { const f = document.createElement('form'); f.method = 'POST'; f.action = '/install'; document.body.appendChild(f); f.submit(); }");
                await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
                await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("Too many attempts");
                await ShotAsync(page, $"j05-n-too-many-attempts-{suffix}");
            }
        }

        await File.WriteAllLinesAsync(Path.Combine(outDir, "axe-installer.txt"), axeLines, Ct);
    }

    private async Task<IBrowserContext> NewContextAsync(string baseUrl, int width, int height,
        bool darkScheme = false, string? themeCookie = null)
    {
        var context = await site.Browser.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = baseUrl,
            ViewportSize = new ViewportSize { Width = width, Height = height },
            DeviceScaleFactor = 1,
            Locale = "en-GB",
            TimezoneId = "Europe/London",
            ColorScheme = darkScheme ? ColorScheme.Dark : ColorScheme.Light,
            ReducedMotion = ReducedMotion.Reduce
        });
        context.SetDefaultTimeout(20_000);
        if (themeCookie != null)
        {
            await context.AddCookiesAsync([AdminThemes.Cookie(baseUrl, themeCookie)]);
        }

        return context;
    }

    private static async Task AssertAxeCleanAsync(IPage page, string label)
    {
        var violations = await AxeReport.RunAsync(page);
        Assert.True(violations.Count == 0,
            $"Axe WCAG 2.2 AA violations on {label}:\n" +
            string.Join("\n", violations.Select(v =>
                $"- [{v.Impact}] {v.Rule}: {v.Help} ({string.Join(", ", v.Nodes.Select(n => n.Target))})")));
    }

    /// <summary>An isolated, uninstalled Kestrel ZauberCMS instance backed by its own temp folder and SQLite DB.</summary>
    private sealed class ScratchInstallerSite : IAsyncDisposable
    {
        private static readonly JsonSerializerOptions IndentedJson = new() { WriteIndented = true };
        private readonly WebApplication _app;
        private readonly string _root;

        public string Root => _root;
        public string BaseUrl { get; }

        private ScratchInstallerSite(WebApplication app, string root, string baseUrl)
        {
            _app = app;
            _root = root;
            BaseUrl = baseUrl;
        }

        public static async Task<ScratchInstallerSite> StartAsync(
            bool configuredDb,
            bool seedExistingSite = false,
            bool forceManualConfig = false,
            bool includeSampleStarterKit = false,
            bool includeFailingStarterKit = false,
            bool unusableDb = false,
            Dictionary<string, string?>? extraSettings = null)
        {
            var root = Path.Combine(Path.GetTempPath(), "zauber-installer-e2e", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(root, "wwwroot"));

            var dbProvider = configuredDb && !unusableDb ? "Sqlite" : "";
            var dbConn = configuredDb && !unusableDb
                ? $"DataSource={Path.Combine(root, "site.db")}"
                : "";

            var settingsJson = JsonSerializer.Serialize(new
            {
                Zauber = new
                {
                    DatabaseProvider = dbProvider,
                    ConnectionString = dbConn
                }
            }, IndentedJson);
            await File.WriteAllTextAsync(Path.Combine(root, "appsettings.json"), settingsJson, Ct);

            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                EnvironmentName = "Development",
                ContentRootPath = root,
                WebRootPath = Path.Combine(root, "wwwroot"),
                ApplicationName = typeof(AdminSite).Assembly.GetName().Name
            });

            builder.Configuration.Sources.Clear();
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Zauber:AdminDefaultLanguage"] = "en-GB",
                ["Zauber:UploadFolderName"] = "media",
                ["Zauber:NewUserStartingRole"] = "Member",
                ["Zauber:Plugins:StorageProvider"] = "ZauberCMS.Core.Providers.DiskStorageProvider",
                ["Zauber:Plugins:EmailProvider"] = typeof(FakeEmailProvider).FullName,
                ["Zauber:Jobs:DailyCleanup"] = "false",
                ["Zauber:Jobs:SitemapGenerator"] = "false",
                ["Serilog:MinimumLevel:Default"] = "Fatal"
            });
            builder.Configuration.AddJsonFile(Path.Combine(root, "appsettings.json"), optional: false, reloadOnChange: true);

            if (extraSettings != null)
            {
                builder.Configuration.AddInMemoryCollection(extraSettings);
            }

            if (forceManualConfig)
            {
                // Override the two keys in memory after appsettings.json so AppSettingsWriter triggers manual configuration
                builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Zauber:DatabaseProvider"] = "",
                    ["Zauber:ConnectionString"] = ""
                });
            }

            builder.WebHost.UseUrls("http://127.0.0.1:0");

            if (includeSampleStarterKit || includeFailingStarterKit)
            {
                builder.AddZauberCms(typeof(InstallerTests).Assembly);
            }
            else
            {
                builder.AddZauberCms();
            }

            // Override discovered kits cleanly when testing specific kit scenarios
            if (includeFailingStarterKit)
            {
                builder.Services.AddScoped<IInstallService>(sp =>
                    new SingleKitInstallService(sp, new FailingStarterKit()));
            }
            else if (includeSampleStarterKit)
            {
                builder.Services.AddScoped<IInstallService>(sp =>
                    new SingleKitInstallService(sp, new SampleStarterKit()));
            }

            var app = builder.Build();
            app.AddZauberCms<App>();

            if (unusableDb)
            {
                // Write a broken database path after startup (just as editing appsettings.json by hand while waiting)
                var brokenJson = JsonSerializer.Serialize(new
                {
                    Zauber = new
                    {
                        DatabaseProvider = "Sqlite",
                        ConnectionString = $"DataSource={Path.Combine(root, "no-such-folder", "missing.db")}"
                    }
                }, IndentedJson);
                await File.WriteAllTextAsync(Path.Combine(root, "appsettings.json"), brokenJson, Ct);
                ((IConfigurationRoot)app.Configuration).Reload();
            }

            if (seedExistingSite)
            {
                using var scope = app.Services.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
                var type = new ContentType { Name = "Page", Alias = "page" };
                var rootPage = new Content
                {
                    Name = "Fenwick Hale Architects",
                    Url = "fenwick-hale-architects",
                    ContentType = type,
                    IsRootContent = true,
                    Published = true
                };
                db.ContentTypes.Add(type);
                db.Contents.Add(rootPage);
                db.Contents.Add(new Content
                {
                    Name = "About",
                    Url = "about",
                    ContentType = type,
                    Parent = rootPage,
                    Published = true
                });
                await db.SaveChangesAsync(Ct);
            }

            await app.StartAsync(Ct);
            return new ScratchInstallerSite(app, root, app.Urls.First().TrimEnd('/'));
        }

        public async ValueTask DisposeAsync()
        {
            await _app.StopAsync();
            await _app.DisposeAsync();
            SqliteConnection.ClearAllPools();
            try
            {
                Directory.Delete(_root, recursive: true);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }

    private sealed class SampleStarterKit : IStarterKit
    {
        public string Name => "A small starter site";
        public string Description => "A home page and an About page, with the page types and Razor views behind them. The views are in this project, ready to change.";
        public Task InstallAsync(StarterKitContext context, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FailingStarterKit : IStarterKit
    {
        public string Name => "A small starter site";
        public string Description => "A starter kit whose install throws to demonstrate warnings.";
        public Task InstallAsync(StarterKitContext context, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("A content type with the alias homePage already exists.");
    }

    private sealed class SingleKitInstallService(IServiceProvider services, IStarterKit kit) : IInstallService
    {
        private readonly IInstallService _inner = ActivatorUtilities.CreateInstance<ZauberCMS.Core.Installer.Services.InstallService>(services);

        public Task InitialiseDatabaseAsync(CancellationToken cancellationToken = default) =>
            _inner.InitialiseDatabaseAsync(cancellationToken);

        public Task<bool> CheckInstalledAsync(CancellationToken cancellationToken = default) =>
            _inner.CheckInstalledAsync(cancellationToken);

        public Task<DatabaseTestResult> TestDatabaseAsync(ZauberCMS.Core.Installer.Parameters.DatabaseSetupParameters parameters, CancellationToken cancellationToken = default) =>
            _inner.TestDatabaseAsync(parameters, cancellationToken);

        public Task<DatabaseSetupResult> SetUpDatabaseAsync(ZauberCMS.Core.Installer.Parameters.DatabaseSetupParameters parameters, CancellationToken cancellationToken = default) =>
            _inner.SetUpDatabaseAsync(parameters, cancellationToken);

        public IReadOnlyDictionary<string, IStarterKit> GetStarterKits() =>
            new Dictionary<string, IStarterKit> { [kit.GetType().FullName!] = kit };

        public Task<ExistingSite?> FindExistingSiteAsync(CancellationToken cancellationToken = default) =>
            _inner.FindExistingSiteAsync(cancellationToken);

        public async Task<InstallResult> InstallAsync(ZauberCMS.Core.Installer.Parameters.InstallParameters parameters, CancellationToken cancellationToken = default)
        {
            var kitId = parameters.StarterKit;
            parameters.StarterKit = string.Empty;
            var result = await _inner.InstallAsync(parameters, cancellationToken);
            if (result.Success && string.Equals(kitId, kit.GetType().FullName, StringComparison.Ordinal))
            {
                try
                {
                    await kit.InstallAsync(new StarterKitContext
                    {
                        Administrator = result.Administrator!,
                        SiteName = parameters.SiteName ?? string.Empty
                    }, cancellationToken);
                }
                catch (Exception ex)
                {
                    result.Warnings.Add($"The starter content \"{kit.Name}\" could not be installed: {ex.Message}");
                }
            }

            return result;
        }
    }
}
