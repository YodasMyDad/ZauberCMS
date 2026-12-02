using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Components;
using ZauberCMS.Core;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Installer.Interfaces;
using ZauberCMS.Core.Installer.Parameters;
using ZauberCMS.Core.Membership.Models;

namespace ZauberCMS.Admin.E2E.Dashboards;

/// <summary>
/// R8.1 acceptance tests:
/// - <see cref="Every_empty_list_shows_a_working_action"/> starts a fresh empty SQLite site (installed with only the
///   administrator, zero pages/types/media/dictionary items) and verifies each empty state offers a real working action
///   (or no action where none applies, e.g., empty recycle bin).
/// - <see cref="Links_to_closed_sections_are_text"/> verifies cross-section links render as plain text (not <c>&lt;a&gt;</c>)
///   for users without access to the target section, and the non-admin Settings landing renders <c>AdminEmptyState</c>
///   with no stray "Create content type" button.
/// </summary>
public class EmptyStatesTests(AdminSite site)
{
    private static readonly bool CaptureShots =
        string.Equals(Environment.GetEnvironmentVariable("ZAUBER_CAPTURE_AFTER_SHOTS"), "1", StringComparison.Ordinal);

    private static string ShotsDir => @"C:\Projects\ZauberCMS-artifacts\after-p8\p8a";

    [Fact]
    public async Task Every_empty_list_shows_a_working_action()
    {
        var ct = TestContext.Current.CancellationToken;
        var root = Path.Combine(Path.GetTempPath(), "zauber-e2e-empty", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "wwwroot"));
        WebApplication? app = null;

        try
        {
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
                ["Zauber:DatabaseProvider"] = "Sqlite",
                ["Zauber:ConnectionString"] = $"DataSource={Path.Combine(root, "empty.db")}",
                ["Zauber:AdminDefaultLanguage"] = "en-US",
                ["Zauber:UploadFolderName"] = "media",
                ["Zauber:NewUserStartingRole"] = "Member",
                ["Zauber:Plugins:StorageProvider"] = "ZauberCMS.Core.Providers.DiskStorageProvider",
                ["Zauber:Plugins:EmailProvider"] = typeof(FakeEmailProvider).FullName,
                ["Zauber:Jobs:DailyCleanup"] = "false",
                ["Zauber:Jobs:SitemapGenerator"] = "false",
                ["Zauber:Identity:LoginRateLimit:PermitLimit"] = "1000",
                ["Zauber:Identity:LoginRateLimit:WindowMinutes"] = "5"
            });
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.AddZauberCms();

            app = builder.Build();
            app.AddZauberCms<App>();
            await app.StartAsync(ct);
            var baseUrl = app.Urls.First().TrimEnd('/');

            using (var scope = app.Services.CreateScope())
            {
                var install = scope.ServiceProvider.GetRequiredService<IInstallService>();
                var installed = await install.InstallAsync(new InstallParameters
                {
                    AdminName = SampleSite.AdminName,
                    AdminEmail = SampleSite.AdminEmail,
                    AdminPassword = SampleSite.Password,
                    SiteName = "Empty Test Site"
                }, ct);
                Assert.True(installed.Success);
            }

            await using var context = await site.Browser.NewContextAsync(new BrowserNewContextOptions
            {
                BaseURL = baseUrl,
                ViewportSize = new ViewportSize { Width = 1440, Height = 900 },
                ReducedMotion = ReducedMotion.Reduce
            });
            var page = await context.NewPageAsync();
            await AdminPage.SignInAsync(page, SampleSite.AdminEmail, SampleSite.Password);

            // 1. Content dashboard on a brand-new site (s10-b / s10-a): Welcome card + no-types empty card with working "Go to Structure"
            await AdminPage.WaitForLoadedAsync(page);
            await Assertions.Expect(page.Locator(".zauber-dash-welcome h2")).ToHaveTextAsync($"Welcome, {SampleSite.AdminName}");
            await Assertions.Expect(page.Locator("[data-zauber-unpublished-card]")).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator(".zauber-list-search")).ToHaveCountAsync(0);
            var goToStructure = page.Locator(".zauber-dash-landing").GetByRole(AriaRole.Button, new() { Name = "Go to Structure" });
            await Assertions.Expect(goToStructure).ToBeVisibleAsync();
            Assert.Empty(await AxeReport.RunAsync(page));
            if (CaptureShots)
            {
                Directory.CreateDirectory(ShotsDir);
                await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(ShotsDir, "c01-empty-1440-light.png") });
            }

            // Clicking "Go to Structure" works and lands on empty Structure dashboard
            await goToStructure.ClickAsync();
            await AdminPage.WaitForUrlAsync(page, url => new Uri(url).AbsolutePath == "/admin/structure");
            await AdminPage.WaitForLoadedAsync(page);

            // 2. Structure empty list (s10-a): "No content types yet" with working "Create content type" button and no filter toolbar (ZA-1475)
            await Assertions.Expect(page.Locator(".zauber-list-search")).ToHaveCountAsync(0);
            var createType = page.Locator(".zauber-empty").GetByRole(AriaRole.Button, new() { Name = "Create content type" });
            await Assertions.Expect(createType).ToBeVisibleAsync();
            Assert.Empty(await AxeReport.RunAsync(page));
            if (CaptureShots)
            {
                await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(ShotsDir, "f01-empty-1440-light.png") });
            }

            await createType.ClickAsync();
            await AdminPage.WaitForUrlAsync(page, url => new Uri(url).AbsolutePath.StartsWith(Urls.AdminStructureCreateContentType, StringComparison.OrdinalIgnoreCase));

            // 3. Media empty list: "No media yet" with working "Upload files" & "Create folder" buttons and no filter toolbar (ZA-1475)
            await AdminPage.GotoAsync(page, "/admin/media");
            await AdminPage.WaitForLoadedAsync(page);
            await Assertions.Expect(page.Locator(".zauber-list-search")).ToHaveCountAsync(0);
            var uploadBtn = page.Locator(".zauber-empty").GetByRole(AriaRole.Button, new() { Name = "Upload files" });
            await Assertions.Expect(uploadBtn).ToBeVisibleAsync();
            Assert.Empty(await AxeReport.RunAsync(page));
            if (CaptureShots)
            {
                await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(ShotsDir, "g01-empty-1440-light.png") });
            }

            await uploadBtn.ClickAsync();
            await Assertions.Expect(page.Locator("[role=\"dialog\"]").Last).ToBeVisibleAsync();

            // 4. Dictionary empty list: working "Create dictionary item" button
            await AdminPage.GotoAsync(page, "/admin/settings/languagedictionaries");
            await AdminPage.WaitForLoadedAsync(page);
            var createDict = page.Locator(".zauber-empty").GetByRole(AriaRole.Button, new() { Name = "Create dictionary item" });
            await Assertions.Expect(createDict).ToBeVisibleAsync();
            await createDict.ClickAsync();
            await Assertions.Expect(page.Locator("[role=\"dialog\"]").Last).ToBeVisibleAsync();

            // 5. Empty Content recycle bin: AdminEmptyState with NO action button
            await AdminPage.GotoAsync(page, "/admin/content/recyclebin");
            await AdminPage.WaitForLoadedAsync(page);
            await Assertions.Expect(page.Locator(".zauber-empty")).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator(".zauber-empty button")).ToHaveCountAsync(0);
        }
        finally
        {
            if (app != null)
            {
                await app.StopAsync(ct);
                await app.DisposeAsync();
            }

            SqliteConnection.ClearAllPools();
            if (Directory.Exists(root))
            {
                try { Directory.Delete(root, recursive: true); } catch { /* best effort cleanup */ }
            }
        }
    }

    [Fact]
    public async Task Links_to_closed_sections_are_text()
    {
        var ct = TestContext.Current.CancellationToken;
        // 1. Sign in as Erin Editor (has Content and Media only — NO Structure, NO Settings, NO Users)
        await using (var context = await site.NewContextAsync(width: 1440, height: 900, signedIn: false))
        {
            var page = await context.NewPageAsync();
            await AdminPage.SignInAsync(page, "erin@example.test", SampleSite.Password);
            await AdminPage.WaitForLoadedAsync(page);

            // Open About us -> Info view: Content type must be plain text, NOT an <a> link to Structure
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{site.Data.AboutId}");
            await AdminPage.WaitForLoadedAsync(page);
            await page.Locator(".zauber-viewbar").GetByRole(AriaRole.Radio, new() { Name = "Info" }).ClickAsync();
            var infoCard = page.Locator(".zauber-info:visible");
            await infoCard.WaitForAsync();
            await Assertions.Expect(infoCard.Locator("a[href*=\"/admin/structure/\"]")).ToHaveCountAsync(0);
            await Assertions.Expect(infoCard.GetByRole(AriaRole.Definition).Filter(new() { HasText = "Content page" })).ToBeVisibleAsync();

            // Open Hero media item -> Info view: links to Content work, links to closed Users section do NOT exist
            await AdminPage.GotoAsync(page, $"/admin/media/updatemedia/{site.Data.HeroImageId}");
            await AdminPage.WaitForLoadedAsync(page);
            await page.Locator(".zauber-viewbar").GetByRole(AriaRole.Radio, new() { Name = "Info" }).ClickAsync();
            await page.Locator(".zauber-info:visible").WaitForAsync();
            await Assertions.Expect(page.Locator(".zauber-info:visible a[href*=\"/admin/users/\"]")).ToHaveCountAsync(0);
        }

        // 2. Non-admin Settings landing (H01, p40-a / p40-b): create a temporary role/user with Settings access only
        var roleName = $"SettingsViewer-{Guid.NewGuid():N}"[..24];
        var email = $"settings-{Guid.NewGuid():N}"[..16] + "@example.test";
        Guid? userId = null;
        Guid? roleId = null;
        try
        {
            using (var scope = site.Services.CreateScope())
            {
                var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<Role>>();
                var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
                var role = new Role { Name = roleName };
                role.SetAllowedSections([Constants.Sections.SettingsSection]);
                Assert.True((await roleManager.CreateAsync(role)).Succeeded);
                roleId = role.Id;

                var user = new User { UserName = email, Email = email, Name = "Sam Settings", EmailConfirmed = true };
                Assert.True((await userManager.CreateAsync(user, SampleSite.Password)).Succeeded);
                Assert.True((await userManager.AddToRoleAsync(user, roleName)).Succeeded);
                userId = user.Id;

                var cache = scope.ServiceProvider.GetRequiredService<ZauberCMS.Core.Shared.Services.ICacheService>();
                cache.ClearCachedItemsWithPrefix(nameof(Role));
                cache.ClearCachedItemsWithPrefix(nameof(User));
            }

            foreach (var (suffix, width, height, dark) in new (string, int, int, bool)[]
            {
                ("1440-light", 1440, 900, false),
                ("1440-dark", 1440, 900, true),
                ("390-light", 390, 844, false)
            })
            {
                await using var ctx = await site.NewContextAsync(width: width, height: height, signedIn: false, dark: dark);
                var page = await ctx.NewPageAsync();
                await AdminPage.SignInAsync(page, email, SampleSite.Password);
                await AdminPage.WaitForUrlAsync(page, url => new Uri(url).AbsolutePath == "/admin/settings");
                await AdminPage.WaitForLoadedAsync(page);

                // Must show AdminEmptyState ("Choose a setting from the navigation"), NO "Create content type" button!
                await Assertions.Expect(page.Locator(".zauber-ws-icon .rzi")).ToHaveTextAsync("settings");
                await Assertions.Expect(page.Locator(".zauber-empty h2")).ToHaveTextAsync("Choose a setting from the navigation");
                await Assertions.Expect(page.GetByRole(AriaRole.Button, new() { Name = "Create content type" })).ToHaveCountAsync(0);
                await Assertions.Expect(page.Locator(".zauber-empty button")).ToHaveCountAsync(0);
                Assert.Empty(await AxeReport.RunAsync(page));
                Assert.Empty(await AxeReport.RunRulesAsync(page, "landmark-unique"));

                if (CaptureShots)
                {
                    Directory.CreateDirectory(ShotsDir);
                    await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(ShotsDir, $"h01-settings-landing-{suffix}.png") });
                }
            }
        }
        finally
        {
            using var scope = site.Services.CreateScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<Role>>();
            if (userId is { } uid && await userManager.FindByIdAsync(uid.ToString()) is { } u)
            {
                await userManager.DeleteAsync(u);
            }

            if (roleId is { } rid && await roleManager.FindByIdAsync(rid.ToString()) is { } r)
            {
                await roleManager.DeleteAsync(r);
            }
        }
    }
}
