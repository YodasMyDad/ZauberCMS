using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.ContextMenus.RecycleBinMenus;

public class RestoreContextMenu(IContentService contentService, IMembershipService membershipService, AppState appState,
    NotificationService notificationService, IStringLocalizer<ZauberText> text) : ITreeContextMenu
{
    public List<string> Sections { get; } = [];
    public List<string> TreeAlias { get; } = [Constants.Sections.Trees.RecycleBinTree];
    public string Text(TreeItemContextMenuEventArgs args) => text["general_restore"];

    public string Icon(TreeItemContextMenuEventArgs args) => "settings_backup_restore";

    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;

    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args)
    {
        return args.Value is TreeBranch;
    }

    public async Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e, NavigationManager navigationManager,
        ContextMenuService contextMenuService, IModalService modalService)
    {
        if (args.Value is not TreeBranch branch)
        {
            return;
        }

        contextMenuService.Close();
        // Also restores the items that went to the bin with this one, as the page's own Restore does (ZA-524)
        var saveResult = await ZauberCMS.Components.Admin.Shared.RecycleBinRestore.RestoreContentAsync(contentService,
            membershipService, appState, branch.Id);
        if (saveResult is null)
        {
            // Gone meanwhile (deleted for good, or the bin emptied): said, as the media bin's Restore says it
            notificationService.ShowErrorNotification(text["content_unableToLoadContent"]);
            return;
        }

        if (saveResult.Success)
        {
            notificationService.ShowSuccessNotification(text["contextMenus_itemRestored", branch.Name ?? string.Empty]);
        }

        if (!saveResult.Success || saveResult.Messages.Count != 0)
        {
            notificationService.ShowNotifications(saveResult.Messages, text);
        }
    }

    public int SortOrder => -100;
}