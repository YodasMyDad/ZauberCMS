using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;

namespace ZauberCMS.Admin.E2E.Trees;

/// <summary>
/// Roadmap R2.15 (AD-2, RV-23; mock-up <c>shell/b03-a</c>): the Users header's "+" is Create role; the Settings
/// Languages caption's "+" lists Create language and Create dictionary item, each opening its page's Create panel.
/// </summary>
public class SectionNavActionsTests(AdminSite site)
{
    // An in-page navigation changes the address without a load
    private static readonly PageWaitForURLOptions Commit = new() { WaitUntil = WaitUntilState.Commit };

    [Fact]
    public async Task Users_plus_opens_create_role()
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/users");

        // "…" lists the header's actions
        await page.Locator(".rz-sidebar button[aria-label=\"Actions for Users\"]").ClickAsync();
        Assert.Equal(["Create role…"], await SidebarTree.MenuItemsAsync(page));
        await SidebarTree.CloseMenuAsync(page);

        // "+" runs the one Create action straight away
        await page.Locator(".rz-sidebar button[aria-label=\"Create in Users\"]").ClickAsync();
        await AdminPage.WaitForUrlAsync(page, url => url.EndsWith("/admin/users/addrole", StringComparison.OrdinalIgnoreCase), Commit);
        await AdminPage.AssertNoErrorAsync(page);
    }

    // ZA-715: Create language from the Settings tree opened its panel in place, so an open Languages list did not show
    // the new language; it opens the Languages page with its own Create panel
    [Fact]
    public async Task Settings_plus_opens_create_language()
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/settings/auditlog");

        // "+" on the Languages caption: its two Create actions, in a menu
        var plus = page.Locator(".rz-sidebar button[aria-label=\"Create in Languages\"]");
        await plus.ClickAsync();
        Assert.Equal(["Create language…", "Create dictionary item…"], await SidebarTree.MenuItemsAsync(page));
        Assert.Equal("true", await plus.GetAttributeAsync("aria-expanded"));
        await SidebarTree.ChooseAsync(page, "Create language…");

        // The Languages page with its Create panel open
        await AdminPage.WaitForUrlAsync(page, url => url.Contains("/admin/settings/languages", StringComparison.OrdinalIgnoreCase), Commit);
        await SidebarTree.PanelAsync(page);
        await SidebarTree.ClosePanelAsync(page);
        await AdminPage.WaitForUrlAsync(page, url => !url.Contains("create=", StringComparison.OrdinalIgnoreCase), Commit);
        await AdminPage.AssertNoErrorAsync(page);
    }
}
