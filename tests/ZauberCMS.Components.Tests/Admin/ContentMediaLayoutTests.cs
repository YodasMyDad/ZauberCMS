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
            services.AddSingleton(Fake<IContentService>.Create((method, _) => method.Name switch
            {
                nameof(IContentService.QueryContentAsync) =>
                    Task.FromResult(new PaginatedList<Content> { Items = [page], TotalItems = 1, TotalPages = 1 }),
                _ => throw new InvalidOperationException($"{method.Name} was not expected")
            })));

        // A plain link took the browser's blue (#0000ee), 1.8:1 on the dark theme's panel
        Assert.Contains($"<a class=\"rz-link\" href=\"/admin/content/updatecontent/{page.Id}\">Draft page</a>", html,
            StringComparison.Ordinal);
    }

    // What the media form (UpdateMediaForm) is given besides: its header's Actions (discovery, the admin state, a
    // signed-in administrator), its validators, the image addresses and their options; a test's media service
    private static void AddMediaFormServices(IServiceCollection services, IMediaService? media = null)
    {
        AdminRenderer.AddActionsMenuServices(services);
        services.AddSingleton<ValidateService<MediaItem>>();
        services.AddSingleton<IImageUrlGenerator, ImageResizeUrlGenerator>();
        services.AddOptions();
        // Who may restore a binned item (ZA-524): asked only for one
        services.AddSingleton(Fake<ZauberCMS.Core.Sections.Interfaces.IBackOfficeAccessService>.Create((method, _) =>
            throw new InvalidOperationException($"{method.Name} was not expected")));
        if (media != null)
        {
            // After the imported one, which throws if called: the last registration is the one given
            services.AddSingleton(media);
        }
    }

    [Fact]
    public async Task D370_the_media_form_draws_the_page_s_header_and_box_on_its_page_and_neither_in_a_side_panel()
    {
        // Create Folder's page: its title is the page's h1, the form its box
        var page = await AdminRenderer.RenderAsync<UpdateMediaForm>(services => AddMediaFormServices(services));
        Assert.Contains("<div class=\"zauber-page-header\">", page, StringComparison.Ordinal);
        Assert.Contains("<h1 class=\"zauber-page-title\">Create folder</h1>", page, StringComparison.Ordinal);
        Assert.Contains("zauber-box", page, StringComparison.Ordinal);
        Assert.Contains("zauber-footer-actions", page, StringComparison.Ordinal);

        // The same form in a side panel (Create Folder from the tree): the panel's title is its heading (D362)
        var panel = await AdminRenderer.RenderAsync<CascadingValue<BlazoredModalInstance>>(services => AddMediaFormServices(services),
            new Dictionary<string, object?>
            {
                [nameof(CascadingValue<BlazoredModalInstance>.Value)] = new BlazoredModalInstance(),
                [nameof(CascadingValue<BlazoredModalInstance>.ChildContent)] = (RenderFragment)(builder =>
                {
                    builder.OpenComponent<UpdateMediaForm>(0);
                    builder.CloseComponent();
                })
            });
        Assert.DoesNotContain("<h1", panel, StringComparison.Ordinal);
        Assert.DoesNotContain("zauber-page-header", panel, StringComparison.Ordinal);
        Assert.DoesNotContain("zauber-box", panel, StringComparison.Ordinal);
        Assert.Contains("zauber-footer-actions", panel, StringComparison.Ordinal);
    }

    [Fact]
    public void ZA523_the_header_s_create_makes_the_item_in_the_folder_the_page_shows()
    {
        var folder = new MediaItem { MediaType = MediaType.Folder, ParentId = Guid.NewGuid() };
        var image = new MediaItem { MediaType = MediaType.Image, ParentId = Guid.NewGuid() };
        var openedFor = Guid.NewGuid();

        // In the folder the page shows, beside the file it shows; it was always the root on an item's page
        Assert.Equal(folder.Id, UpdateMediaForm.CreateParentId(folder, null));
        Assert.Equal(image.ParentId, UpdateMediaForm.CreateParentId(image, null));
        Assert.Null(UpdateMediaForm.CreateParentId(new MediaItem { MediaType = MediaType.Image }, null));
        // The create form (or a page still loading its item): where it was opened for
        Assert.Equal(openedFor, UpdateMediaForm.CreateParentId(null, openedFor));
    }

    [Fact]
    public void ZA522_a_folder_made_on_its_page_goes_to_its_own_page()
    {
        var saved = new MediaItem { Name = "Photos" };

        // The create form stayed, and saving it again inserted the same folder a second time
        Assert.Equal($"/admin/media/updatemedia/{saved.Id}", UpdateMediaForm.AddressAfterCreate(false, false, saved));
        // A side panel closes instead; a saved item's page stays
        Assert.Null(UpdateMediaForm.AddressAfterCreate(true, false, saved));
        Assert.Null(UpdateMediaForm.AddressAfterCreate(false, true, saved));
        Assert.Null(UpdateMediaForm.AddressAfterCreate(false, false, null));
    }

    [Fact]
    public async Task ZA522_the_create_form_saved_again_updates_the_folder_it_made_and_goes_to_its_page()
    {
        var saves = new List<bool>();
        MediaItem? stored = null;
        var media = Fake<IMediaService>.Create((method, args) => method.Name switch
        {
            nameof(IMediaService.SaveMediaAsync) => Save((SaveMediaParameters)args![0]!),
            // An update keeps the stored folder and sort order (ZA-370)
            nameof(IMediaService.GetMediaAsync) => Task.FromResult(stored),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        });

        Task<HandlerResult<MediaItem>> Save(SaveMediaParameters parameters)
        {
            saves.Add(parameters.IsUpdate);
            stored = parameters.MediaToSave;
            return Task.FromResult(new HandlerResult<MediaItem> { Success = true, Entity = parameters.MediaToSave });
        }

        await using var provider = AdminRenderer.CreateServices(services =>
        {
            AddMediaFormServices(services, media);
            // The form's unsaved-changes guard locks navigation, as a circuit's navigation manager allows
            services.AddSingleton<NavigationManager, LockableNavigationManager>();
        });
        var navigation = (LockableNavigationManager)provider.GetRequiredService<NavigationManager>();
        var renderer = new InteractiveRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        await using var _ = renderer;
        await renderer.RenderAsync<UpdateMediaForm>();

        var name = renderer.Elements().Single(e => e.Name == "input" && e["name"]?.EndsWith("Name", StringComparison.Ordinal) == true);
        await renderer.RaiseAsync(name, "onchange", new ChangeEventArgs { Value = "Photos" });
        // The footer's Save, as it is drawn now: the primary button that shows its own work (guide §6.1, R1.4; R3.3)
        RenderedElement SaveButton() => renderer.Elements().Single(e => e.Name == "button" && e["class"]?.Contains("rz-primary", StringComparison.Ordinal) == true &&
                                                                         e["class"]?.Contains("zauber-btn-state", StringComparison.Ordinal) == true);

        // Saved twice (a rename, a double click): the second is an update of the same folder, not a second insert.
        // The Save is the form's submit (ZP-231, Roadmap D465)
        Assert.Equal("submit", SaveButton()["type"]);
        RenderedElement Form() => renderer.Elements().Single(e => e.Name == "form");
        await renderer.RaiseAsync(Form(), "onsubmit", EventArgs.Empty);
        await renderer.RaiseAsync(Form(), "onsubmit", EventArgs.Empty);
        Assert.Equal([false, true], saves);

        // And the page went to the folder's own page, in place of the create form's
        var until = DateTime.UtcNow.AddSeconds(10);
        while (!navigation.Uri.EndsWith($"/admin/media/updatemedia/{stored!.Id}", StringComparison.Ordinal) && DateTime.UtcNow < until)
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }

        Assert.EndsWith($"/admin/media/updatemedia/{stored.Id}", navigation.Uri, StringComparison.Ordinal);
        Assert.Empty(renderer.Errors);
    }
}
