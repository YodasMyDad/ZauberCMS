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

namespace ZauberCMS.Components.ContextMenus.MediaRecycleBinMenus;

/// <summary>
/// Delete on a recycled media item: for good, with its file and anything that went to the bin inside it. Our confirm
/// (UI redesign R3.22; mock-up <c>admin/p08-e</c>): "Delete 'old-site-plan.pdf'?", which pages and members still use
/// it, Cancel and a red Delete, as the content bin's Delete (RV-28).
/// </summary>
public class DeleteMediaPermanentlyContextMenu(
    IMediaService mediaService,
    DialogService dialogService,
    NotificationService notificationService,
    IStringLocalizer<ZauberText> text) : ITreeContextMenu
{
    private const int MaxUsages = 50;

    public List<string> Sections { get; } = [];
    public List<string> TreeAlias { get; } = [Constants.Sections.Trees.MediaRecycleBinTree];
    public string Text(TreeItemContextMenuEventArgs args) => text["general_delete"];
    public string Icon(TreeItemContextMenuEventArgs args) => "dangerous";
    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;

    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args) => args.Value is Media;

    public async Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e, NavigationManager navigationManager,
        ContextMenuService contextMenuService, IModalService modalService)
    {
        contextMenuService.Close();
        if (args.Value is not Media media)
        {
            return;
        }

        var usages = await mediaService.GetMediaUsageAsync(new GetMediaUsageParameters
        {
            MediaIds = [media.Id],
            Max = MaxUsages
        });
        var usedBy = MediaUsageText.Describe(usages, MaxUsages, text);
        var message = media.MediaType == MediaType.Folder
            ? text["contextMenus_deleteFolderPermanentlyConfirm", usedBy].Value
            : text["contextMenus_deleteMediaPermanentlyConfirm", usedBy].Value;

        var confirmed = await dialogService.ConfirmAsync(new AdminConfirmOptions
        {
            Title = text["contextMenus_deletePermanentlyTitle", media.Name ?? string.Empty],
            // With no use to name the sentence starts with the usage's empty place
            Text = message.Trim(),
            ConfirmText = text["general_delete"],
            Danger = true,
            Icon = "delete_forever"
        });
        if (!confirmed)
        {
            return;
        }

        var result = await mediaService.DeleteMediaAsync(new DeleteMediaParameters
        {
            MediaId = media.Id,
            MoveToRecycleBin = false
        });
        if (result.Success)
        {
            notificationService.ToastSuccess(text["contextMenus_itemDeleted", media.Name ?? string.Empty]);
        }

        if (!result.Success || result.Messages.Count != 0)
        {
            notificationService.ToastMessages(result.Messages, text);
        }
    }

    public int SortOrder => -90;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Destructive;
}
