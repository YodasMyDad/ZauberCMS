using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Core.Data.Interfaces;
using ZauberCMS.Core.Extensions;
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

            // 2. In-circuit navigation to another refused section (/admin/users): RedirectNotAuthorized renders j06-b
            await page.EvaluateAsync("() => Blazor.navigateTo('/admin/users')");
            await Assertions.Expect(page.Locator(".zauber-page-state h1"))
                .ToHaveTextAsync("You don't have access to this section");
            await Assertions.Expect(page.Locator(".zauber-page-state-text strong")).ToHaveTextAsync("Users");
            await Assertions.Expect(page.Locator("#zauber-drawer")).ToBeHiddenAsync();
            await Assertions.Expect(page.Locator(".zauber-page-state a.zauber-page-state-action"))
                .ToHaveTextAsync("Go to Content");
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
                await Assertions.Expect(page.Locator(".zauber-refused-lede")).ToHaveTextAsync(
                    "The admin opens only from the network addresses this site allows. To use it from here, ask an administrator to add your address.");
                await Assertions.Expect(page.Locator(".zauber-refused-address")).ToContainTextAsync("Your address");
                await Assertions.Expect(page.Locator(".zauber-refused-address-value")).ToHaveTextAsync("127.0.0.1");

                // Static account page, outside /admin interactive shell
                await Assertions.Expect(page.Locator(".zauber-header")).ToHaveCountAsync(0);
                await AssertNoAxeAsync(page, "j07-a 1440 light");

                // "Go to the home page" works
                var home = page.GetByRole(AriaRole.Link, new() { Name = "Go to the home page" });
                await Assertions.Expect(home).ToBeVisibleAsync();
                await home.ClickAsync();
                await AdminPage.WaitForUrlAsync(page, url => new Uri(url).AbsolutePath == "/");
            }

            // Dark 1440 and mobile 390 axe checks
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
                await Assertions.Expect(bar.GetByRole(AriaRole.Button, new() { Name = "Close" })).ToBeVisibleAsync();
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
                await Assertions.Expect(page.Locator(".zauber-error-boundary[role='alert']")).ToBeVisibleAsync();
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
}
