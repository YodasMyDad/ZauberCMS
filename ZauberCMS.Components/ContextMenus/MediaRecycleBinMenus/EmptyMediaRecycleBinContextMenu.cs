using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.Admin.Shared;
using ZauberCMS.Core;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.ContextMenus.MediaRecycleBinMenus;

/// <summary>
/// Permanently deletes everything in the media recycle bin, with the files, on the bin's top-level node: what the bin
/// page's header button does (UI redesign R3.22, RV-28), so it is not in the page's Actions menu as well
/// (<see cref="ShowInActionsMenu"/>).
/// </summary>
public class EmptyMediaRecycleBinContextMenu(
    IMediaService mediaService,
    DialogService dialogService,
    NotificationService notificationService,
    IStringLocalizer<ZauberText> text) : ITreeContextMenu
{
    public List<string> Sections { get; } = [];
    public List<string> TreeAlias { get; } = [Constants.Sections.Trees.MediaRecycleBinTree];
    public string Text(TreeItemContextMenuEventArgs args) => text["contextMenus_emptyRecycleBin"];
    public string Icon(TreeItemContextMenuEventArgs args) => "delete_forever";
    public string IconColor(TreeItemContextMenuEventArgs args) => "var(--rz-danger)";

    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args) =>
        args.Value is TreeStub stub && stub.Id == Constants.Guids.MediaRecycleBinRootId;

    public async Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e, NavigationManager navigationManager,
        ContextMenuService contextMenuService, IModalService modalService)
    {
        contextMenuService.Close();
        await RecycleBinEmpty.EmptyMediaAsync(mediaService, dialogService, notificationService, text);
    }

    public int SortOrder => -80;

    /// <summary>The bin page has it as a button in its header, not in its Actions menu (RV-28).</summary>
    public bool ShowInActionsMenu => false;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Destructive;
}
