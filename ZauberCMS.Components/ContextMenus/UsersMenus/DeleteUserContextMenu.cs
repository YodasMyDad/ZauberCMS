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

namespace ZauberCMS.Components.ContextMenus.UsersMenus;

/// <summary>
/// Deletes a user from the user page's Actions, and from a plugin's tree that gives the <see cref="User"/> to its
/// context menus (ZP-280, Roadmap D473; Umbraco's user entity actions include Delete). Asked first, naming them, after
/// <see cref="IBackOfficeAccessService.CanEditUserAsync"/> (someone who manages Users deletes no administrator nor a
/// user with a section they lack, D68), asked again once the answer is yes (ZA-1210); the service refuses your own
/// account and the last administrator. The user's open page leaves for the Users section (D223).
/// </summary>
public class DeleteUserContextMenu(IMembershipService membershipService, IBackOfficeAccessService backOfficeAccess,
    AuthenticationStateProvider authenticationStateProvider, DialogService confirmService,
    NotificationService notificationService, AppState appState, IStringLocalizer<ZauberText> text) : ITreeContextMenu
{
    public List<string> Sections { get; } = [];
    public List<string> TreeAlias { get; } = [Constants.Sections.Trees.UsersTree];
    public string Text(TreeItemContextMenuEventArgs args) => text["general_delete"];
    public string Icon(TreeItemContextMenuEventArgs args) => "delete";
    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;

    // Never on your own account (Umbraco's user-allow-delete condition, RV-42): the service refuses it, so the item would
    // be dead UI (R7.7). A circuit's authentication state is there at once; one still coming offers the item, and the
    // service refuses it as before
    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args) =>
        args.Value is User target && !IsSignedInUser(target);

    private bool IsSignedInUser(User target)
    {
        var state = authenticationStateProvider.GetAuthenticationStateAsync();
        return state.IsCompletedSuccessfully &&
               Admin.UsersSection.UserEditor.IsSignedInUser(state.Result.User, target.Id);
    }

    public async Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e,
        NavigationManager navigationManager, ContextMenuService contextMenuService, IModalService modalService)
    {
        contextMenuService.Close();
        if (args.Value is not User target)
        {
            return;
        }

        // The caller checks access, not the service (Roadmap D27, D68), as the user page did
        var user = (await authenticationStateProvider.GetAuthenticationStateAsync()).User;
        var name = target.UserName ?? string.Empty;
        if (!await MayDeleteAsync(user, target.Id, name))
        {
            return;
        }

        // "Delete 'Amara Okafor'?", what goes, Cancel first and a red Delete (R3.9; p04-e)
        var confirmed = await confirmService.ConfirmAsync(new AdminConfirmOptions
        {
            Title = text["users_deleteUser", name],
            Text = text["users_deleteUserConfirm"],
            ConfirmText = text["general_delete"],
            Danger = true,
            Icon = "delete_forever"
        });
        // Asked again once the answer is yes (ZA-1210): while the confirm was open the user may have been made an
        // administrator or given a section the editor lacks, or the editor may have lost Users
        if (!confirmed || !await MayDeleteAsync(user, target.Id, name))
        {
            return;
        }

        var result = await membershipService.DeleteUserAsync(new DeleteUserParameters { Id = target.Id });
        if (!result.Success)
        {
            notificationService.ToastMessages(result.Messages, text);
            return;
        }

        notificationService.ToastSuccess(text["contextMenus_itemDeleted", name]);
        // The Users lists and tree reload, and the user's open page leaves (UserEditor)
        await appState.NotifyUserDeleted(target, user.Identity?.Name ?? string.Empty);
    }

    // Whether the editor may delete the user, from the roles stored now; when not, what did not happen to what, the
    // reason as its text (UI guide §6.7, ZA-781)
    private async Task<bool> MayDeleteAsync(System.Security.Claims.ClaimsPrincipal user, Guid userId, string name)
    {
        var mayDelete = await backOfficeAccess.CanEditUserAsync(user, userId);
        if (!mayDelete.Allowed)
        {
            notificationService.ToastError(text["contextMenus_itemNotDeleted", name], mayDelete.Reason ?? text["users_cannotChangeUser"].Value);
        }

        return mayDelete.Allowed;
    }

    public int SortOrder => 150;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Destructive;
}
