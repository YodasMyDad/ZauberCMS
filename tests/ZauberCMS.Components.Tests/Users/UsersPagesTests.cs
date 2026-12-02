using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.Admin.UsersSection;
using ZauberCMS.Components.ContextMenus;
using ZauberCMS.Components.ContextMenus.UsersMenus;
using ZauberCMS.Components.Tests.Admin;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Sections.Interfaces;
using ZauberCMS.Core.Sections.Models;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Users;

/// <summary>
/// The Users section's pages on the one editor surface (UI redesign R7.6–R7.8, guide §6.14, §7.10; RV-42): the user and
/// role pages are their forms (Enter in the name box saves; Ctrl S presses the footer's Save), their band ends with the
/// stored item's Actions, an item that isn't there or that the editor may not change is said in place (RV-27, D68), and
/// Change password is an item in a user's Actions.
/// </summary>
public class UsersPagesTests
{
    private static readonly ServiceProvider TextServices = AdminRenderer.CreateServices(_ => { });
    private static IStringLocalizer<ZauberText> Text => TextServices.GetRequiredService<IStringLocalizer<ZauberText>>();

    public static TheoryData<string, string> Editors => new()
    {
        { "Admin/UsersSection/UserEditor.razor", "LoadStoredUserAsync" },
        { "Admin/UsersSection/RoleEditor.razor", "LoadStoredRoleAsync" }
    };

    [Theory]
    [MemberData(nameof(Editors))]
    public void R7_7_the_page_is_its_form_so_enter_in_the_name_box_saves_and_ctrl_s_presses_save(string page, string _)
    {
        var source = EditorPanelFixesTests.Source(page);
        var form = source.IndexOf("<EditForm ", StringComparison.Ordinal);
        var formEnd = source.IndexOf("</EditForm>", StringComparison.Ordinal);
        var nameBox = source.IndexOf("Name=\"Name\"", StringComparison.Ordinal);
        var summary = source.IndexOf("<FormErrorSummary/>", StringComparison.Ordinal);
        var footer = source.IndexOf("<AdminFooterActions SaveSubmitsForm=\"true\">", StringComparison.Ordinal);

        // The form is the workspace (its footer a child of it, as the one surface's CSS has it), the name box and the
        // summary in it, and the footer's Save its submit button (D390, R3.7)
        Assert.Matches("<EditForm [^>]*class=\"zauber-ws\"", source);
        Assert.True(form >= 0 && nameBox > form && summary > nameBox && footer > summary && formEnd > footer,
            $"{page}: the name box, the summary and the footer are not inside the workspace's form");
        Assert.Contains("zauber-name-input", source, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Editors))]
    public void R7_7_the_band_ends_with_the_actions_menu_of_the_stored_item(string page, string loader)
    {
        var source = EditorPanelFixesTests.Source(page);
        var menu = Regex.Match(source, $"<EntityActionsMenu LoadItem=\"@{loader}\"[^>]*/>", RegexOptions.Singleline).Value;
        var actions = Regex.Match(source, "<div class=\"zauber-ws-actions\">(?<body>.*?)</div>", RegexOptions.Singleline).Groups["body"].Value;

        // At the end of the band's tools (Umbraco's workspace entity actions, ZP-230): last in the Actions slot, or the
        // slot itself when the page has no other tool (then a role with no items draws no slot); Delete is its item,
        // never a button of the page's own (ZP-280)
        Assert.True(menu.Length > 0, $"{page}: no Actions menu in the band");
        Assert.True(actions.TrimEnd().EndsWith(menu, StringComparison.Ordinal) || menu.Contains("class=\"zauber-ws-actions\"", StringComparison.Ordinal),
            $"{page}: the Actions menu is not the band's last tool");
        Assert.DoesNotContain("ButtonStyle.Danger", actions, StringComparison.Ordinal);
    }

    [Fact]
    public void R7_7_change_password_is_in_the_actions_not_a_button_and_the_user_s_absence_is_said_in_place()
    {
        var source = EditorPanelFixesTests.Source("Admin/UsersSection/UserEditor.razor");

        // Update roles stays a button (its own panel, which saves at once); Change password is the Actions' item
        Assert.Contains("Text=\"@L[\"users_updateRoles\"]\"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("L[\"users_changePassword\"]", source, StringComparison.Ordinal);
        // Not found and no access in place with Go to Users (p11-b, p11-c): no toast, no redirect, no warning box
        Assert.Matches(@"var user = await MembershipService\.GetUserAsync[^;]*;\s*if \(UserId != id\)\s*\{[^}]*\}\s*User = user;\s*if \(User == null\)\s*\{[^}]*_notFound = true;", source);
        Assert.Contains("<AdminPageState Icon=\"search_off\" Title=\"@L[\"membership_userNotFound\"]\"", source, StringComparison.Ordinal);
        Assert.Contains("Title=\"@L[\"users_cannotChangeUserTitle\"]\" Text=\"@Access.Reason\"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("OnAfterRender", source, StringComparison.Ordinal);
        Assert.DoesNotContain("TailwindAlert", source, StringComparison.Ordinal);
    }

    [Fact]
    public void R7_7_a_user_s_role_tabs_are_by_role_name_then_each_role_s_tab_order()
    {
        var source = EditorPanelFixesTests.Source("Admin/UsersSection/UserEditor.razor");

        // The tabs' SortOrder alone mixed one role's tabs with another's
        Assert.Matches(@"OrderBy\(role => role\.Name, [^)]*\)\s*\.ToList\(\);\s*RoleTabs = roles\.SelectMany\(role => role\.Tabs\.Where\(tab => !tab\.IsSystemTab\)\.OrderBy\(tab => tab\.SortOrder\)\)", source);
    }

    [Fact]
    public void R7_7_change_password_is_a_users_tree_item_before_delete()
    {
        var menu = new ChangePasswordContextMenu(null!, new SignedIn(Guid.NewGuid()), null!, null!, null!, Text);

        Assert.Equal([Constants.Sections.Trees.UsersTree], menu.TreeAlias);
        Assert.True(menu.CanShowContextMenu(TreeContextMenuSource.ArgsFor(new User { UserName = "amara" }, null, 0, 0)));
        Assert.False(menu.CanShowContextMenu(new TreeItemContextMenuEventArgs()));
        Assert.Equal("Change password…", menu.Text(new TreeItemContextMenuEventArgs()));
        Assert.Equal("password", menu.Icon(new TreeItemContextMenuEventArgs()));
        Assert.True(menu.SortOrder < new DeleteUserContextMenu(null!, null!, null!, null!, null!, null!, Text).SortOrder);
        Assert.Equal(ContextMenuGroup.General, ((ITreeContextMenu)menu).Group);
    }

    [Fact]
    public async Task R7_7_D68_someone_who_may_not_change_the_user_sets_no_password_and_is_told_why()
    {
        var asked = new List<string>();
        var access = Fake<IBackOfficeAccessService>.Create((method, _) =>
        {
            asked.Add(method.Name);
            return Task.FromResult(BackOfficeAccessResult.Deny("Only an administrator can change an administrator."));
        });
        var notifications = new NotificationService();

        await new ChangePasswordContextMenu(access, new SignedIn(Guid.NewGuid()), notifications, null!, new AppState(), Text)
            .ContextMenuAction(TreeContextMenuSource.ArgsFor(new User { UserName = "boss" }, null, 0, 0), new MenuItemEventArgs(),
                null!, new ContextMenuService(null), null!);

        // Asked before the panel (D27, D68): no panel opens (the modal service is null), the reason said under a title
        Assert.Equal([nameof(IBackOfficeAccessService.CanEditUserAsync)], asked);
        Assert.Equal([("Password not updated", "Only an administrator can change an administrator.")],
            notifications.Messages.Select(m => (m.Summary, m.Detail)));
    }

    // Named for what it checks (ZA-1215): the principal the user page gives the access service (RV-355), not the call
    [Fact]
    public void R7_7_RolesOf_is_the_user_signed_in_with_their_stored_roles_and_id()
    {
        var user = new User { Id = Guid.NewGuid(), UserName = "clara" };
        user.UserRoles.Add(new UserRole { Role = new Role { Name = "Member" } });
        user.UserRoles.Add(new UserRole { Role = new Role { Name = "Clients" } });

        var principal = UserEditor.RolesOf(user);

        // A signed-in principal with the stored roles: the replaceable access service decides what they open (D38)
        Assert.True(principal.Identity?.IsAuthenticated);
        Assert.True(principal.IsInRole("Member") && principal.IsInRole("Clients"));
        Assert.Equal(user.Id.ToString(), principal.FindFirst(ClaimTypes.NameIdentifier)?.Value);
        Assert.True(UserEditor.IsSignedInUser(principal, user.Id));
        Assert.False(UserEditor.IsSignedInUser(principal, Guid.NewGuid()));
    }

    [Fact]
    public void ZA1123_a_role_s_own_tabs_leave_out_the_hidden_system_tab()
    {
        var role = new Role { Name = "Editor" };

        // Every role starts with the hidden system tab: "has tabs" was always true (Role.Tabs.Count > 0)
        Assert.Single(role.Tabs);
        Assert.Empty(RoleEditor.OwnTabs(role));
        role.Tabs.Add(new Tab { Name = "Preferences", SortOrder = 2 });
        role.Tabs.Add(new Tab { Name = "Profile", SortOrder = 1 });
        Assert.Equal(["Profile", "Preferences"], RoleEditor.OwnTabs(role).Select(t => t.Name));
    }

    [Fact]
    public void R7_8_the_role_page_has_sections_as_its_first_tab_and_the_tab_tools_in_the_tab_row()
    {
        var source = EditorPanelFixesTests.Source("Admin/UsersSection/RoleEditor.razor");
        var tabs = source[source.IndexOf("<div class=\"zauber-ws-tabs\">", StringComparison.Ordinal)..];
        tabs = tabs[..tabs.IndexOf("<div class=\"zauber-ws-scroll\">", StringComparison.Ordinal)];

        // Sections is the first tab (it left the box), the role's own tabs follow
        Assert.Matches(@"<RadzenTabsItem>\s*<Template Context=""tabContext"">@L\[""users_sections""\]</Template>\s*</RadzenTabsItem>\s*@foreach \(var tab in RoleTabs\)", source);
        // The hint in Add property's place while the role has no tab of its own, not a toast; Edit tab and Add property
        // only on a role tab
        Assert.Contains("@L[\"users_addTabFirst\"]", tabs, StringComparison.Ordinal);
        Assert.DoesNotContain("ToastInfo(L[\"users_addTabFirst\"])", source, StringComparison.Ordinal);
        Assert.Matches(@"@if \(SelectedRoleTab is \{ \} selected\)\s*\{[^}]*users_editTab[^}]*users_addProperty", tabs);
        // A new role shows shield_person, with no placeholder in its name box (guide §6.2)
        Assert.Contains("\"shield_person\" : Role.Icon", source, StringComparison.Ordinal);
        Assert.DoesNotContain("Placeholder=", source[..source.IndexOf("@code", StringComparison.Ordinal)], StringComparison.Ordinal);
        // The Admin role's name is read-only, its tooltip saying why
        Assert.Contains("IsAdminRole ? L[\"membership_adminRoleCannotBeRenamed\", Constants.Roles.AdminRoleName].Value", source, StringComparison.Ordinal);
    }

    [Fact]
    public void R7_8_a_role_that_is_not_there_or_may_not_be_changed_is_said_in_place()
    {
        var source = EditorPanelFixesTests.Source("Admin/UsersSection/RoleEditor.razor");

        Assert.Matches(@"var role = await MembershipService\.GetRoleAsync[^;]*;\s*if \(RoleId != id\)\s*\{[^}]*\}\s*Role = role;\s*if \(Role == null\)\s*\{[^}]*_notFound = true;", source);
        Assert.Contains("<AdminPageState Icon=\"search_off\" Title=\"@L[\"membership_roleNotFound\"]\"", source, StringComparison.Ordinal);
        Assert.Contains("Title=\"@L[\"users_cannotChangeRole\"]\" Text=\"@Access.Reason\"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("OnAfterRender(bool", source, StringComparison.Ordinal);
        Assert.DoesNotContain("ToastError(message)", source, StringComparison.Ordinal);
    }

    private sealed class SignedIn(Guid userId) : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.Name, "editor"), new Claim(ClaimTypes.NameIdentifier, userId.ToString())], "Test"))));
    }
}
