using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.Admin.Shared;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.ContextMenus.RecycleBinMenus;

/// <summary>
/// Empty recycle bin on the content bin's top-level node (<see cref="Constants.Guids.RecycleBinRootId"/>): what the
/// bin page's header button does (UI redesign R3.22, RV-28), so it is not in the page's Actions menu as well
/// (<see cref="ShowInActionsMenu"/>), where a plugin's items for the bin's top level show.
/// </summary>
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
    public string Text(TreeItemContextMenuEventArgs args) => text["contextMenus_emptyRecycleBin"];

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
        await RecycleBinEmpty.EmptyContentAsync(contentService, membershipService, dialogService, notificationService,
            appState, text);
    }

    public int SortOrder => -80;

    /// <summary>The bin page has it as a button in its header, not in its Actions menu (RV-28).</summary>
    public bool ShowInActionsMenu => false;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Destructive;
}
