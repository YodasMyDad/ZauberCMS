using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.Shared;
using ZauberCMS.Core;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Media.Parameters;

namespace ZauberCMS.Components.ContextMenus.MediaMenus;

/// <summary>Moves media (a folder with everything in it) to the media recycle bin.</summary>
public class DeleteMediaContextMenu(
    IMediaService mediaService,
    DialogService dialogService,
    NotificationService notificationService,
    IStringLocalizer<ZauberText> text) : ITreeContextMenu
{
    public List<string> Sections => [Constants.Sections.MediaSection];
    public List<string> TreeAlias { get; } = [];
    public string Text(TreeItemContextMenuEventArgs args) => text["contextMenus_moveToRecycleBin"];
    public string Icon(TreeItemContextMenuEventArgs args) => "delete";
    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;
    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args)
    {
        return args.Value is Media;
    }

    public async Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e, NavigationManager navigationManager,
        ContextMenuService contextMenuService, IModalService modalService)
    {
        var media = (Media)args.Value!;
        // Our confirm (R3.9, R6.4; s12-a): the question names what goes (ZA-319), a folder with everything in it; the
        // verb, not red, since the bin gives it back, as the content tree's and Umbraco's trash confirm
        var name = media.Name ?? string.Empty;
        var delete = await dialogService.ConfirmAsync(new AdminConfirmOptions
        {
            Title = media.MediaType == MediaType.Folder
                ? text["contextMenus_moveFolderToRecycleBinConfirm", name]
                : text["contextMenus_moveMediaToRecycleBinConfirm", name],
            Text = text["content_moveToRecycleBinDetail"],
            ConfirmText = text["contextMenus_moveToRecycleBin"],
            Icon = "delete"
        });

        if (delete)
        {
            // The service raises the media events (ZA-013: this menu raised them a second time)
            var deleteResult = await mediaService.DeleteMediaAsync(new DeleteMediaParameters { MediaId = media.Id });
            if (deleteResult.Success)
            {
                notificationService.ToastSuccess(text["contextMenus_mediaMovedToRecycleBin"]);
            }
            else
            {
                // What did not happen to what, the service's reasons one a line (UI guide §6.7, ZA-781)
                notificationService.ToastError(text["contextMenus_itemNotMovedToRecycleBin", name],
                    deleteResult.Messages.MessagesAsString());
            }
        }
    }

    public int SortOrder => 100;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Destructive;
}
