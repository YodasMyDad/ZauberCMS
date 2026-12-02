using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Media;
using ZauberCMS.Admin.E2E.RecycleBin;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Components;
using ZauberCMS.Core;
using ZauberCMS.Core.Data.Interfaces;
using ZauberCMS.Core.Data.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Parameters;
using Constants = ZauberCMS.Core.Constants;

namespace ZauberCMS.Admin.E2E.Accessibility;

/// <summary>
/// Dark-theme pass across every screen outside <see cref="Snapshots.Screens"/> (UI redesign R9.3, K05):
/// SEO (redirects, sitemaps, checker), Recycle bins (content, media, binned item), Section dashboards
/// (Media, Structure, Users), Admin 404/403, Account pages (ForgotPassword, ResetPassword, Register,
/// AccessDenied, NotFound404, NewSite), and the Installer. Every screen is verified dark (no light
/// canvas bleed) and axe WCAG 2.2 AA clean. Set <c>ZAUBER_P9B_DARK_SHOTS</c> to an output folder to
/// also save dark screenshots for visual inspection.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class DarkThemeSweepTests(AdminSite site)
{
    private const string DarkCanvas = "rgb(9, 9, 11)";
    private const string DarkSurface = "rgb(24, 24, 27)";
    private static readonly string? ShotsDir = Environment.GetEnvironmentVariable("ZAUBER_P9B_DARK_SHOTS");

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ZA1526_dark_theme_sets_dark_color_scheme_for_native_scrollbars_and_controls()
    {
        await using var context = await site.NewContextAsync(1440, 900, dark: true);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await AdminPage.WaitForLoadedAsync(page);

        var scheme = await page.EvaluateAsync<string>("() => getComputedStyle(document.documentElement).colorScheme");
        Assert.Contains("dark", scheme, StringComparison.OrdinalIgnoreCase);

        // Switching back to light clears dark color-scheme
        await page.Locator(".rz-header .zauber-appearance-toggle").ClickAsync();
        await Assertions.Expect(page.Locator("html")).ToHaveAttributeAsync("data-zauber-theme", "light");
        var lightScheme = await page.EvaluateAsync<string>("() => getComputedStyle(document.documentElement).colorScheme");
        Assert.DoesNotContain("dark", lightScheme, StringComparison.OrdinalIgnoreCase);

        // ZA-1558: Account pages with no cookie follow prefers-color-scheme: dark; explicit light cookie overrides it
        await using var noCookieDarkCtx = await site.Browser.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = site.BaseUrl,
            ViewportSize = new ViewportSize { Width = 1440, Height = 900 },
            ColorScheme = ColorScheme.Dark
        });
        var noCookiePage = await noCookieDarkCtx.NewPageAsync();
        await noCookiePage.GotoAsync("/Account/Login", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        await Assertions.Expect(noCookiePage.Locator("#email")).ToBeVisibleAsync();
        Assert.Null(await AdminThemes.TokenModeAsync(noCookiePage));
        var osDarkScheme = await noCookiePage.EvaluateAsync<string>("() => getComputedStyle(document.documentElement).colorScheme");
        Assert.Contains("dark", osDarkScheme, StringComparison.OrdinalIgnoreCase);

        await using var explicitLightCtx = await site.Browser.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = site.BaseUrl,
            ViewportSize = new ViewportSize { Width = 1440, Height = 900 },
            ColorScheme = ColorScheme.Dark
        });
        await explicitLightCtx.AddCookiesAsync([AdminThemes.Cookie(site.BaseUrl, "standard")]);
        var explicitLightPage = await explicitLightCtx.NewPageAsync();
        await explicitLightPage.GotoAsync("/Account/Login", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        await Assertions.Expect(explicitLightPage.Locator("#email")).ToBeVisibleAsync();
        await Assertions.Expect(explicitLightPage.Locator("html")).ToHaveAttributeAsync("data-zauber-theme", "light");
        var explicitLightScheme = await explicitLightPage.EvaluateAsync<string>("() => getComputedStyle(document.documentElement).colorScheme");
        Assert.DoesNotContain("dark", explicitLightScheme, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Seo_recycle_bins_dashboards_and_admin_system_states_are_dark_and_axe_clean()
    {
        await using var context = await site.NewContextAsync(1440, 900, dark: true);
        var page = await context.NewPageAsync();

        // H08: SEO redirects
        await OpenAdminDarkAsync(page, "/admin/seo/redirects", ".zauber-list-table tbody tr", "H08-seo-redirects");

        // H08 panel: Create redirect in dark mode
        await page.Locator(".zauber-ws-head [data-zauber-list-add=redirect]").ClickAsync();
        await page.Locator("[data-zauber-panel]").First.WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
        await VerifyDarkAndAxeAsync(page, "H08-seo-redirect-panel", checkAdminTheme: true);
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);

        // H09: SEO sitemaps
        await OpenAdminDarkAsync(page, "/admin/seo/sitemaps", ".zauber-list-table tbody tr", "H09-seo-sitemaps");

        // H07: SEO page checker
        await OpenAdminDarkAsync(page, "/admin/seo/pagechecker", ".zauber-page-title", "H07-seo-checker");

        // C21 & C14: seed our own temporary binned content page and media folder so earlier recycle-bin tests
        // emptying the shared AdminSite bins cannot leave these screens empty (ZA-1568).
        var binnedPage = await BinPage.BinnedPageAsync(site, "Dark audit binned page", site.Data.LegalId);
        await using var mediaData = new MediaTestData(site);
        var binnedMedia = await mediaData.FolderAsync($"Dark audit binned media {mediaData.Tag}");
        await site.Data.AsAdministratorAsync(async sp =>
        {
            var result = await sp.GetRequiredService<IMediaService>().DeleteMediaAsync(
                new DeleteMediaParameters { MediaId = binnedMedia.Id, MoveToRecycleBin = true });
            Assert.True(result.Success, string.Join("; ", result.Messages.Select(m => m.Message)));
            return true;
        });
        try
        {
            // C21: Content recycle bin
            await OpenAdminDarkAsync(page, "/admin/content/recyclebin", ".zauber-bin-table tbody tr", "C21-content-recycle-bin");

            // C14: Binned content item read-only workspace
            await page.Locator(".zauber-bin-table tbody tr a.zauber-bin-link").First.ClickAsync();
            await page.Locator(".zauber-ws-head .zauber-name-input").WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
            await VerifyDarkAndAxeAsync(page, "C14-binned-content-item", checkAdminTheme: true);

            // G08: Media recycle bin
            await OpenAdminDarkAsync(page, "/admin/media/recyclebin", ".zauber-bin-table tbody tr", "G08-media-recycle-bin");
        }
        finally
        {
            await BinPage.DeleteAsync(site, binnedPage.Id);
        }

        // G01: Media dashboard
        await OpenAdminDarkAsync(page, "/admin/media", ".zauber-page-title", "G01-media-dashboard");

        // F01: Structure dashboard (both tabs — ZA-1558 unconditional)
        await OpenAdminDarkAsync(page, "/admin/structure", ".zauber-page-title", "F01-structure-dashboard");
        var infoTab = page.Locator(".zauber-ws-tabs [role=tab]").Filter(new() { HasText = "Info" });
        await Assertions.Expect(infoTab).ToHaveCountAsync(1);
        await infoTab.ClickAsync();
        await AdminPage.WaitForLoadedAsync(page);
        await VerifyDarkAndAxeAsync(page, "F01-structure-dashboard-info", checkAdminTheme: true);

        // I01: Users dashboard (both tabs — ZA-1558 unconditional)
        await OpenAdminDarkAsync(page, "/admin/users", ".zauber-page-title", "I01-users-dashboard");
        var rolesTab = page.Locator(".zauber-ws-tabs [role=tab]").Filter(new() { HasText = "Latest roles" });
        await Assertions.Expect(rolesTab).ToHaveCountAsync(1);
        await rolesTab.ClickAsync();
        await AdminPage.WaitForLoadedAsync(page);
        await VerifyDarkAndAxeAsync(page, "I01-users-dashboard-roles", checkAdminTheme: true);

        // J06a: Admin 404 (in Content section)
        await OpenAdminDarkAsync(page, "/admin/content/this-page-does-not-exist", ".zauber-page-state h1", "J06a-admin-404");

        // J06b: Admin 403 (Editor visiting Settings)
        await using var editorContext = await site.NewContextAsync(1440, 900, signedIn: false, dark: true);
        var editorPage = await editorContext.NewPageAsync();
        await AdminPage.SignInAsync(editorPage, "erin@example.test", SampleSite.Password);
        await editorPage.GotoAsync("/admin/settings");
        await AdminPage.WaitForShellAsync(editorPage);
        await Assertions.Expect(editorPage.Locator(".zauber-page-state h1"))
            .ToHaveTextAsync("You don't have access to this section");
        await VerifyDarkAndAxeAsync(editorPage, "J06b-admin-403", checkAdminTheme: true);
    }

    [Fact]
    public async Task Account_and_fallback_pages_are_dark_and_axe_clean()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var email = $"darksweep-{suffix}@example.test";
        var user = await site.Data.CreateUserAsync($"Dark Sweep {suffix}", email, Constants.Roles.EditorRoleName, Ct);
        try
        {
            await using var context = await site.NewContextAsync(1440, 900, signedIn: false, dark: true);
            var page = await context.NewPageAsync();

            // J02a: ForgotPassword
            await page.GotoAsync("/Account/ForgotPassword");
            await Assertions.Expect(page.Locator("h1.zauber-page-title")).ToHaveTextAsync("Forgot your password?");
            await VerifyDarkAndAxeAsync(page, "J02a-forgot-password", checkAdminTheme: true);

            // Send reset link to get a real ResetPassword URL
            await page.Locator("#email").FillAsync(email);
            await page.GetByRole(AriaRole.Button, new() { Name = "Send reset link" }).ClickAsync();
            await Assertions.Expect(page.Locator(".zauber-alert-success")).ToBeVisibleAsync();
            await VerifyDarkAndAxeAsync(page, "J02b-forgot-password-sent", checkAdminTheme: true);

            var sent = FakeEmailProvider.Sent.Last(m => string.Equals(m.To, email, StringComparison.OrdinalIgnoreCase));
            var resetUrl = WebUtility.HtmlDecode(
                Regex.Match(sent.Body, @"href=['""](?<url>[^'""]+/Account/ResetPassword[^'""]+)['""]", RegexOptions.IgnoreCase)
                    .Groups["url"].Value);

            // J02c: ResetPassword form
            await page.GotoAsync(resetUrl);
            await Assertions.Expect(page.Locator("h1.zauber-page-title")).ToHaveTextAsync("Reset your password");
            await VerifyDarkAndAxeAsync(page, "J02c-reset-password", checkAdminTheme: true);

            // J02f: ResetPassword invalid link
            await page.GotoAsync("/Account/ResetPassword?code=not-valid");
            await Assertions.Expect(page.Locator(".zauber-alert-error")).ToBeVisibleAsync();
            await VerifyDarkAndAxeAsync(page, "J02f-reset-password-invalid", checkAdminTheme: true);

            // J03a: Register (temporarily open registration)
            await SetAllowRegistrationAsync(true);
            try
            {
                await page.GotoAsync("/Account/Register");
                await Assertions.Expect(page.Locator("h1.zauber-page-title")).ToHaveTextAsync("Create an account");
                await VerifyDarkAndAxeAsync(page, "J03a-register", checkAdminTheme: true);
            }
            finally
            {
                await SetAllowRegistrationAsync(false);
            }

            // J08a: Site 404 fallback (NotFound404)
            await page.GotoAsync("/this-page-does-not-exist-dark-sweep");
            await Assertions.Expect(page.Locator("h1.zauber-page-title")).ToHaveTextAsync("We can't find that page");
            await VerifyDarkAndAxeAsync(page, "J08a-not-found-404", checkAdminTheme: true);

            // J04a: AccessDenied (signed in)
            await using var signedInCtx = await site.NewContextAsync(1440, 900, signedIn: true, dark: true);
            var signedInPage = await signedInCtx.NewPageAsync();
            await signedInPage.GotoAsync("/Account/AccessDenied");
            await Assertions.Expect(signedInPage.Locator("h1.zauber-page-title")).ToHaveTextAsync("Access denied");
            await VerifyDarkAndAxeAsync(signedInPage, "J04a-access-denied", checkAdminTheme: true);
        }
        finally
        {
            await site.Data.AsAdministratorAsync(async sp =>
            {
                await sp.GetRequiredService<IMembershipService>().DeleteUserAsync(new DeleteUserParameters { Id = user.Id }, Ct);
                return true;
            });
        }
    }

    [Fact]
    public async Task Installer_and_new_site_fallback_are_dark_and_axe_clean()
    {
        var root = Path.Combine(Path.GetTempPath(), "zauber-dark-installer-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(root);
        WebApplication? app = null;
        try
        {
            var appSettingsPath = Path.Combine(root, "appsettings.json");
            await File.WriteAllTextAsync(appSettingsPath, """
                {
                  "Zauber": {
                    "DatabaseProvider": "",
                    "ConnectionString": ""
                  }
                }
                """, Ct);

            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                ContentRootPath = root,
                WebRootPath = Path.Combine(root, "wwwroot"),
                EnvironmentName = "Production"
            });
            builder.Configuration.Sources.Clear();
            builder.Configuration.AddJsonFile(appSettingsPath, optional: false, reloadOnChange: false);
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.AddZauberCms();

            app = builder.Build();
            app.AddZauberCms<App>();
            await app.StartAsync(Ct);
            var baseUrl = app.Urls.First().TrimEnd('/');

            await using var context = await site.Browser.NewContextAsync(new BrowserNewContextOptions
            {
                BaseURL = baseUrl,
                ViewportSize = new ViewportSize { Width = 1440, Height = 900 },
                ColorScheme = ColorScheme.Dark
            });
            await context.AddCookiesAsync([AdminThemes.DarkCookie(baseUrl)]);
            var page = await context.NewPageAsync();

            // J05a: Installer Database step (dark)
            await page.GotoAsync("/install", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
            await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("Where should the site keep its content?");
            await Assertions.Expect(page.Locator("html")).ToHaveAttributeAsync("data-zauber-theme", "dark");
            Assert.Equal(DarkSurface, await BackgroundAsync(page, "body"));
            Assert.Equal(DarkCanvas, await BackgroundAsync(page, ".rail"));
            await VerifyDarkAndAxeAsync(page, "J05a-installer-database", checkAdminTheme: false);

            // Set up SQLite database -> Administrator step (J05e)
            var dbPath = Path.Combine(root, "dark-install.db");
            await page.Locator("#db-file").FillAsync(dbPath);
            await page.GetByRole(AriaRole.Button, new() { Name = "Set up the database" }).ClickAsync();
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await Assertions.Expect(page.Locator("section[data-pane=\"admin\"]")).ToBeVisibleAsync();
            await VerifyDarkAndAxeAsync(page, "J05e-installer-setup-admin", checkAdminTheme: false);

            // Complete install with no starter kit so "/" renders NewSite (J08c)
            await page.Locator("#admin-name").FillAsync("Ada Admin");
            await page.Locator("#admin-email").FillAsync("ada@example.test");
            await page.Locator("#admin-password").FillAsync("Sample-Passw0rd");
            await page.Locator("section[data-pane=\"admin\"] button[data-go=\"next\"]").ClickAsync();
            await Assertions.Expect(page.Locator("section[data-pane=\"site\"]")).ToBeVisibleAsync();
            await page.Locator("#site-name").FillAsync("Dark Sample");
            await page.Locator("section[data-pane=\"site\"] button[data-go=\"next\"]").ClickAsync();
            await Assertions.Expect(page.Locator("section[data-pane=\"starter\"]")).ToBeVisibleAsync();
            await page.Locator("section[data-pane=\"starter\"] button[data-go=\"next\"]").ClickAsync();
            await Assertions.Expect(page.Locator("section[data-pane=\"review\"]")).ToBeVisibleAsync();
            await VerifyDarkAndAxeAsync(page, "J05h-installer-review", checkAdminTheme: false);

            await page.GetByRole(AriaRole.Button, new() { Name = "Install" }).ClickAsync();
            // ZA-1556: wait for the post-install redirect to /admin rather than racy NetworkIdle
            await AdminPage.WaitForUrlAsync(page, u => new Uri(u).AbsolutePath.StartsWith("/admin", StringComparison.Ordinal));

            // J08c: NewSite fallback page in dark mode
            await page.GotoAsync("/", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
            await Assertions.Expect(page.Locator("h1.zauber-page-title")).ToHaveTextAsync("New install");
            await VerifyDarkAndAxeAsync(page, "J08c-new-site", checkAdminTheme: true);
        }
        finally
        {
            if (app != null)
            {
                await app.StopAsync(Ct);
                await app.DisposeAsync();
            }

            SqliteConnection.ClearAllPools();
            try { Directory.Delete(root, recursive: true); } catch { }
        }
    }

    private static async Task OpenAdminDarkAsync(IPage page, string path, string waitSelector, string label)
    {
        await AdminPage.GotoAsync(page, path);
        await page.Locator(waitSelector).First.WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
        await AdminPage.AssertNoErrorAsync(page);
        await VerifyDarkAndAxeAsync(page, label, checkAdminTheme: true);
    }

    private static async Task VerifyDarkAndAxeAsync(IPage page, string label, bool checkAdminTheme)
    {
        if (checkAdminTheme)
        {
            Assert.True(await AdminThemes.IsDarkAsync(page), $"{label}: expected dark theme (standard-dark + data-zauber-theme=\"dark\").");
            Assert.Equal(DarkCanvas, await BackgroundAsync(page, "body"));
        }

        if (!string.IsNullOrWhiteSpace(ShotsDir))
        {
            Directory.CreateDirectory(ShotsDir);
            await page.ScreenshotAsync(new PageScreenshotOptions
            {
                Path = Path.Combine(ShotsDir, $"{label}__dark-1440.png"),
                Animations = ScreenshotAnimations.Disabled,
                Caret = ScreenshotCaret.Hide
            });
        }

        var violations = await AxeReport.RunAsync(page);
        Assert.True(violations.Count == 0,
            $"axe WCAG 2.2 AA violations on {label} (dark):\n" +
            string.Join("\n", violations.Select(v =>
                $"{v.Rule} ({v.Impact}): {v.Help} [{string.Join(", ", v.Nodes.Select(n => n.Target))}]")));
    }

    private static Task<string> BackgroundAsync(IPage page, string selector) =>
        page.EvaluateAsync<string>("s => getComputedStyle(document.querySelector(s)).backgroundColor", selector);

    private Task SetAllowRegistrationAsync(bool allow) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            var data = sp.GetRequiredService<IDataService>();
            var settings = await data.GetGlobalSettings();
            settings.AllowRegistration = allow;
            await data.SaveGlobalDataAsync(new SaveGlobalDataParameters
            {
                Alias = Constants.GlobalSettings,
                Data = JsonSerializer.Serialize(settings)
            }, Ct);
            return true;
        });
}
