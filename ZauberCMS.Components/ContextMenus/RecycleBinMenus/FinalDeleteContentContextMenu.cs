using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.Shared;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.ContextMenus.RecycleBinMenus;

/// <summary>
/// Delete on a page in the content recycle bin: for good, with what is below it in the bin. Our confirm (UI redesign
/// R3.16's C15, R3.22; mock-ups <c>workspace/c15-a</c>, <c>admin/p08-o</c>): "Delete 'Materials'?", what goes (the
/// pages below it named when it has some), Cancel and a red Delete, as Umbraco's delete asks
/// (<c>core/entity-action/common/delete/</c>: <c>umbConfirmModal</c>, danger, "Delete"). A refusal (a live page still
/// below it, <c>content_deleteHasChildren</c>) is the error toast.
/// </summary>
public class FinalDeleteContentContextMenu(IContentService contentService, DialogService dialogService, NotificationService notificationService, IStringLocalizer<ZauberText> text) : ITreeContextMenu
{
    public List<string> Sections { get; } = [];
    public List<string> TreeAlias { get; } = [Constants.Sections.Trees.RecycleBinTree];
    public string Text(TreeItemContextMenuEventArgs args) => text["general_delete"];

    public string Icon(TreeItemContextMenuEventArgs args) => "dangerous";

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
        var dbContent = await contentService.GetContentAsync(new GetContentParameters { Id = branch.Id, IncludeUnpublished = true, IncludeDeleted = true });
        if (dbContent is null)
        {
            // Gone meanwhile (deleted for good, or the bin emptied): said, as Restore says it
            notificationService.ToastError(text["content_unableToLoadContent"]);
            return;
        }

        // The pages below it in the bin go with it: the text says so when there are some (c15-a)
        var below = await contentService.GetContentTreeLevelAsync(new ContentTreeLevelParameters
        {
            InRecycleBin = true,
            ParentId = dbContent.Id,
            Take = 1
        });
        var name = dbContent.Name ?? string.Empty;
        var delete = await dialogService.ConfirmAsync(new AdminConfirmOptions
        {
            Title = text["contextMenus_deletePermanentlyTitle", name],
            Text = below.TotalItems > 0
                ? text["contextMenus_deletePermanentlyConfirmWithChildren"]
                : text["contextMenus_deletePermanentlyConfirm"],
            ConfirmText = text["general_delete"],
            Danger = true,
            Icon = "delete_forever"
        });
        if (delete)
        {
            var result = await contentService.DeleteContentAsync(new DeleteContentParameters { ContentId = dbContent.Id });
            notificationService.ToastResult(result, text["contextMenus_itemDeleted", name], text);
            // No reload of the admin (it reloaded /admin, dropping the edits of whatever page was open, ZA-373): the
            // service's delete event refreshes the bin's page and its link, and the page that showed this item goes
            // to its parent (Roadmap D223)
        }
    }

    public int SortOrder => -90;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Destructive;
}
