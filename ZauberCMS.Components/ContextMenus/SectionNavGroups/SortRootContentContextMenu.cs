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
using ZauberCMS.Core.Sections.Interfaces;
using ZauberCMS.Core.Shared;

namespace ZauberCMS.Components.ContextMenus.SectionNavGroups;

public class SortRootContentContextMenu(IContentService contentService, IMembershipService membershipService, NotificationService notificationService, AppState appState, IStringLocalizer<ZauberText> text) : ISectionNavGroupAction
{
    public string Text => text["contextMenus_sortContent"];
    public string Icon => "swap_vert";
    public string IconColor => string.Empty;
    public string SectionNavGroupAlias => Constants.Sections.SectionNavGroups.ContentNavGroup;
    public int SortOrder => -90;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Organise;

    public async Task ContextMenuAction(MenuItemEventArgs e, NavigationManager navigationManager, ContextMenuService contextMenuService,
        IModalService modalService)
    {
        contextMenuService.Close();

        // Every root page, the unpublished ones too, in sort order: it listed the 100 published ones updated last (ZA-594)
        var rootItems = await contentService.QueryContentAsync(new QueryContentParameters
        {
            RootContentOnly = true, IncludeUnpublished = true, OrderBy = GetContentsOrderBy.SortOrder,
            AmountPerPage = int.MaxValue
        });
        var currentUser = await membershipService.GetCurrentUser();
        var section = text["sections_content"].Value;

        // Opened with any number of root pages, as Umbraco's Sort children of the root is; with none it says "There are
        // no children" (R3.16, c10-g), where a toast said one root page could not be sorted. Titled as the action, the
        // section under it (c10-c)
        var dialog = modalService.OpenSidePanel<SortChilden<Content>>(text["contextMenus_sortChildren"], section,
            "swap_vert",
            new Dictionary<string, object>
            {
                { nameof(SortChilden<Content>.ParentName), section },
                { nameof(SortChilden<Content>.EmptyText), text["contextMenus_contentHasNoChildrenToSort", section].Value },
                // In the tree's order: a tie of sort orders by date created (D440)
                { nameof(SortChilden<Content>.Items), rootItems.Items.OrderBy(x => x.SortOrder).ThenBy(x => x.DateCreated).ThenBy(x => x.Id).ToList() }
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

            await appState.NotifyContentChanged(null, currentUser?.Name ?? "Unknown");
        }
    }
}