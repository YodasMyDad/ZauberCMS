using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.Admin.Shared;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Shared;

namespace ZauberCMS.Components.ContextMenus.ContentMenus;

public class SortContentContextMenu(IContentService contentService, IMembershipService membershipService, NotificationService notificationService, AppState appState, IStringLocalizer<ZauberText> text)
    : ITreeContextMenu
{
    public List<string> Sections => [Constants.Sections.ContentSection];
    public List<string> TreeAlias { get; } = [];
    public string Text(TreeItemContextMenuEventArgs args) => text["contextMenus_sortChildrenMenu"];
    public string Icon(TreeItemContextMenuEventArgs args) => "swap_vert";
    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;

    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args)
    {
        // An unpublished page's children are sorted too, as Umbraco sorts any node's (ZA-594)
        return args.Value is Content;
    }

    public async Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e,
        NavigationManager navigationManager,
        ContextMenuService contextMenuService, IModalService modalService)
    {
        var content = (Content)args.Value!;
        // Every child, the unpublished ones too, as the tree shows them: a draft was left out and kept its number, so it
        // landed anywhere among those sorted (ZA-594)
        var dbContent = await contentService.GetContentAsync(new GetContentParameters
            { Id = content.Id, IncludeChildren = true, IncludeUnpublished = true });
        var currentUser = await membershipService.GetCurrentUser();
        contextMenuService.Close();
        if (dbContent == null)
        {
            notificationService.ToastError(text["general_actionFailed"], text["contextMenus_unableToLoadContent"]);
            return;
        }

        // With no children the panel says so, "There are no children", where a toast said "Hmmmm" (R3.16, c10-g;
        // Umbraco's sort-children-of modal). Titled as the action, the page under it (c10-c)
        var dialog = modalService.OpenSidePanel<SortChilden<Content>>(text["contextMenus_sortChildren"], dbContent.Name,
            "swap_vert",
            new Dictionary<string, object>
            {
                { nameof(SortChilden<Content>.ItemId), dbContent.Id },
                { nameof(SortChilden<Content>.ParentName), dbContent.Name ?? string.Empty },
                { nameof(SortChilden<Content>.EmptyText), text["contextMenus_contentHasNoChildrenToSort", dbContent.Name ?? string.Empty].Value },
                // In the tree's order: a tie of sort orders by date created (D440)
                { nameof(SortChilden<Content>.Items), dbContent.Children.OrderBy(x => x.SortOrder).ThenBy(x => x.DateCreated).ThenBy(x => x.Id).ToList() }
            });
        var result = await dialog.Result;
        if (result is { Confirmed: true, Data: List<Content> sortedContent })
        {
            foreach (var c in sortedContent)
            {
                var saveResult = await contentService.SaveContentAsync(new SaveContentParameters
                    { Content = c, ExcludePropertyData = true });
                if (!saveResult.Success)
                {
                    // The page it could not sort, its reasons one a line (UI guide §6.7, ZA-781)
                    notificationService.ToastError(text["contextMenus_itemNotSorted", c.Name ?? string.Empty],
                        saveResult.Messages.MessagesAsString());
                }
            }

            await appState.NotifyContentChanged(dbContent, currentUser?.Name ?? "Unknown");
        }
    }

    public int SortOrder => -80;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Organise;
}