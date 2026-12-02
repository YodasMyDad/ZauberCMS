using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.Admin.Layout;
using ZauberCMS.Components.Admin.UsersSection;
using ZauberCMS.Components.Admin.UsersSection.Dialogs;
using ZauberCMS.Core;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Sections.Interfaces;
using ZauberCMS.Core.Shared;

namespace ZauberCMS.Components.ContextMenus.UsersMenus;

/// <summary>
/// "Change password…" in a user's Actions (UI redesign R7.7, mock-up <c>admin/p11-h</c>; Umbraco's user entity actions
/// include Change password, <c>user/change-password/entity-action/manifests.ts</c>), before Delete, and in a plugin's
/// tree that gives the <see cref="User"/> to its context menus. For the signed-in user it opens "Your account", where
/// your current password is asked first (Roadmap D72, as Umbraco does for yourself); for anyone else, after
/// <see cref="IBackOfficeAccessService.CanEditUserAsync"/> (D68: nobody who is not an administrator sets an
/// administrator's password, nor that of a user who opens a section they can't), the Change password panel, which asks
/// again before it sets the password (ZA-1210). A site replaces it as any context menu: its own <c>ITreeContextMenu</c>,
/// this one's text and place.
/// </summary>
public class ChangePasswordContextMenu(IBackOfficeAccessService backOfficeAccess,
    AuthenticationStateProvider authenticationStateProvider, NotificationService notificationService,
    IServiceScopeFactory scopeFactory, AppState appState, IStringLocalizer<ZauberText> text) : ITreeContextMenu
{
    public List<string> Sections { get; } = [];
    public List<string> TreeAlias { get; } = [Constants.Sections.Trees.UsersTree];
    public string Text(TreeItemContextMenuEventArgs args) => text["users_changePasswordAction"];
    public string Icon(TreeItemContextMenuEventArgs args) => "password";
    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;

    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args) => args.Value is User;

    public async Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e,
        NavigationManager navigationManager, ContextMenuService contextMenuService, IModalService modalService)
    {
        contextMenuService.Close();
        if (args.Value is not User target)
        {
            return;
        }

        var editor = (await authenticationStateProvider.GetAuthenticationStateAsync()).User;
        if (UserEditor.IsSignedInUser(editor, target.Id))
        {
            // Your own password needs your current one (D72): Your account asks for it. Its sub line is the name saved,
            // which the panel reads itself (ZA-736)
            modalService.OpenSidePanel<CurrentUserPanel>(text["users_yourAccount"], subtitle: null, icon: "person");
            return;
        }

        // The caller checks access, not the service (Roadmap D27, D68), as the user page did
        var mayChange = await backOfficeAccess.CanEditUserAsync(editor, target.Id);
        if (!mayChange.Allowed)
        {
            notificationService.ToastError(text["users_passwordNotUpdated"], mayChange.Reason ?? text["users_cannotChangeUser"].Value);
            return;
        }

        // Titled so, with the user's name as its sub line (p04-d)
        var panel = modalService.OpenSidePanel<ChangePassword>(text["users_changePassword"], target.UserName, "password",
            new Dictionary<string, object> { { nameof(ChangePassword.UserId), target.Id } });
        var result = await panel.Result;
        if (result is not { Confirmed: true, Data: IdentityResult identityResult })
        {
            return;
        }

        if (identityResult.Succeeded)
        {
            // Their other sessions end: a new security stamp, from a UserManager for this change, not one that lives
            // as long as the circuit and returns the user as it was first loaded (ZA-086)
            await using (var scope = scopeFactory.CreateAsyncScope())
            {
                var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
                if (await userManager.FindByIdAsync(target.Id.ToString()) is { } stored)
                {
                    await userManager.UpdateSecurityStampAsync(stored);
                }
            }

            notificationService.ToastSuccess(text["users_passwordUpdated"]);
        }
        else
        {
            // One toast, Identity's reasons one a line, as "Not saved" lists them (UI guide §6.7, ZA-781)
            notificationService.ToastError(text["users_passwordNotUpdated"],
                string.Join(Environment.NewLine, identityResult.Errors.Select(error => error.Description)));
        }

        await appState.NotifyUserChanged(target, editor.Identity?.Name ?? string.Empty);
    }

    /// <summary>Before Delete (150), which is last (RV-23).</summary>
    public int SortOrder => 100;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.General;
}
