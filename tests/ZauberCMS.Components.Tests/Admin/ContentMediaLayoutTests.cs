using Blazored.Modal;
using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Radzen;
using ZauberCMS.Components.Admin.ContentSection;
using ZauberCMS.Components.Admin.ContentSection.Dialogs;
using ZauberCMS.Components.Admin.MediaSection.Dialogs;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Media.Services;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Services;
using MediaItem = ZauberCMS.Core.Media.Models.Media;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// Roadmap D370–D372 (Phase 10ui-2a): the Content and Media screens are in the admin's one type scale and page layout
/// (Docs/AdminUI.md "Typography and page layout"): a page's header is its h1 with its actions, a side panel's parts are
/// group headings under the panel's h2, the classes they use exist and their colours are the theme's.
/// </summary>
public class ContentMediaLayoutTests
{
    private static ContentVersion Version(int number) =>
        new() { VersionNumber = number, Status = ContentVersionStatus.Published, Comments = "Saved" };

    private static ContentVersionComparison Comparison() => new()
    {
        Version1 = Version(1),
        Version2 = Version(2),
        Differences = [new ContentDifference { Field = "Name", OldValue = "Old name", NewValue = "New name" }],
        PropertyDifferences = [new PropertyDifference { Alias = "subHeading", OldValue = "Before", NewValue = "After" }],
        BlockListDifferences =
        [
            new BlockListDifference
            {
                PropertyAlias = "blocks", PropertyName = "Blocks",
                ContentChanges =
                [
                    new BlockListContentChange
                    {
                        ChangeType = BlockListContentChangeType.Modified, ContentName = "Hero", ContentTypeAlias = "hero",
                        PropertyChanges = [new PropertyDifference { Alias = "title", OldValue = "A", NewValue = "B" }]
                    }
                ]
            }
        ]
    };

    [Fact]
    public async Task C07_the_version_comparison_is_two_version_cards_then_the_change_cards_under_the_panel_s_title()
    {
        var html = await AdminRenderer.RenderAsync<VersionComparison>(services =>
        {
            services.AddRadzenComponents();
            services.AddSingleton(Fake<IContentVersioningService>.Create((method, _) =>
                throw new InvalidOperationException($"{method.Name} was not expected: the comparison is given")));
        }, new Dictionary<string, object?> { [nameof(VersionComparison.Comparison)] = Comparison() });

        // The panel's title is its h2 (D362, guide §6.14): the two versions' cards and the change cards are h3s in the
        // card head (c07-a), a changed field an h4 in the property label's role; no Radzen display style
        Assert.Matches("<h3 [^>]*class=\"zauber-box-title\"[^>]*>Version 1</h3>", html);
        Assert.Matches("<h3 [^>]*class=\"zauber-box-title\"[^>]*>Version 2<span[^>]*class=\"[^\"]*zauber-badge-neutral", html);
        Assert.Matches("<h3 [^>]*class=\"zauber-box-title\"[^>]*>Content field changes</h3>", html);
        Assert.Matches("<h3 [^>]*class=\"zauber-box-title\"[^>]*>Property changes</h3>", html);
        Assert.Contains("<h4 class=\"zauber-group-title zauber-cmp-field\">subHeading</h4>", html, StringComparison.Ordinal);
        Assert.Contains("<h4 class=\"zauber-group-title zauber-cmp-field\">Blocks</h4>", html, StringComparison.Ordinal);
        Assert.DoesNotContain("rz-text-subtitle", html, StringComparison.Ordinal);
        Assert.DoesNotMatch("<h[1256]", html);

        // The older value in the danger tint, the newer in the positive one; a block's change as its own item
        Assert.Contains("class=\"zauber-cmp-value\"", html, StringComparison.Ordinal);
        Assert.Contains("class=\"zauber-cmp-value is-new\"", html, StringComparison.Ordinal);
        Assert.Contains("class=\"zauber-cmp-change\"", html, StringComparison.Ordinal);
        Assert.Contains("Modified", html, StringComparison.Ordinal);

        // Close is in the footer, a secondary button (guide §6.1); without CanRestore there is no Restore
        Assert.Contains("zauber-footer-actions", html, StringComparison.Ordinal);
        Assert.Matches("rz-base[^\"]*rz-variant-outlined|rz-variant-outlined[^\"]*rz-base", html);
        Assert.DoesNotContain("data-zauber-restore", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task C07_restore_version_n_is_the_primary_button_and_nothing_differing_is_the_empty_state()
    {
        var same = new ContentVersionComparison
        {
            Version1 = Version(10), Version2 = Version(11), Differences = [], PropertyDifferences = [], BlockListDifferences = []
        };
        var html = await AdminRenderer.RenderAsync<VersionComparison>(services =>
        {
            services.AddRadzenComponents();
            services.AddSingleton(Fake<IContentVersioningService>.Create((method, _) =>
                throw new InvalidOperationException($"{method.Name} was not expected: the comparison is given")));
        }, new Dictionary<string, object?>
        {
            [nameof(VersionComparison.Comparison)] = same,
            [nameof(VersionComparison.CanRestore)] = true
        });

        // c07-d: the empty state in a card, Restore stays (as Umbraco's rollback keeps its button)
        Assert.Contains("No changes found between versions", html, StringComparison.Ordinal);
        Assert.Contains("The two versions have the same fields, properties and blocks.", html, StringComparison.Ordinal);
        Assert.Matches("<button[^>]*rz-primary[^>]*data-zauber-restore=\"\"[^>]*>|<button[^>]*data-zauber-restore=\"\"[^>]*rz-primary", html);
        Assert.Contains("Restore version 10", html, StringComparison.Ordinal);
    }

    [Fact]
    public void C07_a_block_list_s_raw_list_of_ids_is_not_a_property_row()
    {
        var block = Guid.NewGuid();
        var picked = Guid.NewGuid();
        var comparison = Comparison();
        comparison.Version2.BlockListSnapshots = [new BlockListContentSnapshot { ContentId = block }];
        comparison.PropertyDifferences =
        [
            new PropertyDifference { Alias = "blocks", OldValue = "[]", NewValue = $"[\"{block}\"]" },
            new PropertyDifference { Alias = "sections", OldValue = $"[\"{block}\"]", NewValue = "[]" },
            new PropertyDifference { Alias = "related", OldValue = "[]", NewValue = $"[\"{picked}\"]" },
            new PropertyDifference { Alias = "subHeading", OldValue = "Before", NewValue = "After" }
        ];

        // A block list (one with block changes, or one whose ids are the versions' blocks) is shown by its blocks; a
        // picker's ids and a text are rows
        Assert.Equal(["related", "subHeading"], VersionComparison.PropertyRows(comparison).Select(r => r.Alias));
    }

    [Fact]
    public async Task D370_the_list_view_s_header_is_the_page_s_h1_with_its_actions_and_its_list_is_on_the_canvas()
    {
        var html = await AdminRenderer.RenderAsync<ContentListView>(services =>
        {
            services.AddRadzenComponents();
            AdminRenderer.AddActionsMenuServices(services);
            services.AddSingleton(Fake<IModalService>.Create((method, _) =>
                throw new InvalidOperationException($"{method.Name} was not expected")));
            services.AddSingleton(Fake<IContentService>.Create((method, _) => method.Name switch
            {
                nameof(IContentService.GetDataGridContentAsync) =>
                    Task.FromResult(new DataGridResult<Content> { Items = [], Count = 0 }),
                nameof(IContentService.QueryContentTypesAsync) => Task.FromResult(new PaginatedList<ContentType>()),
                nameof(IContentService.GetContentAsync) => Task.FromResult<Content?>(null),
                _ => throw new InvalidOperationException($"{method.Name} was not expected")
            }));
        }, new Dictionary<string, object?>
        {
            [nameof(ContentListView.ContentId)] = Guid.NewGuid(),
            [nameof(ContentListView.Content)] = new Content { Name = "Products" }
        });

        // The workspace's header band (R3.16, s09-a): its name is the page's h1 in the page-title role, with no meta
        // line ("Last updated" went, s09-a), then Actions and Edit
        Assert.Contains("class=\"zauber-ws-head\"", html, StringComparison.Ordinal);
        Assert.Contains("<h1 class=\"zauber-page-title\">Products</h1>", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Last updated", html.Split("<table")[0], StringComparison.Ordinal);
        Assert.DoesNotContain("text-gray", html, StringComparison.Ordinal);
        // Edit in the Actions button's look and wording, as the media folder's
        Assert.Matches(@"rz-variant-outlined[^""]*rz-base[^>]*>.*?Edit</span>", html);
        // The list on the canvas: the toolbar filter over it (RV-46)
        Assert.Contains("placeholder=\"Filter by name\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ZA520_the_unpublished_pages_are_links_in_the_theme_s_colour()
    {
        var page = new Content { Name = "Draft page" };
        var html = await AdminRenderer.RenderAsync<UnpublishedContentList>(services =>
        {
            services.AddRadzenComponents();
            services.AddSingleton(Fake<IContentService>.Create((method, _) => method.Name switch
            {
                nameof(IContentService.GetDataGridContentAsync) =>
                    Task.FromResult(new DataGridResult<Content> { Items = [page], Count = 1 }),
                _ => throw new InvalidOperationException($"{method.Name} was not expected")
            }));
        });

        // Styled with --zauber-color-accent-text (.zauber-unpub-link), never the browser's default blue
        Assert.Contains($"<a class=\"zauber-unpub-link\" href=\"/admin/content/updatecontent/{page.Id}\"", html,
            StringComparison.Ordinal);
        Assert.Contains(">Draft page</a>", html, StringComparison.Ordinal);
    }

    // The media item's page (UpdateMediaForm) is the workspace since R6.3: MediaItemWorkspaceTests. Its create form
    // (Create folder's page, ZA-522, ZA-523, D370) went with R6.4: Create folder is a side panel
}
