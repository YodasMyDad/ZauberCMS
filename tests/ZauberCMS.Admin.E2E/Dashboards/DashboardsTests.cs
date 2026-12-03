using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;

namespace ZauberCMS.Admin.E2E.Dashboards;

/// <summary>
/// Section landings &amp; dashboards (R8.3): Media (G01), Structure (F01 + Info tab), Settings (H01), Users (I01 + Roles tab),
/// plus WCAG 2.2 AA + landmark-unique accessibility checks across 1440 light/dark and 390 light.
/// </summary>
public class DashboardsTests(AdminSite site)
{
    private static readonly bool CaptureShots =
        string.Equals(Environment.GetEnvironmentVariable("ZAUBER_CAPTURE_AFTER_SHOTS"), "1", StringComparison.Ordinal);

    private static string ShotsDir => @"C:\Projects\ZauberCMS-artifacts\after-p8\p8a";

    [Fact]
    public async Task Each_section_landing_links_work()
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();

        // 1. Media landing (G01): no tab strip, icon photo_library, narrow Type column (ZA-1466), clicking first media row opens media item
        await AdminPage.GotoAsync(page, "/admin/media");
        await AdminPage.WaitForLoadedAsync(page);
        await Assertions.Expect(page.Locator(".zauber-ws-tabs")).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(".zauber-ws-icon .rzi")).ToHaveTextAsync("photo_library");
        await Assertions.Expect(page.Locator(".rz-data-grid")).ToHaveCountAsync(0);
        var headers = page.Locator(".zauber-list-wide .zauber-media-dash-table thead th");
        var typeBox = await headers.Nth(0).BoundingBoxAsync();
        var nameBox = await headers.Nth(1).BoundingBoxAsync();
        Assert.NotNull(typeBox);
        Assert.NotNull(nameBox);
        Assert.True(typeBox.Width < 120, $"Expected narrow Type column (<120px), got {typeBox.Width}px");
        Assert.True(nameBox.Width > typeBox.Width * 2, $"Expected Name column ({nameBox.Width}px) > 2x Type ({typeBox.Width}px)");
        var firstMedia = page.Locator(".zauber-list-wide .zauber-list-name").First;
        await Assertions.Expect(firstMedia).ToBeVisibleAsync();
        await firstMedia.ClickAsync();
        await AdminPage.WaitForUrlAsync(page, url => url.Contains("/admin/media/updatemedia/", StringComparison.OrdinalIgnoreCase));
        await AdminPage.AssertNoErrorAsync(page);

        // 2. Structure landing (F01): 2 header tabs, Info tab shows Content types / Element types / Compositions, row link opens type editor
        await AdminPage.GotoAsync(page, "/admin/structure");
        await AdminPage.WaitForLoadedAsync(page);
        await Assertions.Expect(page.Locator(".zauber-ws-tabs [role=\"tab\"]")).ToHaveCountAsync(2);
        await Assertions.Expect(page.Locator(".zauber-ws-icon .rzi")).ToHaveTextAsync("account_tree");
        await page.Locator(".zauber-ws-tabs [role=\"tab\"]").Nth(1).ClickAsync();
        await Assertions.Expect(page.GetByRole(AriaRole.Heading, new() { Name = "What's in Structure" })).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator(".zauber-ws-scroll").GetByText("Compositions", new() { Exact = true })).ToBeVisibleAsync();
        await page.Locator(".zauber-ws-tabs [role=\"tab\"]").Nth(0).ClickAsync();
        var firstType = page.Locator(".zauber-list-wide .zauber-list-name").First;
        await Assertions.Expect(firstType).ToBeVisibleAsync();
        await firstType.ClickAsync();
        await AdminPage.WaitForUrlAsync(page, url => url.Contains("/admin/structure/updatecontentype/", StringComparison.OrdinalIgnoreCase));
        await AdminPage.AssertNoErrorAsync(page);

        // 3. Users landing (I01): 2 header tabs (Latest users & Latest roles), clicking links opens user and role editors
        await AdminPage.GotoAsync(page, "/admin/users");
        await AdminPage.WaitForLoadedAsync(page);
        await Assertions.Expect(page.Locator(".zauber-ws-tabs [role=\"tab\"]")).ToHaveCountAsync(2);
        await Assertions.Expect(page.Locator(".zauber-ws-icon .rzi")).ToHaveTextAsync("group");
        var firstUser = page.Locator(".zauber-list-wide .zauber-list-name").First;
        await Assertions.Expect(firstUser).ToBeVisibleAsync();
        await firstUser.ClickAsync();
        await AdminPage.WaitForUrlAsync(page, url => url.Contains("/admin/users/edit/", StringComparison.OrdinalIgnoreCase));
        await AdminPage.AssertNoErrorAsync(page);

        await AdminPage.GotoAsync(page, "/admin/users");
        await AdminPage.WaitForLoadedAsync(page);
        var rolesTab = page.Locator(".zauber-ws-tabs [role=\"tab\"]").Nth(1);
        await rolesTab.ClickAsync();
        await Assertions.Expect(rolesTab).ToHaveAttributeAsync("aria-selected", "true");
        var firstRole = page.Locator(".zauber-list-wide a.zauber-list-name[href*=\"/admin/users/editrole/\"]").First;
        await Assertions.Expect(firstRole).ToBeVisibleAsync();
        await firstRole.ClickAsync();
        await AdminPage.WaitForUrlAsync(page, url => url.Contains("/admin/users/editrole/", StringComparison.OrdinalIgnoreCase));
        await AdminPage.AssertNoErrorAsync(page);

        // 4. Settings landing (H01): administrator redirects to Global settings (D444), no stray Create content type button
        await AdminPage.GotoAsync(page, "/admin/settings");
        await AdminPage.WaitForUrlAsync(page, url => new Uri(url).AbsolutePath == "/admin/settings/globalsettings");
        await AdminPage.AssertNoErrorAsync(page);
    }

    [Fact]
    public async Task Section_landings_pass_axe_in_light_dark_and_mobile()
    {
        if (CaptureShots)
        {
            Directory.CreateDirectory(ShotsDir);
        }

        var configs = new (string Suffix, int Width, int Height, bool Dark)[]
        {
            ("1440-light", 1440, 900, false),
            ("1440-dark", 1440, 900, true),
            ("390-light", 390, 844, false)
        };

        foreach (var (suffix, width, height, dark) in configs)
        {
            await using var context = await site.NewContextAsync(width: width, height: height, dark: dark);
            var page = await context.NewPageAsync();

            // C01 Content dashboard
            await CheckAndShotAsync(page, "/admin/content", $"c01-content-dashboard-{suffix}");

            // C13 Unpublished content panel
            await page.Locator("[data-zauber-unpublished-card]").GetByRole(AriaRole.Button, new() { Name = "Show the list" }).ClickAsync();
            var dialog = page.Locator("[role=\"dialog\"]").Last;
            await Assertions.Expect(dialog).ToBeVisibleAsync();
            await Assertions.Expect(dialog.Locator(".zauber-unpub-link:visible").First).ToBeVisibleAsync();
            await AssertAxeCleanAsync(page, $"c13-unpublished-{suffix}");
            if (CaptureShots)
            {
                await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(ShotsDir, $"c13-unpublished-{suffix}.png") });
            }

            // G01 Media dashboard
            await CheckAndShotAsync(page, "/admin/media", $"g01-media-dashboard-{suffix}");

            // F01 Structure dashboard + Info tab
            await CheckAndShotAsync(page, "/admin/structure", $"f01-structure-dashboard-{suffix}");
            await page.Locator(".zauber-ws-tabs [role=\"tab\"]").Nth(1).ClickAsync();
            await Assertions.Expect(page.GetByRole(AriaRole.Heading, new() { Name = "What's in Structure" })).ToBeVisibleAsync();
            await AssertAxeCleanAsync(page, $"f01-structure-info-{suffix}");
            if (CaptureShots)
            {
                await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(ShotsDir, $"f01-structure-info-{suffix}.png") });
            }

            // I01 Users dashboard
            await CheckAndShotAsync(page, "/admin/users", $"i01-users-dashboard-{suffix}");
        }
    }

    private static async Task CheckAndShotAsync(IPage page, string path, string name)
    {
        await AdminPage.GotoAsync(page, path);
        await AdminPage.WaitForLoadedAsync(page);
        await AdminPage.AssertNoErrorAsync(page);
        await AssertAxeCleanAsync(page, name);
        if (CaptureShots)
        {
            await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(ShotsDir, $"{name}.png") });
        }
    }

    private static async Task AssertAxeCleanAsync(IPage page, string screen)
    {
        var wcag = await AxeReport.RunAsync(page);
        Assert.True(wcag.Count == 0, $"{screen} WCAG violations: {string.Join("; ", wcag.Select(v => $"{v.Rule}: {v.Help}"))}");
        var landmarks = await AxeReport.RunRulesAsync(page, "landmark-unique");
        Assert.True(landmarks.Count == 0, $"{screen} landmark-unique violations: {string.Join("; ", landmarks.Select(v => v.Help))}");
    }
}
