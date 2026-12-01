using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Shared.Services;

namespace ZauberCMS.Components.ContextMenus.ContentMenus;

public class RefreshContentContextMenu(
    IMembershipService membershipService,
    IContentService contentService,
    ICacheService cacheService,
    TreeState treeState,
    AppState appState,
    IStringLocalizer<ZauberText> text) : ITreeContextMenu
{
    public List<string> Sections => [Constants.Sections.ContentSection];
    public List<string> TreeAlias { get; } = [];

    // It reloads the tree's nodes, which a page does not show: not in the page's Actions menu (Roadmap D221)
    public bool ShowInActionsMenu => false;

    public string Text(TreeItemContextMenuEventArgs args) => text["general_refresh"];

    public string Icon(TreeItemContextMenuEventArgs args) => "refresh";

    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;

    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args)
    {
        if(args.Value is Content content)
        {
            return content.IsRootContent;
        }
        return false;
    }

    public async Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e,
        NavigationManager navigationManager,
        ContextMenuService contextMenuService, IModalService modalService)
    {
        var content = (Content)args.Value!;
        var dbContent = await contentService.GetContentAsync(new GetContentParameters { Id = content.Id, IncludeChildren = true });
        var currentUser = await membershipService.GetCurrentUser();
        contextMenuService.Close();
        cacheService.ClearCachedItemsWithPrefix(nameof(Core.Content));
        treeState.ClearChildCache(null);
        await appState.NotifyContentChanged(dbContent, currentUser?.Name ?? "Unknown");
    }

    public int SortOrder => 140;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.General;
}