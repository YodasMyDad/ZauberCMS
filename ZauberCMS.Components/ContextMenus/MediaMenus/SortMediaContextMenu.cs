using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.Admin.Shared;
using ZauberCMS.Core;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Shared;

namespace ZauberCMS.Components.ContextMenus.MediaMenus;

public class SortMediaContextMenu(IMembershipService membershipService, IMediaService mediaService, NotificationService notificationService, AppState appState, IStringLocalizer<ZauberText> text)
    : ITreeContextMenu
{
    public List<string> Sections => [Constants.Sections.MediaSection];
    public List<string> TreeAlias { get; } = [];
    public string Text(TreeItemContextMenuEventArgs args) => text["contextMenus_sortChildrenMenu"];
    public string Icon(TreeItemContextMenuEventArgs args) => "swap_vert";
    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;

    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args)
    {
        if (args.Value is Media media)
        {
            return media.MediaType == MediaType.Folder;
        }

        return false;
    }

    public async Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e,
        NavigationManager navigationManager,
        ContextMenuService contextMenuService, IModalService modalService)
    {
        var content = (Media)args.Value!;
        var dbContent = await mediaService.GetMediaAsync(new GetMediaParameters { Id = content.Id, IncludeChildren = true });
        var currentUser = await membershipService.GetCurrentUser();
        if (dbContent!.Children.Count == 0)
        {
            // Show message if no children
            notificationService.ToastWarning(text["contextMenus_nothingToSort"], text["contextMenus_folderHasNoChildrenToSort"]);
        }
        else
        {
            contextMenuService.Close();
            // In the tree's order, as the database sorts the names (sort order, then name: ZA-597, Roadmap D471), so the
            // rows that tie are shown, and numbered on Save, as the tree shows them (D440)
            var level = await mediaService.GetMediaTreeLevelAsync(new MediaTreeLevelParameters
                { ParentId = dbContent.Id, Take = int.MaxValue });
            var dialog = modalService.OpenSidePanel<SortChilden<Media>>(text["contextMenus_sortChildren"],
                new Dictionary<string, object>
                {
                    { nameof(SortChilden<Media>.ItemId), dbContent.Id },
                    // The card's name, "Children of Photos" (R3.16)
                    { nameof(SortChilden<Media>.ParentName), dbContent.Name ?? string.Empty },
                    { nameof(SortChilden<Media>.Items), level.Items }
                });
            var result = await dialog.Result;
            if (result is { Confirmed: true, Data: List<Media> sortedMedia })
            {
                foreach (var c in sortedMedia)
                {
                    var saveResult = await mediaService.SaveMediaAsync(new SaveMediaParameters { MediaToSave = c, IsUpdate = true });
                    if (!saveResult.Success)
                    {
                        notificationService.ToastMessages(saveResult.Messages, text);
                    }
                }

                await appState.NotifyMediaChanged(dbContent, currentUser?.Name ?? "Unknown");
            }
        }
    }

    public int SortOrder => -80;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Organise;
}