using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Core;
using ZauberCMS.Core.Data.Interfaces;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Membership.Parameters;
using SettingsModel = ZauberCMS.Core.Settings.GlobalSettings;

namespace ZauberCMS.Admin.E2E;

/// <summary>
/// Roadmap R8.6 (guide §7.9; mock-ups <c>account/j06-a</c>, <c>j06-b</c>, <c>j07-a</c>, <c>screens-05-12/s12-a</c>,
/// <c>s12-c</c>; RV-11, RV-44): admin 404, admin 403 in the shell, static IP allow-list refusal page, error boundary
/// and Blazor error bar. Runs in <see cref="TreeDataChangesCollection"/> because <see cref="Ip_refusal_shows_page"/>
/// temporarily sets <c>GlobalSettings.AllowedAdminIpAddress</c>.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class SystemStatesTests(AdminSite site)
{
    private const string ShotsEnv = "ZAUBER_P8D_SHOTS";
    private const string ShotsDir = @"C:\Projects\ZauberCMS-artifacts\after-p8\p8d";

    [Fact]
    public async Task Unknown_admin_route_shows_404_with_way_back()
    {
        // Under an accessible section (/admin/content/...): keeps Content sidebar (nothing selected) and "Go to Content"
        await using (var context = await site.NewContextAsync(1440, 900))
        {
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/content/this-page-does-not-exist");

            await Assertions.Expect(page.Locator(".zauber-page-state h1")).ToHaveTextAsync("Page not found");
            await Assertions.Expect(page.Locator(".zauber-page-state-text"))
                .ToHaveTextAsync("There's no admin page at this address in Content. The link may be out of date.");
            await Assertions.Expect(page.Locator(".zauber-page-state-tile .rzi")).ToHaveTextAsync("search_off");

            // Sidebar for Content is visible, with nothing selected in the tree, and Content is active in the header
            var sidebar = page.Locator("#zauber-drawer");
            await Assertions.Expect(sidebar).ToBeVisibleAsync();
            await Assertions.Expect(sidebar).ToHaveAttributeAsync("aria-label", "Content tree");
            await Assertions.Expect(sidebar.Locator("[aria-selected=\"true\"]")).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator(".rz-header nav[aria-label=\"Sections\"] a[aria-current=\"page\"]"))
                .ToHaveTextAsync("Content");

            var back = page.Locator(".zauber-page-state a.zauber-page-state-action");
            await Assertions.Expect(back).ToHaveTextAsync("Go to Content");
            await AssertNoAxeAsync(page, "j06-a 1440 light");

            await back.ClickAsync();
            await AdminPage.WaitForUrlAsync(page, url => new Uri(url).AbsolutePath == "/admin/content");
            await AdminPage.AssertNoErrorAsync(page);

            // Unknown address under NO section: no sidebar, generic text without naming any section, "Go to Content"
            await AdminPage.GotoAsync(page, "/admin/unknown-area/nowhere");
            await Assertions.Expect(page.Locator(".zauber-page-state h1")).ToHaveTextAsync("Page not found");
            await Assertions.Expect(page.Locator(".zauber-page-state-text"))
                .ToHaveTextAsync("There's no admin page at this address. The link may be out of date.");
            await Assertions.Expect(page.Locator("#zauber-drawer")).ToBeHiddenAsync();
            await Assertions.Expect(page.Locator(".rz-header nav[aria-label=\"Sections\"] a[aria-current=\"page\"]"))
                .ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator(".zauber-page-state a.zauber-page-state-action"))
                .ToHaveTextAsync("Go to Content");
            await AssertNoAxeAsync(page, "j06-a no-section 1440 light");
        }

        // Dark 1440 and mobile 390 axe checks
        await using (var dark = await site.NewContextAsync(1440, 900, dark: true))
        {
            var page = await dark.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/content/this-page-does-not-exist");
            await Assertions.Expect(page.Locator(".zauber-page-state h1")).ToHaveTextAsync("Page not found");
            await AssertNoAxeAsync(page, "j06-a 1440 dark");
        }

        await using (var mobile = await site.NewContextAsync(390, 844))
        {
            var page = await mobile.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/content/this-page-does-not-exist");
            await Assertions.Expect(page.Locator(".zauber-page-state h1")).ToHaveTextAsync("Page not found");
            await AssertNoAxeAsync(page, "j06-a 390 light");
        }

        // RV-521 / ZA-1493: Editor hitting an unknown route under an INACCESSIBLE section (/admin/settings/...)
        // gets generic 404 with no sidebar and without leaking the inaccessible section name ("Settings")
        await using (var editorContext = await site.NewContextAsync(1440, 900, signedIn: false))
        {
            var page = await editorContext.NewPageAsync();
            await AdminPage.SignInAsync(page, "erin@example.test", SampleSite.Password);
            await page.GotoAsync("/admin/settings/does-not-exist");
            await AdminPage.WaitForShellAsync(page);

            await Assertions.Expect(page.Locator(".zauber-page-state h1")).ToHaveTextAsync("Page not found");
            await Assertions.Expect(page.Locator(".zauber-page-state-text"))
                .ToHaveTextAsync("There's no admin page at this address. The link may be out of date.");
            var detail = await page.Locator(".zauber-page-state-text").InnerTextAsync();
            Assert.DoesNotContain("Settings", detail, StringComparison.OrdinalIgnoreCase);
            await Assertions.Expect(page.Locator("#zauber-drawer")).ToBeHiddenAsync();
            await Assertions.Expect(page.Locator(".zauber-page-state a.zauber-page-state-action"))
                .ToHaveTextAsync("Go to Content");
        }
    }

    [Fact]
    public async Task Refused_section_shows_the_shell_with_a_way_back()
    {
        // Editor (erin@example.test) has Content and Media, NOT Settings or Users
        await using (var editorContext = await site.NewContextAsync(1440, 900, signedIn: false))
        {
            var page = await editorContext.NewPageAsync();
            await AdminPage.SignInAsync(page, "erin@example.test", SampleSite.Password);

            // 1. Direct HTTP GET to a refused section (/admin/settings): ForbidAsync -> admin shell (j06-b)
            await page.GotoAsync("/admin/settings");
            await AdminPage.WaitForShellAsync(page);

            await Assertions.Expect(page.Locator(".zauber-page-state h1"))
                .ToHaveTextAsync("You don't have access to this section");
            await Assertions.Expect(page.Locator(".zauber-page-state-tile .rzi")).ToHaveTextAsync("lock");
            await Assertions.Expect(page.Locator(".zauber-page-state-text"))
                .ToHaveTextAsync("None of your roles opens Settings. If you need it, ask an administrator to give one of your roles access.");
            await Assertions.Expect(page.Locator(".zauber-page-state-text strong")).ToHaveTextAsync("Settings");

            // Header shows ONLY Editor's allowed sections, none current; NO sidebar
            var headerSections = await page.Locator(AdminPage.SectionLinks).AllTextContentsAsync();
            Assert.Equal(["Content", "Media"], headerSections.Select(t => t.Trim()));
            await Assertions.Expect(page.Locator(".rz-header nav[aria-label=\"Sections\"] a[aria-current=\"page\"]"))
                .ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator("#zauber-drawer")).ToBeHiddenAsync();

            var back = page.Locator(".zauber-page-state a.zauber-page-state-action");
            await Assertions.Expect(back).ToHaveTextAsync("Go to Content");
            await AssertNoAxeAsync(page, "j06-b 1440 light");

            // Clicking "Go to Content" takes the Editor back to their first section
            await back.ClickAsync();
            await AdminPage.WaitForUrlAsync(page, url => new Uri(url).AbsolutePath == "/admin/content");
            await AdminPage.AssertNoErrorAsync(page);

            // 2. In-circuit navigation to another refused section (/admin/users): RedirectNotAuthorized renders j06-b in place
            await page.EvaluateAsync("() => Blazor.navigateTo('/admin/users')");
            await Assertions.Expect(page.Locator(".zauber-page-state h1"))
                .ToHaveTextAsync("You don't have access to this section");
            await Assertions.Expect(page.Locator(".zauber-page-state-text strong")).ToHaveTextAsync("Users");
            await Assertions.Expect(page.Locator("#zauber-drawer")).ToBeHiddenAsync();
            await Assertions.Expect(page.Locator(".zauber-page-state a.zauber-page-state-action"))
                .ToHaveTextAsync("Go to Content");
            Assert.Equal("/admin/users", new Uri(page.Url).AbsolutePath);
        }

        // Dark 1440 and mobile 390 axe checks for j06-b
        await using (var dark = await site.NewContextAsync(1440, 900, signedIn: false, dark: true))
        {
            var page = await dark.NewPageAsync();
            await AdminPage.SignInAsync(page, "erin@example.test", SampleSite.Password);
            await page.GotoAsync("/admin/settings");
            await AdminPage.WaitForShellAsync(page);
            await Assertions.Expect(page.Locator(".zauber-page-state h1"))
                .ToHaveTextAsync("You don't have access to this section");
            await AssertNoAxeAsync(page, "j06-b 1440 dark");
        }

        await using (var mobile = await site.NewContextAsync(390, 844, signedIn: false))
        {
            var page = await mobile.NewPageAsync();
            await AdminPage.SignInAsync(page, "erin@example.test", SampleSite.Password);
            await page.GotoAsync("/admin/settings");
            await AdminPage.WaitForShellAsync(page);
            await Assertions.Expect(page.Locator(".zauber-page-state h1"))
                .ToHaveTextAsync("You don't have access to this section");
            await AssertNoAxeAsync(page, "j06-b 390 light");
        }

        // 3. A signed-in user with NO admin sections (Member) still gets J04 (/Account/AccessDenied)
        await using (var memberContext = await site.NewContextAsync(1440, 900, signedIn: false))
        {
            var page = await memberContext.NewPageAsync();
            await page.GotoAsync("/Account/Login?ReturnUrl=" + Uri.EscapeDataString("/admin/settings"));
            await page.Locator("#email").FillAsync("max@example.test");
            await page.Locator("#password").FillAsync(SampleSite.Password);
            await page.Locator("button[type=submit]").ClickAsync();

            await AdminPage.WaitForUrlAsync(page, url =>
                new Uri(url).AbsolutePath.Equals("/Account/AccessDenied", StringComparison.OrdinalIgnoreCase));
            await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("Access denied");
        }

        // 4. RV-520 / ZA-1493: a non-admin user who opens Settings hitting an admin-only page inside Settings
        // (/admin/settings/globalsettings) gets the page-access wording, not "None of your roles opens Settings"
        const string settingsRoleName = "SettingsViewer-ZA1493";
        const string settingsUserEmail = "sam-settings-za1493@example.test";
        var (tempRoleId, tempUserId) = await CreateTemporarySettingsUserAsync(settingsRoleName, settingsUserEmail);
        try
        {
            await using var settingsContext = await site.NewContextAsync(1440, 900, signedIn: false);
            var page = await settingsContext.NewPageAsync();
            await AdminPage.SignInAsync(page, settingsUserEmail, SampleSite.Password);
            await page.GotoAsync("/admin/settings/globalsettings");
            await AdminPage.WaitForShellAsync(page);

            await Assertions.Expect(page.Locator(".zauber-page-state h1"))
                .ToHaveTextAsync("You don't have access to this page");
            await Assertions.Expect(page.Locator(".zauber-page-state-text"))
                .ToHaveTextAsync("None of your roles gives you access to this page. If you need it, ask an administrator for access.");
            await Assertions.Expect(page.Locator("#zauber-drawer")).ToBeHiddenAsync();
            await Assertions.Expect(page.Locator(".zauber-page-state a.zauber-page-state-action"))
                .ToHaveTextAsync("Go to Settings");
        }
        finally
        {
            await DeleteTemporaryUserAndRoleAsync(tempRoleId, tempUserId);
        }
    }

    [Fact]
    public async Task Ip_refusal_shows_page()
    {
        var before = await GetSettingsAsync();
        try
        {
            await SaveSettingsAsync(CloneWithAllowedIps(before, ["203.0.113.5"]));

            await using (var context = await site.NewContextAsync(1440, 900))
            {
                var page = await context.NewPageAsync();
                var response = await page.GotoAsync("/admin/content");

                Assert.NotNull(response);
                Assert.Equal(403, response.Status);
                await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("The admin isn't available here");
                await Assertions.Expect(page.Locator(".zauber-account-lede")).ToHaveTextAsync(
                    "The admin opens only from the network addresses this site allows. To use it from here, ask an administrator to add your address.");
                await Assertions.Expect(page.Locator(".zauber-refused-address")).ToContainTextAsync("Your address");
                await Assertions.Expect(page.Locator(".zauber-refused-address-value")).ToHaveTextAsync("127.0.0.1");

                // ZA-1491: vertical link list uses .zauber-account-linklist (no bullet dot, 0 left padding)
                var linkList = page.Locator("ul.zauber-account-linklist");
                await Assertions.Expect(linkList).ToBeVisibleAsync();
                await Assertions.Expect(linkList).ToHaveCSSAsync("list-style-type", "none");
                await Assertions.Expect(linkList).ToHaveCSSAsync("padding-left", "0px");

                // Static account page, outside /admin interactive shell
                await Assertions.Expect(page.Locator(".zauber-header")).ToHaveCountAsync(0);
                await AssertNoAxeAsync(page, "j07-a 1440 light");

                // "Go to the home page" works
                var home = page.GetByRole(AriaRole.Link, new() { Name = "Go to the home page" });
                await Assertions.Expect(home).ToBeVisibleAsync();
                await home.ClickAsync();
                await AdminPage.WaitForUrlAsync(page, url => new Uri(url).AbsolutePath == "/");
            }

            // Dark 1440 and mobile 390/320 axe & IPv6 reflow checks
            await using (var dark = await site.NewContextAsync(1440, 900, dark: true))
            {
                var page = await dark.NewPageAsync();
                var response = await page.GotoAsync("/admin/content");
                Assert.Equal(403, response!.Status);
                await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("The admin isn't available here");
                await AssertNoAxeAsync(page, "j07-a 1440 dark");
            }

            await using (var mobile = await site.NewContextAsync(390, 844))
            {
                var page = await mobile.NewPageAsync();
                var response = await page.GotoAsync("/admin/content");
                Assert.Equal(403, response!.Status);
                await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("The admin isn't available here");
                await AssertNoAxeAsync(page, "j07-a 390 light");

                // ZA-1491: a full 39-character IPv6 address must wrap cleanly without horizontal overflow at 390px and 320px
                await page.EvaluateAsync("() => { document.querySelector('.zauber-refused-address-value').textContent = '2001:0db8:85a3:0000:0000:8a2e:0370:7334'; }");
                var overflow390 = await page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth > window.innerWidth");
                Assert.False(overflow390, "IPv6 address caused horizontal overflow at 390px");

                await page.SetViewportSizeAsync(320, 844);
                var overflow320 = await page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth > window.innerWidth");
                Assert.False(overflow320, "IPv6 address caused horizontal overflow at 320px");
            }
        }
        finally
        {
            await SaveSettingsAsync(before);
        }
    }

    [Fact]
    public async Task Error_boundary_and_error_bar_pass_axe_and_recover()
    {
        try
        {
            await using (var context = await site.NewContextAsync(1440, 900))
            {
                SystemStatesErrorBoundaryTestPage.FailNextRender = true;
                var page = await context.NewPageAsync();
                await page.GotoAsync("/admin/content/test-error-boundary");

                // Error boundary alert inside workspace canvas
                var boundary = page.Locator(".zauber-error-boundary[role='alert']");
                await Assertions.Expect(boundary).ToBeVisibleAsync();
                await Assertions.Expect(boundary).ToContainTextAsync("The Latest content dashboard could not be shown");
                await Assertions.Expect(boundary).ToContainTextAsync("The details are in the site's log.");
                await AssertNoAxeAsync(page, "s12-c error boundary 1440 light");

                // Try again recovers the child
                SystemStatesErrorBoundaryTestPage.FailNextRender = false;
                await boundary.GetByRole(AriaRole.Button, new() { Name = "Try again" }).ClickAsync();
                await Assertions.Expect(page.Locator("[data-recovered='true']")).ToHaveTextAsync("Dashboard recovered");
                await Assertions.Expect(boundary).ToHaveCountAsync(0);

                // #blazor-error-ui bar shown fixed at bottom on z-error (2100)
                await page.EvaluateAsync("() => { document.getElementById('blazor-error-ui').style.display = 'block'; }");
                var bar = page.Locator("#blazor-error-ui");
                await Assertions.Expect(bar).ToBeVisibleAsync();
                await Assertions.Expect(bar).ToHaveCSSAsync("z-index", "2100");
                await Assertions.Expect(bar).ToHaveCSSAsync("position", "fixed");
                await Assertions.Expect(bar).ToContainTextAsync("An unhandled error has occurred.");
                await Assertions.Expect(bar.GetByRole(AriaRole.Link, new() { Name = "Reload" })).ToBeVisibleAsync();
                var dismiss = bar.GetByRole(AriaRole.Button, new() { Name = "Close" });
                await Assertions.Expect(dismiss).ToBeVisibleAsync();
                // ZA-1497: icon-only dismiss button has matching title tooltip (guide §9)
                await Assertions.Expect(dismiss).ToHaveAttributeAsync("title", "Close");
                await AssertNoAxeAsync(page, "error bar 1440 light");
            }

            await using (var dark = await site.NewContextAsync(1440, 900, dark: true))
            {
                SystemStatesErrorBoundaryTestPage.FailNextRender = true;
                var page = await dark.NewPageAsync();
                await page.GotoAsync("/admin/content/test-error-boundary");
                await Assertions.Expect(page.Locator(".zauber-error-boundary[role='alert']")).ToBeVisibleAsync();
                await page.EvaluateAsync("() => { document.getElementById('blazor-error-ui').style.display = 'block'; }");
                await Assertions.Expect(page.Locator("#blazor-error-ui")).ToBeVisibleAsync();
                await AssertNoAxeAsync(page, "s12-c & error bar 1440 dark");
            }

            await using (var mobile = await site.NewContextAsync(390, 844))
            {
                SystemStatesErrorBoundaryTestPage.FailNextRender = true;
                var page = await mobile.NewPageAsync();
                await page.GotoAsync("/admin/content/test-error-boundary");
                var mobileBoundary = page.Locator(".zauber-error-boundary[role='alert']");
                await Assertions.Expect(mobileBoundary).ToBeVisibleAsync();
                // ZA-1494: Try again meets the 44px mobile touch target at <= 768px (guide §10)
                var retryBox = await mobileBoundary.Locator("button").BoundingBoxAsync();
                Assert.NotNull(retryBox);
                Assert.True(retryBox.Height >= 44, $"Expected Try again button height >= 44px at 390px, got {retryBox.Height}px");

                await page.EvaluateAsync("() => { document.getElementById('blazor-error-ui').style.display = 'block'; }");
                await Assertions.Expect(page.Locator("#blazor-error-ui")).ToBeVisibleAsync();
                await AssertNoAxeAsync(page, "s12-c & error bar 390 light");
            }
        }
        finally
        {
            SystemStatesErrorBoundaryTestPage.FailNextRender = false;
        }
    }

    [Fact]
    public async Task AdminReconnectModal_handles_states_blocks_escape_and_sidebar_shortcut_and_passes_axe()
    {
        static Task SetStateAsync(IPage page, string state, string[] classes, string? countdown = null) =>
            page.EvaluateAsync(@"([state, classes, countdown]) => {
                const modal = document.getElementById('components-reconnect-modal');
                modal.className = 'zauber-reconnect-dialog ' + classes.join(' ');
                if (countdown !== null) {
                    const span = document.getElementById('components-seconds-to-next-attempt');
                    if (span) span.textContent = countdown;
                }
                modal.dispatchEvent(new CustomEvent('components-reconnect-state-changed', { detail: { state } }));
            }", new object?[] { state, classes, countdown });

        // 1440 light: full state cycle + Escape/Ctrl+[ guards + axe
        await using (var light = await site.NewContextAsync(1440, 900))
        {
            var page = await light.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/content");
            await AdminPage.WaitForLoadedAsync(page);

            var modal = page.Locator("#components-reconnect-modal");
            await Assertions.Expect(modal).ToBeHiddenAsync();

            // First attempt (show): opens modal, blocks Escape and Ctrl+[
            await SetStateAsync(page, "show", ["components-reconnect-show"]);
            await Assertions.Expect(modal).ToBeVisibleAsync();
            await Assertions.Expect(modal.Locator(".components-reconnect-first-attempt-visible")).ToBeVisibleAsync();
            await Assertions.Expect(modal.Locator(".components-reconnect-repeated-attempt-visible")).ToBeHiddenAsync();
            await AssertNoAxeAsync(page, "AdminReconnectModal show 1440 light");

            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(modal).ToBeVisibleAsync();

            var widthBefore = (await page.Locator(".rz-sidebar.zauber-sidebar").BoundingBoxAsync())!.Width;
            await page.Keyboard.PressAsync("Control+BracketLeft");
            Assert.Equal(widthBefore, (await page.Locator(".rz-sidebar.zauber-sidebar").BoundingBoxAsync())!.Width, 1);

            // Retrying (blazor.web.js keeps components-reconnect-show alongside components-reconnect-retrying)
            await SetStateAsync(page, "retrying", ["components-reconnect-show", "components-reconnect-retrying"], "4");
            await Assertions.Expect(modal.Locator(".components-reconnect-first-attempt-visible")).ToBeHiddenAsync();
            await Assertions.Expect(modal.Locator(".components-reconnect-repeated-attempt-visible")).ToBeVisibleAsync();
            await Assertions.Expect(modal.Locator(".components-reconnect-repeated-attempt-visible")).ToContainTextAsync("4");

            // Failed: shows Retry + Reload, focuses Retry, passes axe
            await SetStateAsync(page, "failed", ["components-reconnect-failed"]);
            await Assertions.Expect(modal.Locator(".components-reconnect-failed-visible").First).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator("#components-reconnect-button")).ToBeFocusedAsync();
            await Assertions.Expect(page.Locator("#components-reconnect-reload-button")).ToBeVisibleAsync();
            await AssertNoAxeAsync(page, "AdminReconnectModal failed 1440 light");

            // Paused: shows Resume, focuses Resume, passes axe
            await SetStateAsync(page, "paused", ["components-reconnect-paused"]);
            await Assertions.Expect(modal.Locator(".components-pause-visible").First).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator("#components-resume-button")).ToBeFocusedAsync();
            await AssertNoAxeAsync(page, "AdminReconnectModal paused 1440 light");

            // Resume failed: shows Resume + Reload
            await SetStateAsync(page, "resume-failed", ["components-reconnect-resume-failed"]);
            await Assertions.Expect(modal.Locator(".components-resume-failed-visible").First).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator("#components-resume-reload-button")).ToBeVisibleAsync();

            // Hide: closes modal and restores Ctrl+[ sidebar toggle
            await SetStateAsync(page, "hide", []);
            await Assertions.Expect(modal).ToBeHiddenAsync();
            await page.Keyboard.PressAsync("Control+BracketLeft");
            await page.WaitForFunctionAsync("() => document.querySelector('.rz-sidebar.zauber-sidebar')?.getBoundingClientRect().width <= 60");
        }

        // 1440 dark: axe contrast check on open failed state
        await using (var dark = await site.NewContextAsync(1440, 900, dark: true))
        {
            var page = await dark.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/content");
            await AdminPage.WaitForLoadedAsync(page);

            await SetStateAsync(page, "show", ["components-reconnect-show"]);
            await SetStateAsync(page, "failed", ["components-reconnect-failed"]);
            await Assertions.Expect(page.Locator("#components-reconnect-modal")).ToBeVisibleAsync();
            await AssertNoAxeAsync(page, "AdminReconnectModal failed 1440 dark");
        }

        // 390 mobile: 44px touch targets on buttons + axe
        await using (var mobile = await site.NewContextAsync(390, 844))
        {
            var page = await mobile.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/content");
            await AdminPage.WaitForLoadedAsync(page);

            await SetStateAsync(page, "show", ["components-reconnect-show"]);
            await SetStateAsync(page, "failed", ["components-reconnect-failed"]);
            var retryBox = await page.Locator("#components-reconnect-button").BoundingBoxAsync();
            var reloadBox = await page.Locator("#components-reconnect-reload-button").BoundingBoxAsync();
            Assert.NotNull(retryBox);
            Assert.NotNull(reloadBox);
            Assert.True(retryBox.Height >= 44, $"Expected Retry height >= 44px at 390px, got {retryBox.Height}px");
            Assert.True(reloadBox.Height >= 44, $"Expected Reload height >= 44px at 390px, got {reloadBox.Height}px");
            await AssertNoAxeAsync(page, "AdminReconnectModal failed 390 light");
        }
    }

    [Fact]
    public async Task Capture_p8d_after_shots()
    {
        if (Environment.GetEnvironmentVariable(ShotsEnv) != "1")
        {
            Assert.Skip($"Set {ShotsEnv}=1 to capture P8d after screenshots.");
        }

        Directory.CreateDirectory(ShotsDir);

        // 1. j06-a (Admin 404 in Content) — 1440 light, 1440 dark, 390 light
        foreach (var (suffix, width, height, dark) in ShotVariants)
        {
            await using var context = await site.NewContextAsync(width, height, dark: dark);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/content/this-page-does-not-exist");
            await Assertions.Expect(page.Locator(".zauber-page-state h1")).ToHaveTextAsync("Page not found");
            await page.ScreenshotAsync(new() { Path = Path.Combine(ShotsDir, $"j06-a-{suffix}.png") });
        }

        // 2. j06-b (Admin 403 for Editor hitting Settings) — 1440 light, 1440 dark, 390 light
        foreach (var (suffix, width, height, dark) in ShotVariants)
        {
            await using var context = await site.NewContextAsync(width, height, signedIn: false, dark: dark);
            var page = await context.NewPageAsync();
            await AdminPage.SignInAsync(page, "erin@example.test", SampleSite.Password);
            await page.GotoAsync("/admin/settings");
            await AdminPage.WaitForShellAsync(page);
            await Assertions.Expect(page.Locator(".zauber-page-state h1"))
                .ToHaveTextAsync("You don't have access to this section");
            await page.ScreenshotAsync(new() { Path = Path.Combine(ShotsDir, $"j06-b-{suffix}.png") });
        }

        // 3. j07-a (Static IP refusal page) — 1440 light, 1440 dark, 390 light
        var before = await GetSettingsAsync();
        try
        {
            await SaveSettingsAsync(CloneWithAllowedIps(before, ["203.0.113.5"]));
            foreach (var (suffix, width, height, dark) in ShotVariants)
            {
                await using var context = await site.NewContextAsync(width, height, dark: dark);
                var page = await context.NewPageAsync();
                await page.GotoAsync("/admin/content");
                await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("The admin isn't available here");
                await page.ScreenshotAsync(new() { Path = Path.Combine(ShotsDir, $"j07-a-{suffix}.png") });
            }
        }
        finally
        {
            await SaveSettingsAsync(before);
        }

        // 4. s12-c (Error boundary) and error-bar (#blazor-error-ui) — 1440 light, 1440 dark, 390 light
        try
        {
            foreach (var (suffix, width, height, dark) in ShotVariants)
            {
                SystemStatesErrorBoundaryTestPage.FailNextRender = true;
                await using var context = await site.NewContextAsync(width, height, dark: dark);
                var page = await context.NewPageAsync();
                await page.GotoAsync("/admin/content/test-error-boundary");
                await Assertions.Expect(page.Locator(".zauber-error-boundary[role='alert']")).ToBeVisibleAsync();
                await Assertions.Expect(page.Locator(".zauber-header")).ToBeVisibleAsync();
                await page.ScreenshotAsync(new() { Path = Path.Combine(ShotsDir, $"s12-c-{suffix}.png") });

                await page.EvaluateAsync("() => { document.getElementById('blazor-error-ui').style.display = 'block'; }");
                await Assertions.Expect(page.Locator("#blazor-error-ui")).ToBeVisibleAsync();
                await page.ScreenshotAsync(new() { Path = Path.Combine(ShotsDir, $"error-bar-{suffix}.png") });
            }
        }
        finally
        {
            SystemStatesErrorBoundaryTestPage.FailNextRender = false;
        }
    }

    private static readonly (string Suffix, int Width, int Height, bool Dark)[] ShotVariants =
    [
        ("1440-light", 1440, 900, false),
        ("1440-dark", 1440, 900, true),
        ("390-light", 390, 844, false)
    ];

    private static async Task AssertNoAxeAsync(IPage page, string label)
    {
        var violations = await AxeReport.RunAsync(page);
        Assert.True(violations.Count == 0,
            $"axe WCAG 2.2 AA violations on {label}:\n" +
            string.Join("\n", violations.Select(v => $"{v.Rule} ({v.Impact}): {v.Help} [{string.Join(", ", v.Nodes.Select(n => n.Target))}]")));
    }

    private async Task<SettingsModel> GetSettingsAsync()
    {
        using var scope = site.Services.CreateScope();
        var dataService = scope.ServiceProvider.GetRequiredService<IDataService>();
        return await dataService.GetGlobalSettings();
    }

    private async Task SaveSettingsAsync(SettingsModel settings)
    {
        using var scope = site.Services.CreateScope();
        var dataService = scope.ServiceProvider.GetRequiredService<IDataService>();
        Assert.True(await dataService.SaveGlobalSettings(settings));
    }

    private static SettingsModel CloneWithAllowedIps(SettingsModel source, List<string> allowedIps) => new()
    {
        SiteName = source.SiteName,
        DefaultLanguage = source.DefaultLanguage,
        AllowedFileTypes = [.. source.AllowedFileTypes],
        MaxUploadFileSizeInBytes = source.MaxUploadFileSizeInBytes,
        MaxImageSizeInPixels = source.MaxImageSizeInPixels,
        AdminEmailAddresses = [.. source.AdminEmailAddresses],
        AllowedAdminIpAddress = allowedIps,
        AllowRegistration = source.AllowRegistration,
        ApiKeys = new Dictionary<string, string>(source.ApiKeys, StringComparer.OrdinalIgnoreCase)
    };

    private async Task<(Guid RoleId, Guid UserId)> CreateTemporarySettingsUserAsync(string roleName, string email)
    {
        using var scope = site.Services.CreateScope();
        var membership = scope.ServiceProvider.GetRequiredService<IMembershipService>();

        var role = new Role { Name = roleName };
        role.SetAllowedSections([Constants.Sections.SettingsSection]);
        var roleResult = await membership.SaveRoleAsync(new SaveRoleParameters { Role = role });
        Assert.True(roleResult.Success, string.Join("; ", roleResult.Messages.Select(m => m.Message)));

        var userResult = await membership.SaveUserAsync(new SaveUserParameters
        {
            User = new User { UserName = "Sam Settings", Email = email, EmailConfirmed = true },
            Password = SampleSite.Password,
            Roles = [roleName]
        });
        Assert.True(userResult.Success, string.Join("; ", userResult.Messages.Select(m => m.Message)));
        return (roleResult.Entity!.Id, userResult.Entity!.Id);
    }

    private async Task DeleteTemporaryUserAndRoleAsync(Guid roleId, Guid userId)
    {
        using var scope = site.Services.CreateScope();
        var membership = scope.ServiceProvider.GetRequiredService<IMembershipService>();
        await membership.DeleteUserAsync(new DeleteUserParameters { Id = userId });
        await membership.DeleteRoleAsync(new DeleteRoleParameters { Id = roleId });
    }
}
