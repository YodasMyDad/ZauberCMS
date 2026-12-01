using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.ContextMenus.RecycleBinMenus;

public class DeleteAllContentContextMenu(
    IContentService contentService, 
    IMembershipService membershipService,
    DialogService dialogService, 
    NotificationService notificationService,
    AppState appState,
    IStringLocalizer<ZauberText> text) : ITreeContextMenu
{
    public List<string> Sections { get; } = [];
    public List<string> TreeAlias { get; } = [Constants.Sections.Trees.RecycleBinTree];
    public string Text(TreeItemContextMenuEventArgs args) => text["contextMenus_deleteAll"];

    public string Icon(TreeItemContextMenuEventArgs args) => "delete_forever";

    public string IconColor(TreeItemContextMenuEventArgs args) => "var(--rz-danger)";

    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args)
    {
        // Only show on the root recycle bin node
        return args.Value is TreeStub stub && stub.Id == Constants.Guids.RecycleBinRootId;
    }

    public async Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e, 
        NavigationManager navigationManager, ContextMenuService contextMenuService, IModalService modalService)
    {
        contextMenuService.Close();
        
        // Every item at the top of the bin, collected before deleting anything (it stopped at 1000 rows before).
        // Deleting an item also deletes the recycled items and blocks below it, so only these are deleted here.
        var topLevelItems = new List<Guid>();
        TreeLevel<Core.Content.Models.Content> level;
        do
        {
            level = await contentService.GetContentTreeLevelAsync(new ContentTreeLevelParameters
            {
                InRecycleBin = true,
                Skip = topLevelItems.Count,
                Take = 500
            });
            topLevelItems.AddRange(level.Items.Select(x => x.Id));
        } while (level.HasMore && level.Items.Count > 0);

        if (topLevelItems.Count == 0)
        {
            // Nothing was deleted: it says the bin is empty, as the media bin's does (ZA-780: "Recycle bin emptied")
            notificationService.ToastInfo(text["contextMenus_recycleBinIsEmpty"]);
            return;
        }

        // Confirm deletion
        // The count chooses the sentence's form: "the 1 items" read wrong (ZA-305, D170)
        var confirmMessage = text.Plural("contextMenus_deleteAllContentConfirm", topLevelItems.Count).Value;
        var confirmed = await dialogService.Confirm(confirmMessage, text["contextMenus_deleteAll"], 
            new ConfirmOptions { OkButtonText = text["contextMenus_deleteAll"], CancelButtonText = text["general_cancel"] });
        
        if (confirmed != true)
            return;

        var currentUser = await membershipService.GetCurrentUser();
        var successCount = 0;
        var errorCount = 0;

        // Delete all items
        foreach (var contentId in topLevelItems)
        {
            var result = await contentService.DeleteContentAsync(new DeleteContentParameters
            {
                ContentId = contentId
            });
            
            if (result.Success)
            {
                successCount++;
            }
            else
            {
                errorCount++;
            }
        }

        // Notify state change once after all deletions
        await appState.NotifyContentChanged(null, currentUser?.Name ?? "Unknown");

        // Show result notification
        if (errorCount == 0)
        {
            notificationService.ToastSuccess(text["general_success"],
                text.Plural("contextMenus_recycleBinItemsDeleted", successCount));
        }
        else
        {
            // Nothing deleted is an error, not "Partially completed" (ZA-328)
            notificationService.Toast(successCount == 0 ? NotificationSeverity.Error : NotificationSeverity.Warning,
                successCount == 0 ? text["general_error"] : text["contextMenus_partiallyCompleted"],
                text.Plural("contextMenus_recycleBinItemsPartlyDeleted", successCount,
                    text.Plural("contextMenus_recycleBinItemsFailed", errorCount).Value));
        }
    }

    public int SortOrder => -80;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Destructive; // Show after restore but before individual delete
}

