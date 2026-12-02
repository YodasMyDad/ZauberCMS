using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.Seo;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;

namespace ZauberCMS.Components.ContextMenus.ContentMenus;

/// <summary>
/// A published page's "SEO checker" (UI redesign R7.5, C16; mock-up <c>admin/p26-a</c>): the checker in a side panel
/// over the page, titled "SEO checker" with the page's name under it, its address filled in, running as it opens; the
/// checks are given the page (its stored, published version), Close in the footer.
/// </summary>
public class SeoCheckerContextMenu(IStringLocalizer<ZauberText> text, IContentService contentService) : ITreeContextMenu
{
    public List<string> Sections => [Constants.Sections.ContentSection];
    public List<string> TreeAlias => [];
    public string Text(TreeItemContextMenuEventArgs args) => text["contextMenus_seoChecker"];

    public string Icon(TreeItemContextMenuEventArgs args) => "query_stats";

    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;

    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args)
    {
        if(args.Value is Content content)
        {
            return content.Published && !content.ViewComponent.IsNullOrWhiteSpace();
        }
        return false;
    }

    public async Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e, NavigationManager navigationManager,
        ContextMenuService contextMenuService, IModalService modalService)
    {
        contextMenuService.Close();
        var content = (Content)args.Value!;

        // The page as the checks read it: the tree's item has none of its values. The tree's own when it is gone
        // meanwhile (the checks then say what the address gives)
        var page = await contentService.GetContentAsync(new GetContentParameters { Id = content.Id }) ?? content;

        var currentUri = new Uri(navigationManager.BaseUri);
        var parameters = new Dictionary<string, object>
        {
            { nameof(SeoChecker.Content), page },
            { nameof(SeoChecker.FullUrl), $"{currentUri}{page.Url}" },
            { nameof(SeoChecker.RunNow), true },
            { nameof(SeoChecker.Layout), SeoCheckerLayout.Panel }
        };

        modalService.OpenSidePanel<SeoChecker>(text["contextMenus_seoChecker"], page.Name, "query_stats", parameters);
    }

    public int SortOrder => 100;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.General;
}
