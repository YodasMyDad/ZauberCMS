using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Core;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Membership.Parameters;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Admin.E2E.Users;

/// <summary>
/// Roadmap R7.7 (guide §7.10; mock-ups <c>admin/p04-b</c>…<c>p04-e</c>, <c>p05-*</c>, <c>p11-a</c>…<c>p11-h</c>;
/// RV-42): a user's page on the one editor surface. The band with the name and Last updated, Update roles and the
/// user's Actions (Change password…, Delete, none on your own account); the role tabs in the band, Account first; the
/// admin language only for a user whose roles open the admin; not found and no access (D68) said in place.
/// </summary>
public partial class UsersTests
{
    private const string Panel = "[data-zauber-panel]";

    [Fact]
    public async Task Edit_user_roles_and_password()
    {
        var ct = TestContext.Current.CancellationToken;
        var riley = await site.Data.CreateUserAsync("Riley Roles", "riley@example.test", Constants.Roles.StandardRoleName, ct);
        try
        {
            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/users/edit/{riley.Id}");
            await AdminPage.WaitForLoadedAsync(page);

            // The band: Back, the person tile, the name box and "Last updated …", Update roles then Actions (p04-b)
            var name = page.Locator(".zauber-ws-head input.zauber-name-input[name=Name]");
            await Assertions.Expect(name).ToHaveValueAsync("Riley Roles");
            await Assertions.Expect(page.Locator(".zauber-ws-head h1")).ToHaveTextAsync("Riley Roles");
            await Assertions.Expect(page.Locator(".zauber-ws-meta")).ToHaveTextAsync(new System.Text.RegularExpressions.Regex("Last updated .+"));
            await Assertions.Expect(page.Locator(".zauber-ws-actions .rz-button")).ToHaveTextAsync([new System.Text.RegularExpressions.Regex("Update roles"),
                new System.Text.RegularExpressions.Regex("Actions")]);
            // A member: no role tabs (no tab row), no admin language; the footer says where: Users / Riley Roles
            await Assertions.Expect(page.Locator(".zauber-ws-tabs")).ToHaveCountAsync(0);
            await Assertions.Expect(page.GetByText("Admin language")).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator(".zauber-footer-actions .rz-breadcrumb-item")).ToHaveTextAsync(["Users", "Riley Roles"]);
            Assert.Empty(await AxeReport.RunAsync(page));

            // Update roles: names only; with none ticked, "Choose at least one role." under the group and nothing saved
            await page.Locator(".zauber-ws-actions").GetByRole(AriaRole.Button, new() { Name = "Update roles" }).ClickAsync();
            var panel = page.Locator(Panel);
            await Assertions.Expect(panel.Locator(".zauber-panel-heading h2")).ToHaveTextAsync("Update roles");
            await Assertions.Expect(panel.Locator(".zauber-panel-subtitle")).ToHaveTextAsync("Riley Roles");
            await panel.Locator(".rz-chkbox-box").Nth(await RoleIndexAsync(panel, "Member")).ClickAsync();
            await panel.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
            await Assertions.Expect(panel.Locator(".zauber-field-message")).ToHaveTextAsync(new System.Text.RegularExpressions.Regex("Choose at least one role\\."));
            await Assertions.Expect(panel.Locator("[role=group][data-zauber-invalid=true]")).ToHaveCountAsync(1);
            Assert.Empty(await AxeReport.RunAsync(panel));

            // Editor instead: saved at once, and the page shows what the roles now give (the admin language: Editor
            // opens Content and Media)
            await panel.Locator(".rz-chkbox-box").Nth(await RoleIndexAsync(panel, "Editor")).ClickAsync();
            await panel.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
            await Assertions.Expect(ToastTitle(page, "Roles updated")).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator(Panel)).ToHaveCountAsync(0);
            Assert.Equal([Constants.Roles.EditorRoleName], await RoleNamesAsync(riley.Id));
            await Assertions.Expect(page.Locator(".zauber-prop-label").GetByText("Admin language")).ToHaveCountAsync(1);

            // Change password… in Actions, then Delete after a separator, in red (p11-h)
            Assert.Equal(["Change password…", "Delete"], await OpenActionsAsync(page));
            await Assertions.Expect(page.Locator(".rz-context-menu .zauber-menu-item--danger")).ToHaveTextAsync(new System.Text.RegularExpressions.Regex("Delete"));
            await page.Locator(".rz-context-menu .rz-navigation-item-text").GetByText("Change password…", new() { Exact = true }).ClickAsync();
            await Assertions.Expect(panel.Locator(".zauber-panel-heading h2")).ToHaveTextAsync("Change password");
            await Assertions.Expect(panel.Locator(".zauber-panel-subtitle")).ToHaveTextAsync("Riley Roles");
            await panel.Locator("input[name=Password]").FillAsync("Riley-New-Passw0rd");
            await panel.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
            await Assertions.Expect(ToastTitle(page, "Password updated")).ToBeVisibleAsync();

            // The new password signs them in
            await using (var signIn = await site.NewContextAsync(1280, 800, signedIn: false))
            {
                var theirs = await signIn.NewPageAsync();
                await AdminPage.SignInAsync(theirs, "riley@example.test", "Riley-New-Passw0rd");
            }

            // Delete asks "Delete 'Riley Roles'?" with what goes, Cancel first and focused, a red Delete; the page leaves
            await OpenActionsAsync(page);
            await page.Locator(".rz-context-menu .rz-navigation-item-text").GetByText("Delete", new() { Exact = true }).ClickAsync();
            var confirm = page.Locator(".rz-dialog");
            await Assertions.Expect(confirm.Locator("h2, .zauber-page-title").First).ToHaveTextAsync("Delete 'Riley Roles'?");
            await Assertions.Expect(confirm).ToContainTextAsync("Their name, email address, password and profile are erased. This can't be undone.");
            await Assertions.Expect(confirm.GetByRole(AriaRole.Button, new() { Name = "Cancel" })).ToBeFocusedAsync();
            Assert.Contains("rz-danger", await confirm.GetByRole(AriaRole.Button, new() { Name = "Delete", Exact = true }).GetAttributeAsync("class") ?? "");
            await confirm.GetByRole(AriaRole.Button, new() { Name = "Delete", Exact = true }).ClickAsync();
            await AdminPage.WaitForUrlAsync(page, url => url.EndsWith("/admin/users", StringComparison.OrdinalIgnoreCase));
            Assert.Null(await UserAsync(riley.Id));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteUserIfThereAsync(riley.Id);
        }
    }

    [Fact]
    public async Task Member_has_no_admin_language()
    {
        var ct = TestContext.Current.CancellationToken;
        // Two roles of the test's own with tabs, no sections: Clara is in both and in Member (p11-e, p11-g)
        var clients = await CreateRoleWithTabsAsync("Test clients", ("Billing", ["Company"]));
        var profile = await CreateRoleWithTabsAsync("Test profile", ("Profile", ["Phone"]), ("Preferences", ["Newsletter"]));
        var clara = await site.Data.CreateUserAsync("Clara Tabs", "clara@example.test", Constants.Roles.StandardRoleName, ct);
        await GiveRolesAsync(clara.Id, Constants.Roles.StandardRoleName, "Test clients", "Test profile");
        try
        {
            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await context.NewPageAsync();

            // Max, in Member only: the Account card holds the email address, and no admin language (p05-a)
            var max = await UserByEmailAsync("max@example.test");
            await AdminPage.GotoAsync(page, $"/admin/users/edit/{max}");
            await Assertions.Expect(page.Locator("input[name=Email]")).ToHaveValueAsync("max@example.test");
            await Assertions.Expect(page.Locator(".zauber-prop-label").GetByText("Admin language")).ToHaveCountAsync(0);

            // Erin, an editor, opens the admin: her admin language is there (p04-b)
            await AdminPage.GotoAsync(page, $"/admin/users/edit/{site.Data.EditorUserId}");
            await Assertions.Expect(page.Locator(".zauber-prop-label").GetByText("Admin language")).ToHaveCountAsync(1);

            // Clara: Account first, then the roles' tabs by role name, each role's in its own order; Account holds the
            // address only
            await AdminPage.GotoAsync(page, $"/admin/users/edit/{clara.Id}");
            var tabs = page.Locator(".zauber-ws-tabs [role=tab]");
            await Assertions.Expect(tabs).ToHaveTextAsync(["Account", "Billing", "Profile", "Preferences"]);
            await Assertions.Expect(page.Locator(".zauber-ws-tabs [role=tablist]")).ToHaveAttributeAsync("aria-label", "Tabs on Clara Tabs");
            await Assertions.Expect(page.Locator("input[name=Email]")).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator(".zauber-prop-label").GetByText("Admin language")).ToHaveCountAsync(0);
            Assert.Empty(await AxeReport.RunAsync(page));

            // Billing's Company is required: a save without it marks the tab and the field, with the summary (p11-d)
            await tabs.Nth(1).ClickAsync();
            await Assertions.Expect(page.Locator("[role=tabpanel]:not([hidden])").GetByText("Company")).ToBeVisibleAsync();
            await page.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator(".zauber-form-errors")).ToBeVisibleAsync();
            await Assertions.Expect(tabs.Nth(1)).ToContainTextAsync("1");
            var company = page.Locator("[role=tabpanel]:not([hidden]) input").First;
            await company.FillAsync("Whitfield & Co");
            await page.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
            await Assertions.Expect(ToastTitle(page, "'Clara Tabs' saved")).ToBeVisibleAsync();
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteUserIfThereAsync(clara.Id);
            await DeleteRoleAsync(clients.Id);
            await DeleteRoleAsync(profile.Id);
        }
    }

    [Fact]
    public async Task Own_page_has_no_delete_and_change_password_opens_your_account()
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        var ada = await UserByEmailAsync(SampleSite.AdminEmail);
        await AdminPage.GotoAsync(page, $"/admin/users/edit/{ada}");
        await AdminPage.WaitForLoadedAsync(page);

        // Your own address is read-only text, with where to change it under its label (p11-a)
        await Assertions.Expect(page.Locator("input[name=Email]")).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(".zauber-prop-editor .zauber-ro")).ToHaveTextAsync(SampleSite.AdminEmail);
        await Assertions.Expect(page.Locator(".zauber-prop-label .zauber-help"))
            .ToHaveTextAsync("Change your own email address and password in “Your account”, from the account menu.");
        Assert.Empty(await AxeReport.RunAsync(page));

        // Actions: Change password… only, no Delete; it opens Your account (your current password first, D72)
        Assert.Equal(["Change password…"], await OpenActionsAsync(page));
        await page.Locator(".rz-context-menu .rz-navigation-item-text").GetByText("Change password…", new() { Exact = true }).ClickAsync();
        await page.Locator(Panel + " input[name=CurrentUserName]").WaitForAsync();
        await Assertions.Expect(page.Locator(Panel + " .zauber-panel-heading h2")).ToHaveTextAsync("Your account");
        await AdminPage.AssertNoErrorAsync(page);
    }

    [Fact]
    public async Task No_access_and_not_found_are_said_in_place()
    {
        var ct = TestContext.Current.CancellationToken;
        // Someone who may open Users but is no administrator (D68): a role of the test's own with Users
        var managers = await CreateRoleWithTabsAsync("Test user managers");
        await site.Data.AsAdministratorAsync(async sp =>
        {
            var membership = sp.GetRequiredService<IMembershipService>();
            var role = (await membership.GetRoleAsync(new GetRoleParameters { Id = managers.Id }))!;
            role.SetAllowedSections([Constants.Sections.UsersSection]);
            Assert.True((await membership.SaveRoleAsync(new SaveRoleParameters { Role = role })).Success);
            return true;
        });
        var una = await site.Data.CreateUserAsync("Una Manager", "una.manager@example.test", "Test user managers", ct);
        try
        {
            await using var context = await site.NewContextAsync(width: 1440, height: 900, signedIn: false);
            var page = await context.NewPageAsync();
            await AdminPage.SignInAsync(page, "una.manager@example.test", SampleSite.Password);

            // An administrator's page: said in place with the reason and Go to Users, nothing to change (p11-b)
            var ada = await UserByEmailAsync(SampleSite.AdminEmail);
            await AdminPage.GotoAsync(page, $"/admin/users/edit/{ada}");
            var state = page.Locator(".zauber-page-state");
            await Assertions.Expect(state.Locator("h1")).ToHaveTextAsync("You cannot change this user");
            await Assertions.Expect(state.Locator(".zauber-page-state-text")).ToHaveTextAsync("Only an administrator can change an administrator.");
            await Assertions.Expect(state.GetByRole(AriaRole.Link, new() { Name = "Go to Users" })).ToHaveCountAsync(1);
            await Assertions.Expect(page.Locator("input[name=Name]")).ToHaveCountAsync(0);
            Assert.Empty(await AxeReport.RunAsync(page));

            // A user who isn't there (p11-c)
            await AdminPage.GotoAsync(page, $"/admin/users/edit/{Guid.NewGuid()}");
            await Assertions.Expect(state.Locator("h1")).ToHaveTextAsync("User not found");
            await Assertions.Expect(state.Locator(".zauber-page-state-text"))
                .ToHaveTextAsync("There’s no user at this address. They may have been deleted, or the link is out of date.");
            await state.GetByRole(AriaRole.Link, new() { Name = "Go to Users" }).ClickAsync();
            await AdminPage.WaitForUrlAsync(page, url => url.EndsWith("/admin/users", StringComparison.OrdinalIgnoreCase));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteUserIfThereAsync(una.Id);
            await DeleteRoleAsync(managers.Id);
        }
    }

    // ---- Helpers ----

    private static ILocator ToastTitle(IPage page, string title) =>
        page.Locator(".zauber-toasts .zauber-toast-title").Filter(new LocatorFilterOptions { HasText = title });

    // The place of a role's checkbox in the Update roles panel, by its label
    private static async Task<int> RoleIndexAsync(ILocator panel, string role)
    {
        var labels = await panel.Locator(".rz-checkbox-list .rz-chkbox-label").AllTextContentsAsync();
        var index = labels.Select(l => l.Trim()).ToList().IndexOf(role);
        Assert.True(index >= 0, $"No {role} in: {string.Join(", ", labels)}");
        return index;
    }

    private Task<User?> UserAsync(Guid id) => site.Data.AsAdministratorAsync(sp =>
        sp.GetRequiredService<IMembershipService>().GetUserAsync(new GetUserParameters { Id = id, Cached = false }));

    private Task<Guid> UserByEmailAsync(string email) => site.Data.AsAdministratorAsync(async sp =>
        (await sp.GetRequiredService<IMembershipService>().QueryUsersAsync(new QueryUsersParameters { SearchTerm = email }))
        .Items.Single(u => u.Email == email).Id);

    private Task<List<string>> RoleNamesAsync(Guid userId) => site.Data.AsAdministratorAsync(async sp =>
        (await sp.GetRequiredService<IMembershipService>().GetUserAsync(new GetUserParameters { Id = userId, Cached = false }))!
        .UserRoles.Select(r => r.Role.Name!).Order(StringComparer.Ordinal).ToList());

    private Task GiveRolesAsync(Guid userId, params string[] roles) => site.Data.AsAdministratorAsync(async sp =>
    {
        var membership = sp.GetRequiredService<IMembershipService>();
        var user = (await membership.GetUserAsync(new GetUserParameters { Id = userId, Cached = false }))!;
        Assert.True((await membership.SaveUserAsync(new SaveUserParameters { User = user, Roles = roles.ToList() })).Success,
            "The test user's roles were not saved");
        return true;
    });

    // A role with tabs, each with text properties; Company is required (p11-d)
    internal Task<Role> CreateRoleWithTabsAsync(string name, params (string Tab, string[] Properties)[] tabs) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            var role = new Role { Name = name };
            var order = 1;
            foreach (var (tabName, properties) in tabs)
            {
                var tab = new Tab { Name = tabName, SortOrder = order++ };
                role.Tabs.Add(tab);
                for (var i = 0; i < properties.Length; i++)
                {
                    role.Properties.Add(new PropertyType
                    {
                        Name = properties[i], Alias = properties[i].ToLowerInvariant(), TabId = tab.Id, SortOrder = i + 1,
                        IsRequired = properties[i] == "Company", Component = typeof(ZauberCMS.Components.Editors.TextProperty).FullName
                    });
                }
            }

            var saved = await sp.GetRequiredService<IMembershipService>().SaveRoleAsync(new SaveRoleParameters { Role = role });
            Assert.True(saved.Success, $"The test's role {name} was not made");
            return saved.Entity!;
        });

    internal Task DeleteRoleAsync(Guid id) => site.Data.AsAdministratorAsync(async sp =>
    {
        var membership = sp.GetRequiredService<IMembershipService>();
        if (await membership.GetRoleAsync(new GetRoleParameters { Id = id }) != null)
        {
            Assert.True((await membership.DeleteRoleAsync(new DeleteRoleParameters { Id = id })).Success, "The test's role was not deleted");
        }

        return true;
    });

    internal Task DeleteUserIfThereAsync(Guid id) => site.Data.AsAdministratorAsync(async sp =>
    {
        var membership = sp.GetRequiredService<IMembershipService>();
        if (await membership.GetUserAsync(new GetUserParameters { Id = id, Cached = false }) != null)
        {
            Assert.True((await membership.DeleteUserAsync(new DeleteUserParameters { Id = id })).Success, "The test's user was not deleted");
        }

        return true;
    });
}
