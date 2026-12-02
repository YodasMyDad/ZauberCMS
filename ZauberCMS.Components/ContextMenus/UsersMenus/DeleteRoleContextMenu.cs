using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.Shared;
using ZauberCMS.Core;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Membership.Parameters;
using ZauberCMS.Core.Sections.Interfaces;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.ContextMenus.UsersMenus;

/// <summary>
/// Deletes a role from its node under Roles in the Users tree and from the role page's Actions (ZP-280, Roadmap D473;
/// Umbraco's user group entity actions include Delete). Not offered on the Admin role, which nobody deletes (D68), nor
/// on a role the signed-in user may not delete (ZA-1212: <see cref="IBackOfficeAccessService.CanGiveRole"/>);
/// asked first, naming it, after <see cref="IBackOfficeAccessService.CanDeleteRoleAsync"/> (someone who manages Users
/// deletes only a role they are in), asked again once the answer is yes (ZA-1210), and the service refuses a role
/// pages or media are restricted to. The role's open page leaves for the Users section (D223).
/// </summary>
public class DeleteRoleContextMenu(IMembershipService membershipService, IBackOfficeAccessService backOfficeAccess,
    AuthenticationStateProvider authenticationStateProvider, DialogService confirmService,
    NotificationService notificationService, AppState appState, IStringLocalizer<ZauberText> text) : ITreeContextMenu
{
    public List<string> Sections { get; } = [];
    public List<string> TreeAlias { get; } = [Constants.Sections.Trees.UsersTree];
    public string Text(TreeItemContextMenuEventArgs args) => text["general_delete"];
    public string Icon(TreeItemContextMenuEventArgs args) => "delete";
    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;

    // A role's node in the Users tree (UsersSectionTree.RoleNode, R2.14), its users list's and its page's Actions; never
    // the Admin role, and only a role the signed-in user may delete, so the refusal comes before the item (RV-350,
    // ZA-1212): an administrator any, anyone else a role they are in. That is the access service's rule from the
    // sign-in for what is shown (CanGiveRole: the roles a user may tick are the ones they may change), and the action
    // asks CanDeleteRoleAsync from the roles stored. A circuit's authentication state is there at once; one still
    // coming offers the item, and the action refuses it as before
    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args) =>
        args.Value is TreeBranch { BranchType: var type, Name: var name } && type == typeof(Role) &&
        !string.Equals(name, Constants.Roles.AdminRoleName, StringComparison.Ordinal) && MayShowFor(name);

    private bool MayShowFor(string? roleName)
    {
        var state = authenticationStateProvider.GetAuthenticationStateAsync();
        return !state.IsCompletedSuccessfully || backOfficeAccess.CanGiveRole(state.Result.User, roleName);
    }

    public async Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e,
        NavigationManager navigationManager, ContextMenuService contextMenuService, IModalService modalService)
    {
        contextMenuService.Close();
        if (args.Value is not TreeBranch branch)
        {
            return;
        }

        // The caller checks access, not the service (Roadmap D27, D68), as the role page did
        var user = (await authenticationStateProvider.GetAuthenticationStateAsync()).User;
        var name = branch.Name ?? string.Empty;
        if (!await MayDeleteAsync(user, branch.Id, name))
        {
            return;
        }

        // "Delete 'Editor'?", what its users lose, Cancel first and a red Delete (R3.9; p12-b)
        var confirmed = await confirmService.ConfirmAsync(new AdminConfirmOptions
        {
            Title = text["users_deleteRole", name],
            Text = text["users_deleteRoleConfirm"],
            ConfirmText = text["general_delete"],
            Danger = true,
            Icon = "delete_forever"
        });
        // Asked again once the answer is yes (ZA-1210): the editor may have left the role, or lost Users, while the
        // confirm was open
        if (!confirmed || !await MayDeleteAsync(user, branch.Id, name))
        {
            return;
        }

        var result = await membershipService.DeleteRoleAsync(new DeleteRoleParameters { Id = branch.Id });
        if (!result.Success)
        {
            notificationService.ToastMessages(result.Messages, text);
            return;
        }

        notificationService.ToastSuccess(text["contextMenus_itemDeleted", name]);
        // The Users tree reloads its roles and the role's open page leaves (RoleEditor): a role is the Users section's,
        // whose change event this is
        await appState.NotifyUserChanged(null, user.Identity?.Name ?? string.Empty);
    }

    // Whether the editor may delete the role, from the roles stored now; when not, what did not happen to what, the
    // reason as its text (UI guide §6.7, ZA-781)
    private async Task<bool> MayDeleteAsync(System.Security.Claims.ClaimsPrincipal user, Guid roleId, string name)
    {
        var mayDelete = await backOfficeAccess.CanDeleteRoleAsync(user, roleId);
        if (!mayDelete.Allowed)
        {
            notificationService.ToastError(text["contextMenus_itemNotDeleted", name], mayDelete.Reason ?? text["users_cannotDeleteRole"].Value);
        }

        return mayDelete.Allowed;
    }

    public int SortOrder => 150;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Destructive;
}
