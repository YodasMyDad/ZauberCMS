using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Components;
using ZauberCMS.Core;

namespace ZauberCMS.Admin.E2E.Keyboard;

/// <summary>
/// Full P8 keyboard-only journeys (guide §14.2; lane p8x):
/// <list type="number">
/// <item><b>Dashboards &amp; C13</b>: Content dashboard (Unpublished "Show the list" → C13 panel → Escape returns focus,
/// Your activity + Show more, Recent activity filter + Show more), Structure &amp; Users header tabs + filter,
/// Media dashboard filter + row link.</item>
/// <item><b>Account pages</b>: Sign-in Tab order (Email, Password, Show password toggle Space/Enter live type switch,
/// Remember me, Log in, Forgot your password? → Forgot password → Back to log in).</item>
/// <item><b>Installer &amp; System states</b>: Installer keyboard walkthrough (Database → Set up the database → Administrator
/// password toggle + ZA-1400 invalid password focus retention → valid password → Your site → Review), plus Admin 404,
/// Admin 403 ("Go to Content") and Error boundary ("Try again") by keyboard.</item>
/// </list>
/// Every Tab asserts focus moves (zero keyboard traps) and key stops assert a visible focus indicator.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class P8KeyboardJourneyTests(AdminSite site)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static async Task TabUntilAsync(IPage page, string predicate, int presses = 45)
    {
        for (var i = 0; i < presses; i++)
        {
            if (await page.EvaluateAsync<bool>(predicate))
            {
                return;
            }

            var before = await page.EvaluateHandleAsync("() => document.activeElement");
            await page.Keyboard.PressAsync("Tab");
            Assert.False(await page.EvaluateAsync<bool>("b => document.activeElement === b", before),
                "A Tab left the focus where it was (keyboard trap): " +
                await page.EvaluateAsync<string>("() => document.activeElement?.outerHTML?.slice(0, 140) ?? 'none'"));
        }

        Assert.True(await page.EvaluateAsync<bool>(predicate),
            $"Not reached by Tab ({presses} presses): {predicate}. Active: " +
            await page.EvaluateAsync<string>("() => document.activeElement?.outerHTML?.slice(0, 140) ?? 'none'"));
    }

    private static async Task AssertFocusVisibleAsync(IPage page, string what)
    {
        var hasRing = await page.EvaluateAsync<bool>(
            """
            () => {
                const el = document.activeElement;
                if (!el || el === document.body || el === document.documentElement) return false;
                const check = e => {
                    if (!e) return false;
                    const s = getComputedStyle(e);
                    const hasOutline = s.outlineStyle !== 'none' && parseFloat(s.outlineWidth) > 0;
                    const hasShadow = !!s.boxShadow && s.boxShadow !== 'none';
                    return hasOutline || hasShadow;
                };
                return check(el) || check(el.parentElement);
            }
            """);
        Assert.True(hasRing, $"Expected visible focus indicator on {what}");
    }

    [Fact]
    public async Task Journey1_Dashboards_and_C13_by_keyboard()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();

        // 1. Content dashboard (C01) & Unpublished content panel (C13)
        await AdminPage.GotoAsync(page, "/admin/content");
        await AdminPage.WaitForLoadedAsync(page);

        // Start from the main workspace landmark and Tab to Unpublished "Show the list"
        var showList = page.Locator("[data-zauber-unpublished-card]").GetByRole(AriaRole.Button, new() { Name = "Show the list" });
        await Assertions.Expect(showList).ToBeVisibleAsync();
        await page.Locator(".zauber-ws-head .rz-button").First.FocusAsync();
        await TabUntilAsync(page, "() => (document.activeElement?.innerText || '').trim() === 'Show the list'");
        await AssertFocusVisibleAsync(page, "Unpublished content 'Show the list' button");

        // Enter opens C13 side panel -> Tab to first draft link -> Escape closes & returns focus to Show the list
        await page.Keyboard.PressAsync("Enter");
        var dialog = page.Locator("[role=\"dialog\"]").Last;
        await Assertions.Expect(dialog).ToBeVisibleAsync();
        await Assertions.Expect(dialog.Locator(".zauber-unpub-link:visible").First).ToBeVisibleAsync();

        await TabUntilAsync(page, "() => document.activeElement?.classList?.contains('zauber-unpub-link') === true");
        await AssertFocusVisibleAsync(page, "C13 first unpublished page link");

        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(page.Locator("[role=\"dialog\"]")).ToHaveCountAsync(0);
        await Assertions.Expect(showList).ToBeFocusedAsync();
        await AssertFocusVisibleAsync(page, "Show the list button after C13 Escape close");

        // Tab into Your activity first link and Show more -> Enter loads more rows
        await TabUntilAsync(page, "() => !!document.activeElement?.closest('[data-zauber-your-activity]') && document.activeElement.classList.contains('zauber-dash-row-name')");
        await AssertFocusVisibleAsync(page, "Your activity first page link");

        var yourCard = page.Locator("[data-zauber-your-activity]");
        var initialYourCount = await yourCard.Locator(".zauber-dash-list > li").CountAsync();
        Assert.Equal(5, initialYourCount);
        await TabUntilAsync(page, "() => !!document.activeElement?.closest('[data-zauber-your-activity]') && (document.activeElement?.innerText || '').includes('Show more')");
        await AssertFocusVisibleAsync(page, "Your activity Show more button");
        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(yourCard.Locator(".zauber-dash-list > li")).ToHaveCountAsync(10);

        // Tab into Recent activity Filter by name -> type filter -> rows narrow -> clear
        await TabUntilAsync(page, "() => !!document.activeElement?.closest('[data-zauber-recent-activity]') && document.activeElement.tagName === 'INPUT'");
        await AssertFocusVisibleAsync(page, "Recent activity Filter by name input");
        await page.Keyboard.TypeAsync("Pricing");
        var recentCard = page.Locator("[data-zauber-recent-activity]");
        await Assertions.Expect(recentCard.Locator(".zauber-dash-list > li")).ToHaveCountAsync(1);
        await page.Keyboard.PressAsync("Control+a");
        await page.Keyboard.PressAsync("Backspace");
        await Assertions.Expect(recentCard.Locator(".zauber-dash-list > li")).ToHaveCountAsync(5);

        // 2. Structure dashboard (F01): header tabs via ArrowRight/ArrowLeft + Filter by name
        await AdminPage.GotoAsync(page, "/admin/structure");
        await AdminPage.WaitForLoadedAsync(page);

        await page.Locator(".zauber-ws-head .rz-button").First.FocusAsync();
        await TabUntilAsync(page, "() => document.activeElement?.getAttribute('role') === 'tablist' && !!document.activeElement?.closest('.zauber-ws-tabs')");
        await AssertFocusVisibleAsync(page, "Structure header tablist");

        await page.Keyboard.PressAsync("ArrowRight");
        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(page.GetByRole(AriaRole.Heading, new() { Name = "What's in Structure" })).ToBeVisibleAsync();

        await page.Keyboard.PressAsync("ArrowLeft");
        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(page.Locator(".zauber-list-wide .zauber-list-name").First).ToBeVisibleAsync();

        await TabUntilAsync(page, "() => document.activeElement?.tagName === 'INPUT' && document.activeElement?.closest('.zauber-list-search') != null");
        await AssertFocusVisibleAsync(page, "Structure Filter by name input");
        await page.Keyboard.TypeAsync("Article list");
        await Assertions.Expect(page.Locator(".zauber-list-wide tbody tr")).ToHaveCountAsync(1);

        // 3. Users dashboard (I01): header tabs via ArrowRight/ArrowLeft + Filter by username or email
        await AdminPage.GotoAsync(page, "/admin/users");
        await AdminPage.WaitForLoadedAsync(page);

        await page.Locator(".zauber-ws-head .rz-button").First.FocusAsync();
        await TabUntilAsync(page, "() => document.activeElement?.getAttribute('role') === 'tablist' && !!document.activeElement?.closest('.zauber-ws-tabs')");
        await AssertFocusVisibleAsync(page, "Users header tablist");

        await page.Keyboard.PressAsync("ArrowRight");
        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(page.Locator(".zauber-list-wide tbody").GetByText("Admin", new() { Exact = true })).ToBeVisibleAsync();

        await page.Keyboard.PressAsync("ArrowLeft");
        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(page.Locator(".zauber-list-wide tbody").GetByText("Ada Admin")).ToBeVisibleAsync();

        await TabUntilAsync(page, "() => document.activeElement?.tagName === 'INPUT' && document.activeElement?.closest('.zauber-list-search') != null");
        await AssertFocusVisibleAsync(page, "Users filter input");
        await page.Keyboard.TypeAsync("erin@example.test");
        await Assertions.Expect(page.Locator(".zauber-list-wide tbody tr")).ToHaveCountAsync(1);

        // 4. Media dashboard (G01): Filter by name + row link
        await AdminPage.GotoAsync(page, "/admin/media");
        await AdminPage.WaitForLoadedAsync(page);

        await page.Locator(".zauber-ws-head .rz-button").First.FocusAsync();
        await TabUntilAsync(page, "() => document.activeElement?.tagName === 'INPUT' && document.activeElement?.closest('.zauber-list-search') != null");
        await AssertFocusVisibleAsync(page, "Media Filter by name input");
        await page.Keyboard.TypeAsync("brochure");
        await Assertions.Expect(page.Locator(".zauber-list-wide tbody tr")).ToHaveCountAsync(1);

        await TabUntilAsync(page, "() => document.activeElement?.classList?.contains('zauber-list-name') === true");
        await AssertFocusVisibleAsync(page, "Media dashboard filtered row link");
    }

    [Fact]
    public async Task Journey2_Account_pages_by_keyboard()
    {
        await using var context = await site.NewContextAsync(1440, 900, signedIn: false);
        var page = await context.NewPageAsync();
        await page.GotoAsync("/Account/Login");

        // Tab from top through Email -> Password -> Show password toggle -> Remember me -> Log in -> Forgot your password?
        await TabUntilAsync(page, "() => document.activeElement?.id === 'email'");
        await AssertFocusVisibleAsync(page, "Login Email input");
        await page.Keyboard.TypeAsync("ada@example.test");

        await TabUntilAsync(page, "() => document.activeElement?.id === 'password'", presses: 5);
        await AssertFocusVisibleAsync(page, "Login Password input");
        await page.Keyboard.TypeAsync("Sample-Passw0rd");

        // Show password toggle: Space reveals, Enter hides (both update type and aria-label live)
        await TabUntilAsync(page, "() => document.activeElement?.classList?.contains('zauber-account-pw-toggle') === true", presses: 5);
        await AssertFocusVisibleAsync(page, "Login Show password toggle");
        await Assertions.Expect(page.Locator("#password")).ToHaveAttributeAsync("type", "password");
        await Assertions.Expect(page.Locator(".zauber-account-pw-toggle")).ToHaveAttributeAsync("aria-label", "Show password");
        await page.Keyboard.PressAsync("Space");
        await Assertions.Expect(page.Locator("#password")).ToHaveAttributeAsync("type", "text");
        await Assertions.Expect(page.Locator(".zauber-account-pw-toggle")).ToHaveAttributeAsync("aria-label", "Hide password");
        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(page.Locator("#password")).ToHaveAttributeAsync("type", "password");
        await Assertions.Expect(page.Locator(".zauber-account-pw-toggle")).ToHaveAttributeAsync("aria-label", "Show password");

        // Remember me checkbox -> Space checks it
        await TabUntilAsync(page, "() => document.activeElement?.type === 'checkbox'", presses: 5);
        await AssertFocusVisibleAsync(page, "Login Remember me checkbox");
        await page.Keyboard.PressAsync("Space");
        await Assertions.Expect(page.Locator("input[type='checkbox']")).ToBeCheckedAsync();

        // Log in submit button
        await TabUntilAsync(page, "() => document.activeElement?.type === 'submit'", presses: 5);
        await AssertFocusVisibleAsync(page, "Login submit button");

        // Forgot your password? link -> Enter navigates to ForgotPassword
        await TabUntilAsync(page, "() => document.activeElement?.tagName === 'A' && (document.activeElement?.innerText || '').includes('Forgot your password')", presses: 5);
        await AssertFocusVisibleAsync(page, "Forgot your password link");
        await page.Keyboard.PressAsync("Enter");
        await page.WaitForURLAsync(new Regex("/account/forgotpassword", RegexOptions.IgnoreCase));

        // On ForgotPassword: Tab through Email -> Send reset link -> Back to log in -> Enter returns to Login
        await TabUntilAsync(page, "() => document.activeElement?.id === 'email'");
        await AssertFocusVisibleAsync(page, "ForgotPassword Email input");

        await TabUntilAsync(page, "() => document.activeElement?.type === 'submit'", presses: 5);
        await AssertFocusVisibleAsync(page, "Send reset link button");

        await TabUntilAsync(page, "() => document.activeElement?.classList?.contains('zauber-account-back') === true", presses: 5);
        await AssertFocusVisibleAsync(page, "ForgotPassword Back to log in link");
        await page.Keyboard.PressAsync("Enter");
        await page.WaitForURLAsync(new Regex("/account/login", RegexOptions.IgnoreCase));
        await Assertions.Expect(page.Locator("#email")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Journey3_Installer_and_system_states_by_keyboard()
    {
        // --- Part A: Installer keyboard walkthrough (Database -> Administrator + ZA-1400 -> Your site -> Review) ---
        var root = Path.Combine(Path.GetTempPath(), "zauber-p8x-kbd-installer", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "wwwroot"));
        WebApplication? app = null;
        try
        {
            await File.WriteAllTextAsync(Path.Combine(root, "appsettings.json"),
                JsonSerializer.Serialize(new { Zauber = new { DatabaseProvider = "", ConnectionString = "" } }), Ct);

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
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.AddZauberCms();

            app = builder.Build();
            app.AddZauberCms<App>();
            await app.StartAsync(Ct);
            var baseUrl = app.Urls.First().TrimEnd('/');

            await using var instCtx = await site.Browser.NewContextAsync(new BrowserNewContextOptions
            {
                BaseURL = baseUrl,
                ViewportSize = new ViewportSize { Width = 1440, Height = 900 },
                ReducedMotion = ReducedMotion.Reduce
            });
            var instPage = await instCtx.NewPageAsync();
            await instPage.GotoAsync("/install", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });

            // Database step: Tab to File name, fill scratch path, Tab to "Set up the database", Enter
            await TabUntilAsync(instPage, "() => document.activeElement?.id === 'db-file'");
            await AssertFocusVisibleAsync(instPage, "Installer SQLite file input");
            await instPage.Keyboard.PressAsync("Control+a");
            await instPage.Keyboard.TypeAsync(Path.Combine(root, "kbd.db"));

            await TabUntilAsync(instPage, "() => document.activeElement?.tagName === 'BUTTON' && (document.activeElement?.innerText || '').includes('Set up the database')");
            await AssertFocusVisibleAsync(instPage, "Installer Set up the database button");
            await instPage.Keyboard.PressAsync("Enter");
            await instPage.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await Assertions.Expect(instPage.Locator("section[data-pane=\"admin\"]")).ToBeVisibleAsync();

            // Administrator step: Tab through User name, Email, Password, Show password toggle (Space/Enter)
            await TabUntilAsync(instPage, "() => document.activeElement?.id === 'admin-name'");
            await AssertFocusVisibleAsync(instPage, "Installer Admin name");
            await instPage.Keyboard.TypeAsync("Lee M");

            await TabUntilAsync(instPage, "() => document.activeElement?.id === 'admin-email'", presses: 5);
            await AssertFocusVisibleAsync(instPage, "Installer Admin email");
            await instPage.Keyboard.TypeAsync("lee@example.test");

            await TabUntilAsync(instPage, "() => document.activeElement?.id === 'admin-password'", presses: 5);
            await AssertFocusVisibleAsync(instPage, "Installer Admin password");
            await instPage.Keyboard.TypeAsync("weak");

            // Password toggle by keyboard (Space -> text, Enter -> password)
            await TabUntilAsync(instPage, "() => document.activeElement?.getAttribute('aria-controls') === 'admin-password'", presses: 5);
            await AssertFocusVisibleAsync(instPage, "Installer Admin password toggle");
            await instPage.Keyboard.PressAsync("Space");
            await Assertions.Expect(instPage.Locator("#admin-password")).ToHaveAttributeAsync("type", "text");
            await instPage.Keyboard.PressAsync("Enter");
            await Assertions.Expect(instPage.Locator("#admin-password")).ToHaveAttributeAsync("type", "password");

            // ZA-1400: Continue with weak password stays on Administrator with inline alert & focus retained on #admin-password
            await TabUntilAsync(instPage, "() => document.activeElement?.getAttribute('data-go') === 'next'", presses: 5);
            await AssertFocusVisibleAsync(instPage, "Installer Admin Continue button");
            await instPage.Keyboard.PressAsync("Enter");
            await Assertions.Expect(instPage.Locator("section[data-pane=\"admin\"]")).ToBeVisibleAsync();
            await Assertions.Expect(instPage.Locator("#admin-password")).ToBeFocusedAsync();
            await Assertions.Expect(instPage.Locator("#admin-password")).ToHaveAttributeAsync("aria-invalid", "true");
            await Assertions.Expect(instPage.Locator("#admin-password-error")).ToBeVisibleAsync();

            // Enter a valid password -> Tab to Continue -> Enter advances to Your site
            await instPage.Keyboard.PressAsync("Control+a");
            await instPage.Keyboard.TypeAsync("StrongPass1!");
            await TabUntilAsync(instPage, "() => document.activeElement?.getAttribute('data-go') === 'next'", presses: 5);
            await instPage.Keyboard.PressAsync("Enter");
            await Assertions.Expect(instPage.Locator("section[data-pane=\"site\"]")).ToBeVisibleAsync();

            // Your site: Tab to Site name, fill, Tab to Continue -> Enter advances to Starter content -> Continue -> Review
            await TabUntilAsync(instPage, "() => document.activeElement?.id === 'site-name'", presses: 10);
            await AssertFocusVisibleAsync(instPage, "Installer Site name");
            await instPage.Keyboard.TypeAsync("Keyboard Site");

            await TabUntilAsync(instPage, "() => document.activeElement?.closest('section[data-pane=\"site\"]') != null && document.activeElement?.getAttribute('data-go') === 'next'", presses: 10);
            await AssertFocusVisibleAsync(instPage, "Installer Site Continue button");
            await instPage.Keyboard.PressAsync("Enter");
            await Assertions.Expect(instPage.Locator("section[data-pane=\"starter\"]")).ToBeVisibleAsync();

            await TabUntilAsync(instPage, "() => document.activeElement?.closest('section[data-pane=\"starter\"]') != null && document.activeElement?.getAttribute('data-go') === 'next'", presses: 10);
            await AssertFocusVisibleAsync(instPage, "Installer Starter Continue button");
            await instPage.Keyboard.PressAsync("Enter");
            await Assertions.Expect(instPage.Locator("section[data-pane=\"review\"]")).ToBeVisibleAsync();
            await TabUntilAsync(instPage, "() => document.activeElement?.closest('section[data-pane=\"review\"]') != null && document.activeElement?.type === 'submit'", presses: 10);
            await AssertFocusVisibleAsync(instPage, "Installer Review Install button");
        }
        finally
        {
            if (app != null)
            {
                await app.StopAsync(Ct);
                await app.DisposeAsync();
            }

            SqliteConnection.ClearAllPools();
            if (Directory.Exists(root))
            {
                try { Directory.Delete(root, recursive: true); } catch { }
            }
        }

        // --- Part B: System states (Admin 404, Admin 403, Error boundary) by keyboard ---
        // 1. Admin 404 (j06-a): Tab to "Go to Content" -> Enter lands on /admin/content
        await using (var ctx = await site.NewContextAsync(1440, 900))
        {
            var page = await ctx.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/content/no-such-page-kbd");
            await Assertions.Expect(page.Locator(".zauber-page-state h1")).ToHaveTextAsync("Page not found");

            await page.Locator(".zauber-page-state").EvaluateAsync("el => { el.tabIndex = -1; el.focus(); }");
            await TabUntilAsync(page, "() => document.activeElement?.closest('.zauber-page-state') != null && (document.activeElement?.innerText || '').trim() === 'Go to Content'", presses: 10);
            await AssertFocusVisibleAsync(page, "Admin 404 Go to Content action");
            await page.Keyboard.PressAsync("Enter");
            await AdminPage.WaitForUrlAsync(page, u => new Uri(u).AbsolutePath.Equals("/admin/content", StringComparison.OrdinalIgnoreCase));
        }

        // 2. Admin 403 (j06-b): Erin Editor hits /admin/settings -> Tab to "Go to Content" -> Enter lands on /admin/content
        await using (var ctx = await site.NewContextAsync(1440, 900, signedIn: false))
        {
            var page = await ctx.NewPageAsync();
            await AdminPage.SignInAsync(page, "erin@example.test", SampleSite.Password);
            await page.GotoAsync("/admin/settings");
            await AdminPage.WaitForShellAsync(page);
            await Assertions.Expect(page.Locator(".zauber-page-state h1")).ToHaveTextAsync("You don't have access to this section");

            await TabUntilAsync(page, "() => document.activeElement?.closest('.zauber-page-state') != null && (document.activeElement?.innerText || '').trim() === 'Go to Content'", presses: 25);
            await AssertFocusVisibleAsync(page, "Admin 403 Go to Content action");
            await page.Keyboard.PressAsync("Enter");
            await AdminPage.WaitForUrlAsync(page, u => new Uri(u).AbsolutePath.Equals("/admin/content", StringComparison.OrdinalIgnoreCase));
        }

        // 3. Error boundary (s12-c): Tab to "Try again" -> Enter recovers cleanly
        try
        {
            SystemStatesErrorBoundaryTestPage.FailNextRender = true;
            await using var ctx = await site.NewContextAsync(1440, 900);
            var page = await ctx.NewPageAsync();
            await page.GotoAsync("/admin/content/test-error-boundary");
            var boundary = page.Locator(".zauber-error-boundary[role='alert']");
            await Assertions.Expect(boundary).ToBeVisibleAsync();

            await boundary.EvaluateAsync("el => { el.tabIndex = -1; el.focus(); }");
            await TabUntilAsync(page, "() => document.activeElement?.tagName === 'BUTTON' && document.activeElement?.closest('.zauber-error-boundary') != null && (document.activeElement?.innerText || '').includes('Try again')", presses: 10);
            await AssertFocusVisibleAsync(page, "Error boundary Try again button");

            SystemStatesErrorBoundaryTestPage.FailNextRender = false;
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(boundary).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator("[data-recovered='true']")).ToBeVisibleAsync();
        }
        finally
        {
            SystemStatesErrorBoundaryTestPage.FailNextRender = false;
        }
    }
}
