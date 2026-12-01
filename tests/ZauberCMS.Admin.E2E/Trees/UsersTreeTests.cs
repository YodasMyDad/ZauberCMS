using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;

namespace ZauberCMS.Admin.E2E.Trees;

/// <summary>
/// Roadmap R2.14 (RV-21, AD-1; mock-ups <c>screens-05-12/s09-b</c>, <c>admin/p04-*</c>): the Users section's tree is
/// one Roles group. A role opens its users list and is selected there and on its own page; there are no user nodes;
/// each role shows its own icon (the installer's Admin and Member ones); the Admin role has no "…", the others Delete.
/// </summary>
public class UsersTreeTests(AdminSite site)
{
    [Fact]
    public async Task Role_opens_users_list_and_admin_has_no_menu()
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/users");

        var names = await page.Locator(".rz-sidebar [role=tree] .zauber-tree-name").AllInnerTextsAsync();
        Assert.Equal(["Admin", "Editor", "Member"], names.Select(n => n.Trim()).ToList());
        // Each role's own icon: the installer's for Admin and Member, the seed's for Editor
        Assert.Equal(["admin_panel_settings", "edit_note", "badge"],
            (await page.Locator(".rz-sidebar [role=tree] .rz-treenode-label > .rzi:first-child").AllInnerTextsAsync())
            .Select(n => n.Trim()).ToList());

        // Admin: no items, so no "…", and the Menu key opens nothing
        var admin = SidebarTree.Row(page, "Admin");
        await admin.HoverAsync();
        Assert.Equal(0, await admin.Locator("[data-zauber-node-action]").CountAsync());

        // Another role: "…" with Delete, and no "+" (users are not made in the tree)
        var editor = SidebarTree.Row(page, "Editor");
        await (await SidebarTree.ActionAsync(editor, "more")).ClickAsync();
        Assert.Equal(["Delete"], await SidebarTree.MenuItemsAsync(page));
        Assert.Equal(0, await editor.Locator("[data-zauber-node-action=create]").CountAsync());
        await SidebarTree.CloseMenuAsync(page);

        // A role opens its users list, and is selected there
        await editor.ClickAsync();
        // An in-page navigation: the address changes without a load
        await page.WaitForFunctionAsync("id => location.pathname.toLowerCase().endsWith('/admin/users/list/' + id)",
            site.Data.EditorRoleId.ToString("D"));
        await page.WaitForFunctionAsync("() => document.querySelector('.rz-sidebar [aria-selected=\"true\"] .zauber-tree-name')?.title === 'Editor'");

        // The role's own page selects it too; a user's page selects none
        await AdminPage.GotoAsync(page, $"/admin/users/editrole/{site.Data.EditorRoleId}");
        await page.WaitForFunctionAsync("() => document.querySelector('.rz-sidebar [aria-selected=\"true\"] .zauber-tree-name')?.title === 'Editor'");
        await AdminPage.GotoAsync(page, $"/admin/users/edit/{site.Data.EditorUserId}");
        await page.Locator(".rz-sidebar [role=tree]").WaitForAsync();
        await page.WaitForFunctionAsync("() => !document.querySelector('.rz-sidebar [aria-selected=\"true\"]')");
        await AdminPage.AssertNoErrorAsync(page);
    }
}
