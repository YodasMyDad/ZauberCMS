using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Core;
using ZauberCMS.Core.Extensions;

namespace ZauberCMS.Admin.E2E.Users;

/// <summary>
/// Roadmap R7.8 (guide §7.10; mock-ups <c>admin/p02-a</c>, <c>p02-b</c>, <c>p04-f</c>, <c>p04-g</c>,
/// <c>p12-a</c>…<c>p12-e</c>; RV-42): a role's page on the one editor surface. Sections is the first tab, the role's
/// own tabs follow; Add tab, Edit tab and Add property in the tab row, "Add a tab first" while the role has no tab of
/// its own; section access is the checkbox list with each section's name, what the editor can't open disabled (D68);
/// the Admin role keeps its name and has no Actions. The tests make roles and users of their own and delete them when
/// done, so they run alone (TreeDataChangesCollection).
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class RolesTests(AdminSite site)
{
    private const string Panel = "[data-zauber-panel]";

    [Fact]
    public async Task Remove_section_access_hides_section_for_user()
    {
        var ct = TestContext.Current.CancellationToken;
        var role = await UsersData.CreateRoleAsync(site, "Test reviewers",
            [Constants.Sections.ContentSection, Constants.Sections.MediaSection]);
        var rene = await site.Data.CreateUserAsync("Rene Reviewer", "rene.reviewer@example.test", "Test reviewers", ct);
        try
        {
            // Rene opens Content and Media
            await using var theirs = await site.NewContextAsync(1440, 900, signedIn: false);
            var theirPage = await theirs.NewPageAsync();
            await AdminPage.SignInAsync(theirPage, "rene.reviewer@example.test", SampleSite.Password);
            var sections = theirPage.Locator(".rz-header nav[aria-label=\"Sections\"] a");
            await Assertions.Expect(sections).ToHaveTextAsync(["Content", "Media"]);

            // The role's Sections tab: the help beside the label, a checkbox per section by its name, none disabled for
            // an administrator (p04-f)
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/users/editrole/{role.Id}");
            await AdminPage.WaitForLoadedAsync(page);
            await Assertions.Expect(page.Locator(".zauber-ws-head input.zauber-name-input[name=Name]")).ToHaveValueAsync("Test reviewers");
            await Assertions.Expect(page.Locator(".zauber-ws-tabs [role=tab]")).ToHaveTextAsync(["Sections"]);
            var card = page.Locator("[role=tabpanel]:not([hidden])");
            await Assertions.Expect(card.Locator(".zauber-prop-label .zauber-help"))
                .ToHaveTextAsync("Users in this role can open these sections of the admin. With none ticked, the role gives no access to the admin.");
            var labels = card.Locator(".rz-chkbox-label");
            await Assertions.Expect(labels).ToHaveTextAsync(["Content", "Media", "Structure", "Settings", "Users"]);
            await Assertions.Expect(card.Locator(".rz-chkbox.rz-state-disabled, .rz-chkbox-box.rz-state-disabled")).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator(".zauber-footer-actions .rz-breadcrumb-item")).ToHaveTextAsync(["Users", "Test reviewers"]);
            Assert.Empty(await AxeReport.RunAsync(page));

            // Media taken away and saved
            await card.Locator(".rz-chkbox-box").Nth(1).ClickAsync();
            await page.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
            await Assertions.Expect(ToastTitle(page, "'Test reviewers' saved")).ToBeVisibleAsync();
            Assert.Equal([Constants.Sections.ContentSection], (await UsersData.RoleAsync(site, role.Id))!.GetAllowedSections());

            // Rene's admin, loaded again: Content only, and Media is refused
            await AdminPage.GotoAsync(theirPage, "/admin/content");
            await Assertions.Expect(sections).ToHaveTextAsync(["Content"]);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await UsersData.DeleteUserIfThereAsync(site, rene.Id);
            await UsersData.DeleteRoleAsync(site, role.Id);
        }
    }

    [Fact]
    public async Task Role_without_tabs_asks_for_a_tab_first()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();

        // A new role (p12-a): the shield_person tile, the name box focused and empty with no placeholder, Sections, the
        // hint in Add property's place, no Actions; Users / Create role
        await AdminPage.GotoAsync(page, "/admin/users/addrole");
        var name = page.Locator(".zauber-ws-head input.zauber-name-input[name=Name]");
        await Assertions.Expect(name).ToBeFocusedAsync();
        await Assertions.Expect(name).ToHaveValueAsync("");
        Assert.Null(await name.GetAttributeAsync("placeholder"));
        await Assertions.Expect(page.Locator(".zauber-ws-head button.zauber-ws-icon .rzi")).ToHaveTextAsync("shield_person");
        await Assertions.Expect(page.Locator(".zauber-ws-actions")).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(".zauber-footer-actions .rz-breadcrumb-item")).ToHaveTextAsync(["Users", "Create role"]);
        var tools = page.Locator(".zauber-ws-tools");
        await Assertions.Expect(tools.Locator(".zauber-users-hint")).ToHaveTextAsync("Add a tab first, then add properties to it.");
        await Assertions.Expect(tools.Locator(".rz-button")).ToHaveTextAsync([new System.Text.RegularExpressions.Regex("Add tab")]);
        Assert.Empty(await AxeReport.RunAsync(page));

        // Named and saved, then a tab: shown at once, empty, with Add property and Delete this tab (p02-b); the tab row's
        // tools are Add tab, Edit tab and Add property
        await name.FillAsync("Test tabs");
        await page.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        await Assertions.Expect(ToastTitle(page, "'Test tabs' saved")).ToBeVisibleAsync();
        var role = await site.Data.AsAdministratorAsync(async sp =>
            (await Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions
                .GetRequiredService<ZauberCMS.Core.Membership.Interfaces.IMembershipService>(sp)
                .QueryRolesAsync(new ZauberCMS.Core.Membership.Parameters.QueryRolesParameters { AmountPerPage = 200 }))
            .Items.Single(r => r.Name == "Test tabs"));
        try
        {
            await AdminPage.GotoAsync(page, $"/admin/users/editrole/{role.Id}");
            await tools.GetByRole(AriaRole.Button, new() { Name = "Add tab" }).ClickAsync();
            var panel = page.Locator(Panel);
            await panel.Locator("input[name=tabName]").FillAsync("Address");
            // A new tab's panel names its button by what it does (R5.2, the shared Add tab panel)
            await panel.GetByRole(AriaRole.Button, new() { Name = "Add tab", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator(".zauber-ws-tabs [role=tab]")).ToHaveTextAsync(["Sections", "Address"]);
            await Assertions.Expect(page.Locator(".zauber-ws-tabs [role=tab]").Nth(1)).ToHaveAttributeAsync("aria-selected", "true");
            var empty = page.Locator("[role=tabpanel]:not([hidden]) .zauber-empty");
            await Assertions.Expect(empty.Locator("h2")).ToHaveTextAsync("This tab has no properties.");
            await Assertions.Expect(empty.Locator(".zauber-empty-text")).ToHaveTextAsync("Add a property, or delete the tab.");
            await Assertions.Expect(tools.Locator(".zauber-users-hint")).ToHaveCountAsync(0);
            await Assertions.Expect(tools.Locator(".rz-button")).ToHaveTextAsync([new System.Text.RegularExpressions.Regex("Add tab"),
                new System.Text.RegularExpressions.Regex("Edit tab"), new System.Text.RegularExpressions.Regex("Add property")]);
            Assert.Empty(await AxeReport.RunAsync(page));

            // Back on Sections, the tools are Add tab alone (the role has a tab now: no hint)
            await page.Locator(".zauber-ws-tabs [role=tab]").First.ClickAsync();
            await Assertions.Expect(tools.Locator(".rz-button")).ToHaveTextAsync([new System.Text.RegularExpressions.Regex("Add tab")]);
            await Assertions.Expect(tools.Locator(".zauber-users-hint")).ToHaveCountAsync(0);

            // Delete this tab: gone, the hint back
            await page.Locator(".zauber-ws-tabs [role=tab]").Nth(1).ClickAsync();
            await empty.GetByRole(AriaRole.Button, new() { Name = "Delete this tab" }).ClickAsync();
            await Assertions.Expect(page.Locator(".zauber-ws-tabs [role=tab]")).ToHaveTextAsync(["Sections"]);
            await Assertions.Expect(tools.Locator(".zauber-users-hint")).ToHaveTextAsync("Add a tab first, then add properties to it.");

            // The role's Actions: Delete, which asks "Delete 'Test tabs'?" with what its users lose, a red Delete (p12-b)
            await page.Locator(".zauber-ws-actions [data-zauber-actions]").ClickAsync();
            await page.Locator(".rz-context-menu .rz-navigation-item-text").GetByText("Delete", new() { Exact = true }).ClickAsync();
            var confirm = page.Locator(".rz-dialog");
            await Assertions.Expect(confirm.Locator("h2").First).ToHaveTextAsync("Delete 'Test tabs'?");
            await Assertions.Expect(confirm).ToContainTextAsync("Its users lose the role, and with it the sections it opens. This can't be undone.");
            await Assertions.Expect(confirm.GetByRole(AriaRole.Button, new() { Name = "Cancel" })).ToBeFocusedAsync();
            await confirm.GetByRole(AriaRole.Button, new() { Name = "Delete", Exact = true }).ClickAsync();
            // The page has nothing unsaved (the tab was added and deleted again): it leaves for Users
            await AdminPage.WaitForUrlAsync(page, url => url.EndsWith("/admin/users", StringComparison.OrdinalIgnoreCase));
            Assert.Null(await UsersData.RoleAsync(site, role.Id));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await UsersData.DeleteRoleAsync(site, role.Id);
        }
    }

    [Fact]
    public async Task Sections_you_cannot_open_are_disabled_and_admin_is_refused()
    {
        var ct = TestContext.Current.CancellationToken;
        // Someone who manages Users and opens Content, no administrator (D68)
        var managers = await UsersData.CreateRoleAsync(site, "Test managers",
            [Constants.Sections.ContentSection, Constants.Sections.UsersSection]);
        var mo = await site.Data.CreateUserAsync("Mo Manager", "mo.manager@example.test", "Test managers", ct);
        try
        {
            await using var context = await site.NewContextAsync(1440, 900, signedIn: false);
            var page = await context.NewPageAsync();
            await AdminPage.SignInAsync(page, "mo.manager@example.test", SampleSite.Password);

            // Their own role: the sections they can't open are disabled, and the caption says why (p04-f)
            await AdminPage.GotoAsync(page, $"/admin/users/editrole/{managers.Id}");
            var card = page.Locator("[role=tabpanel]:not([hidden])");
            await Assertions.Expect(card.Locator(".zauber-users-sections-limit")).ToHaveTextAsync("You can only give sections you can open yourself.");
            var boxes = card.Locator(".rz-chkbox-box");
            await Assertions.Expect(boxes).ToHaveCountAsync(5);
            var disabled = await boxes.EvaluateAllAsync<bool[]>("bs => bs.map(b => b.classList.contains('rz-state-disabled'))");
            Assert.Equal([false, true, true, true, false], disabled);
            Assert.Empty(await AxeReport.RunAsync(page));

            // The Admin role, and a role they are not in: said in place, with Go to Users (p12-c)
            foreach (var other in new[] { site.Data.AdminRoleId, site.Data.EditorRoleId })
            {
                await AdminPage.GotoAsync(page, $"/admin/users/editrole/{other}");
                var state = page.Locator(".zauber-page-state");
                await Assertions.Expect(state.Locator("h1")).ToHaveTextAsync("You cannot change this role");
                await Assertions.Expect(state.GetByRole(AriaRole.Link, new() { Name = "Go to Users" })).ToHaveCountAsync(1);
                await Assertions.Expect(page.Locator("input[name=Name]")).ToHaveCountAsync(0);
            }

            // A role that isn't there: "Role not found" in place
            await AdminPage.GotoAsync(page, $"/admin/users/editrole/{Guid.NewGuid()}");
            await Assertions.Expect(page.Locator(".zauber-page-state h1")).ToHaveTextAsync("Role not found");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await UsersData.DeleteUserIfThereAsync(site, mo.Id);
            await UsersData.DeleteRoleAsync(site, managers.Id);
        }

        // An administrator on the Admin role: its sentence for the sections, a read-only name saying why, no Actions
        // (p04-g)
        await using var adminContext = await site.NewContextAsync(1440, 900);
        var adminPage = await adminContext.NewPageAsync();
        await AdminPage.GotoAsync(adminPage, $"/admin/users/editrole/{site.Data.AdminRoleId}");
        var adminName = adminPage.Locator(".zauber-ws-head input.zauber-name-input[name=Name]");
        await Assertions.Expect(adminName).ToHaveAttributeAsync("readonly", new System.Text.RegularExpressions.Regex(".*"));
        await Assertions.Expect(adminPage.Locator(".zauber-ws-name-box")).ToHaveAttributeAsync("title", "The Admin role cannot be renamed");
        await Assertions.Expect(adminPage.Locator(".zauber-users-sections-note"))
            .ToHaveTextAsync("Administrators can open every section of the admin, including sections added later.");
        await Assertions.Expect(adminPage.Locator(".zauber-ws-actions [data-zauber-actions]")).ToHaveCountAsync(0);
        Assert.Empty(await AxeReport.RunAsync(adminPage));
    }

    // ZA-1241, ZA-1242: a role property's Move to another tab and Settings panels say as much as the type editor's do:
    // the property's name under "Move to another tab", the lede naming the role, the property's own tab listed but not
    // to be chosen; the settings "belong to {property} on {role} only". Before, Move was "Change tab" with no lede and
    // no current tab, and the settings named no role.
    [Fact]
    public async Task A_role_property_s_move_and_settings_panels_name_the_property_and_the_role()
    {
        var role = await UsersData.CreateRoleAsync(site, "Test panels", [], ("Profile", ["Company", "Phone"]), ("Preferences", ["Newsletter"]));
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/users/editrole/{role.Id}");
            await AdminPage.WaitForLoadedAsync(page);
            await page.Locator(".zauber-ws-tabs [role=tab]").Filter(new() { HasText = "Profile" }).ClickAsync();

            await page.GetByRole(AriaRole.Button, new() { Name = "Change the tab of Company", Exact = true }).ClickAsync();
            var panel = await SidebarTree.PanelAsync(page);
            await Assertions.Expect(panel.Locator(".bm-title")).ToHaveTextAsync("Move to another tab");
            await Assertions.Expect(panel.Locator(".zauber-panel-subtitle")).ToHaveTextAsync("Company");
            await Assertions.Expect(panel.Locator(".zauber-change-tab-lede")).ToHaveTextAsync("Move Company to another tab on Test panels. Its value is kept.");
            var options = panel.Locator(".zauber-change-tab-list [role=option]");
            await Assertions.Expect(options).ToHaveCountAsync(2);
            await Assertions.Expect(options.First).ToContainTextAsync("Profile");
            await Assertions.Expect(options.First).ToContainTextAsync("current tab");
            await Assertions.Expect(options.First).ToHaveAttributeAsync("aria-disabled", "true");
            // Preferences, the one place it can go, is chosen: Move is ready
            await Assertions.Expect(panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Move", Exact = true }))
                .ToBeEnabledAsync();
            await SidebarTree.ClosePanelAsync(page);

            await page.GetByRole(AriaRole.Button, new() { Name = "Edit the settings of Company", Exact = true }).ClickAsync();
            panel = await SidebarTree.PanelAsync(page);
            await Assertions.Expect(panel.Locator(".zauber-settings-info")).ToContainTextAsync("These settings belong to Company on Test panels only.");
            await SidebarTree.ClosePanelAsync(page);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await UsersData.DeleteRoleAsync(site, role.Id);
        }
    }

    private static ILocator ToastTitle(IPage page, string title) =>
        page.Locator(".zauber-toasts .zauber-toast-title").Filter(new LocatorFilterOptions { HasText = title });
}
