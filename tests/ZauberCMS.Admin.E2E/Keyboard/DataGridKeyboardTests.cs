using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;

namespace ZauberCMS.Admin.E2E.Keyboard;

/// <summary>
/// ZA-652 &amp; R8.2/R8.3: every built-in admin screen (Content, Media, Structure, Settings, Users dashboards and lists)
/// now uses the shared list/card pattern with plain links and buttons — no <c>RadzenDataGrid</c> keyboard trap remains.
/// Verifies Tab and Shift+Tab move cleanly across the Content dashboard's activity lists without trapping focus.
/// </summary>
public class DataGridKeyboardTests(AdminSite site)
{
    [Fact]
    public async Task ZA652_content_dashboard_has_no_data_grid_trap_and_tabs_cleanly()
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await AdminPage.WaitForLoadedAsync(page);

        // No RadzenDataGrid remains on the built-in Content dashboard (R8.2)
        await Assertions.Expect(page.Locator(".rz-data-grid-data")).ToHaveCountAsync(0);

        // Focus the first link in Your activity and Tab forward/backward cleanly
        var firstLink = page.Locator("[data-zauber-your-activity] .zauber-dash-row-name").First;
        await firstLink.FocusAsync();
        var before = await page.EvaluateAsync<string>("() => document.activeElement?.textContent?.trim() ?? ''");
        await page.Keyboard.PressAsync("Tab");
        var after = await page.EvaluateAsync<string>("() => document.activeElement?.textContent?.trim() ?? ''");
        Assert.NotEqual(before, after);

        await page.Keyboard.PressAsync("Shift+Tab");
        var back = await page.EvaluateAsync<string>("() => document.activeElement?.textContent?.trim() ?? ''");
        Assert.Equal(before, back);

        await AdminPage.AssertNoErrorAsync(page);
    }
}
