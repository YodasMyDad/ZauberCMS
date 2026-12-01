using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.ContextMenus.RecycleBinMenus;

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

        var dbContent = await contentService.GetContentAsync(new GetContentParameters { Id = branch.Id, IncludeChildren = true, IncludeUnpublished = true, IncludeDeleted = true });
        if (dbContent is null)
        {
            return;
        }

        contextMenuService.Close();
        var delete = await dialogService.Confirm(text["contextMenus_deletePermanentlyConfirm"], text["general_delete"], new ConfirmOptions { OkButtonText = text["general_yes"], CancelButtonText = text["general_no"] });
        if (delete == true)
        {
            var result = await contentService.DeleteContentAsync(new DeleteContentParameters { ContentId = dbContent.Id });
            notificationService.ToastResult(result, text["contextMenus_itemDeleted", dbContent.Name ?? string.Empty], text);
            // No reload of the admin (it reloaded /admin, dropping the edits of whatever page was open, ZA-373): the
            // service's delete event refreshes the trees, and the page that showed this item goes to its parent
            // (Roadmap D223)
        }
    }

    public int SortOrder => -90;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Destructive;
}