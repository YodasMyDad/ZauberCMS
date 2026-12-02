using Blazored.Modal;
using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Radzen;
using Radzen.Blazor;
using ZauberCMS.Components.Admin.MediaSection;
using ZauberCMS.Components.Admin.MediaSection.Dialogs;
using ZauberCMS.Components.Admin.Shared;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Dialogs;
using ZauberCMS.Components.Editors.Dialogs.Models;
using ZauberCMS.Components.Editors.Dialogs.RichTextEditor;
using ZauberCMS.Components.Shared;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Media.Services;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Providers;
using ZauberCMS.Core.Sections.Interfaces;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Services;
using ZauberCMS.RTE.Models;
using MediaItem = ZauberCMS.Core.Media.Models.Media;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// Phase 10ui-2d: the editor and media items Phases 10ui-2a and 10ui-2b recorded (ZA-524, ZA-531, ZA-537…ZA-539,
/// ZP-211) and what its audit found (ZA-570, ZA-572), each decided Umbraco's way (Roadmap D420–D426).
/// </summary>
public class EditorAndMediaFixesTests
{
    // ZA-531 -----------------------------------------------------------------------------------------------------

    [Fact]
    public async Task ZA531_the_radzen_rich_text_editor_s_link_tool_is_ZauberCMS_s_link_panel_not_Radzen_s_dialog()
    {
        await using var site = await PanelSite.CreateAsync(answer: false);
        await site.Renderer.RenderAsync<RichTextEditorProperty>(new Dictionary<string, object?>
        {
            [nameof(RichTextEditorProperty.Settings)] = "{}"
        });

        // Radzen's own link tool opened a dialog whose boxes had no labels; ZauberCMS's opens ContentLinkDialog
        Assert.Single(site.Renderer.Components<InsertLink>());
        Assert.Empty(site.Renderer.Components<RadzenHtmlEditorLink>());
        // The rest of the media group is still there
        Assert.Single(site.Renderer.Components<RadzenHtmlEditorUnlink>());
        Assert.Single(site.Renderer.Components<InsertMedia>());
    }

    [Fact]
    public async Task ZA531_link_turned_off_leaves_the_tool_out_and_insert_image_alone_still_shows()
    {
        await using var site = await PanelSite.CreateAsync(answer: false);
        await site.Renderer.RenderAsync<RichTextEditorProperty>(new Dictionary<string, object?>
        {
            [nameof(RichTextEditorProperty.Settings)] = "{\"AllowLink\":false,\"AllowUnlink\":false,\"AllowImages\":true}"
        });

        Assert.Empty(site.Renderer.Components<InsertLink>());
        // Insert image on its own was in a group shown only with a link tool
        Assert.Single(site.Renderer.Components<InsertMedia>());
    }

    [Fact]
    public void ZA531_the_tool_writes_the_link_as_the_Zauber_editor_s_link_tool_does()
    {
        var page = new Content { Name = "About" };
        Assert.Equal($"<a href=\"/about\" data-contentid=\"{page.Id}\">About &amp; us</a>",
            InsertLink.LinkHtml(new ContentLinkResult { Content = page, LinkText = "About & us", Url = "/about" }));

        var contentId = Guid.NewGuid();
        Assert.Equal($"<a href=\"https://example.com/?a=1&amp;b=2\" target=\"_blank\" rel=\"nofollow\" title=\"Say &quot;hi&quot;\" data-contentid=\"{contentId}\">Example</a>",
            InsertLink.LinkHtml(new ManualLinkResult
            {
                Url = "https://example.com/?a=1&b=2", Text = "Example", Title = "Say \"hi\"", Target = "_blank",
                Rel = "nofollow", ContentId = contentId
            }));
        Assert.Null(InsertLink.LinkHtml("not a link"));
    }

    [Fact]
    public void ZA531_a_selected_picture_stays_inside_the_link_as_Radzen_s_own_tool_kept_it()
    {
        // Radzen gives the selected node's markup, with its mark on a selected picture
        var image = InsertLink.SelectedImage("<img src=\"/media/a.jpg\" class=\"wide rz-state-selected\" alt=\"A\">");
        Assert.Equal("<img src=\"/media/a.jpg\" class=\"wide\" alt=\"A\">", image);
        Assert.Equal("<img src=\"/media/b.jpg\">", InsertLink.SelectedImage("<img src=\"/media/b.jpg\" class=\"rz-state-selected\">"));
        // Not a picture (text, a paragraph, nothing): the link holds its text
        Assert.Null(InsertLink.SelectedImage("<p>Hello</p>"));
        Assert.Null(InsertLink.SelectedImage(null));

        var page = new Content { Name = "About" };
        Assert.Equal($"<a href=\"/about\" data-contentid=\"{page.Id}\"><img src=\"/media/b.jpg\"></a>",
            InsertLink.LinkHtml(new ContentLinkResult { Content = page, LinkText = "About", Url = "/about" }, "<img src=\"/media/b.jpg\">"));
        Assert.Equal("<a href=\"https://example.com\"><img src=\"/media/b.jpg\"></a>",
            InsertLink.LinkHtml(new ManualLinkResult { Url = "https://example.com", Text = "https://example.com" }, "<img src=\"/media/b.jpg\">"));
    }

    [Fact]
    public async Task ZA572_the_radzen_editor_is_given_its_stored_value_without_script()
    {
        await using var site = await PanelSite.CreateAsync(answer: false);
        await site.Renderer.RenderAsync<RichTextEditorProperty>(new Dictionary<string, object?>
        {
            [nameof(RichTextEditorProperty.Settings)] = "{}",
            [nameof(RichTextEditorProperty.Value)] =
                "<p style=\"color: red\">Hi <a href=\"/about\" data-contentid=\"1\">about</a></p><img src=\"x\" onerror=\"alert(1)\"><a href=\"javascript:alert(2)\">x</a>"
        });

        // Radzen writes its value into the page as HTML: a stored handler ran in every admin's browser that opened it
        var editor = site.Renderer.Components<RadzenHtmlEditor>().Single();
        Assert.DoesNotContain("onerror", editor.Value, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("javascript:", editor.Value, StringComparison.OrdinalIgnoreCase);
        // What the editor's tools write stays, a page link with its site path (no path base: D141)
        Assert.Contains("Hi <a href=\"/about\" data-contentid=\"1\">about</a></p>", editor.Value, StringComparison.Ordinal);
        Assert.Contains("<p style=\"color:", editor.Value, StringComparison.Ordinal);
    }

    // ZA-539 -----------------------------------------------------------------------------------------------------

    private static List<NavigationItem> ThreeItems() =>
        [new() { Name = "Home" }, new() { Name = "About" }, new() { Name = "Contact" }];

    [Fact]
    public async Task ZA539_a_sort_closed_without_Save_leaves_the_order_as_it_was()
    {
        var items = ThreeItems();
        var before = items.ToList();
        await using var site = await PanelSite.CreateAsync(answer: true);
        var panel = await site.OpenPanelAsync<NavigationItemSort>(new Dictionary<string, object>
        {
            [nameof(NavigationItemSort.Items)] = items
        });

        // Dragged: Home to the end
        var list = site.Renderer.Components<SortableList<NavigationItem>>().Single();
        await site.Renderer.Dispatcher.InvokeAsync(() => list.OnUpdateJS(0, 2));

        // The list the editor holds is not the one dragged: it kept its order while the panel was open
        Assert.Equal(before, items);

        // Closed without Save: asked first ("Discard changes?"), and the order is still the old one
        await site.ClickCloseButtonAsync();
        Assert.Equal(1, site.Prompt.Asked);
        Assert.True((await panel.Result.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken)).Cancelled);
        Assert.Equal(before, items);
    }

    [Fact]
    public async Task ZA539_Save_closes_with_the_new_order_which_the_editor_puts_on_its_list()
    {
        var items = ThreeItems();
        var (home, about, contact) = (items[0], items[1], items[2]);
        await using var site = await PanelSite.CreateAsync(answer: false);
        var panel = await site.OpenPanelAsync<NavigationItemSort>(new Dictionary<string, object>
        {
            [nameof(NavigationItemSort.Items)] = items
        });

        var list = site.Renderer.Components<SortableList<NavigationItem>>().Single();
        await site.Renderer.Dispatcher.InvokeAsync(() => list.OnUpdateJS(0, 2));
        // Save is the form's submit (ZP-231, Roadmap D465)
        await site.Renderer.RaiseAsync(site.Renderer.Elements().Single(e => e.Name == "form"), "onsubmit", EventArgs.Empty);

        var result = await panel.Result.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        Assert.Equal(0, site.Prompt.Asked);
        var sorted = Assert.IsType<List<NavigationItem>>(result.Data);
        Assert.Equal([about, contact, home], sorted);
        // The list given takes the order on Save, as a caller that read it afterwards had it
        Assert.Equal([about, contact, home], items);

        NavigationProperty.ApplyOrder(items, sorted);
        Assert.Equal([about, contact, home], items);
    }

    [Fact]
    public async Task ZA539_a_panel_whose_order_was_put_back_closes_without_asking()
    {
        await using var site = await PanelSite.CreateAsync(answer: false);
        var panel = await site.OpenPanelAsync<NavigationItemSort>(new Dictionary<string, object>
        {
            [nameof(NavigationItemSort.Items)] = ThreeItems()
        });

        var list = site.Renderer.Components<SortableList<NavigationItem>>().Single();
        await site.Renderer.Dispatcher.InvokeAsync(() => list.OnUpdateJS(0, 2));
        await site.Renderer.Dispatcher.InvokeAsync(() => list.OnUpdateJS(2, 0));

        await site.ClickCloseButtonAsync();
        Assert.Equal(0, site.Prompt.Asked);
        Assert.True((await panel.Result.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken)).Cancelled);
    }

    [Fact]
    public void ZA539_the_saved_order_keeps_an_item_added_since_and_drops_one_removed_since()
    {
        var items = ThreeItems();
        var (home, about, contact) = (items[0], items[1], items[2]);
        List<NavigationItem> sorted = [contact, about, home];
        var added = new NavigationItem { Name = "Blog" };
        items.Add(added);
        items.Remove(about);

        NavigationProperty.ApplyOrder(items, sorted);

        Assert.Equal([contact, home, added], items);
    }

    // ZA-537 -----------------------------------------------------------------------------------------------------

    [Fact]
    public async Task ZA537_a_typed_link_s_Save_is_enabled_as_the_address_is_typed()
    {
        await using var site = await PanelSite.CreateAsync(answer: false);
        // Opened on an existing link with no address: the Manual tab, Save disabled
        await site.OpenPanelAsync<ContentLinkDialog>(new Dictionary<string, object>
        {
            [nameof(ContentLinkDialog.ExistingLink)] = new LinkInfo(string.Empty, "Read more", null, null)
        });
        Assert.True(site.SaveButton().Attributes.ContainsKey("disabled"));

        // A letter typed, the box not left: Save is enabled (it waited for the box to lose the focus)
        var url = site.Renderer.Elements().Single(e => e.Name == "input" && e["name"] == "contentLinkUrl");
        Assert.True(url.Handlers.ContainsKey("oninput"));
        await site.Renderer.RaiseAsync(url, "oninput", new ChangeEventArgs { Value = "https://example.com" });

        Assert.False(site.SaveButton().Attributes.ContainsKey("disabled"));
    }

    [Fact]
    public async Task ZA537_the_navigation_item_s_messages_are_under_their_boxes_and_tied_to_them()
    {
        await using var site = await PanelSite.CreateAsync(answer: false);
        var panel = await site.OpenPanelAsync<NavigationItemEditor>([]);

        // Saved empty (Enter in a box, or Save): the panel stays open, each box marked and described by its message
        var form = site.Renderer.Elements().Single(e => e.Name == "form");
        await site.Renderer.RaiseAsync(form, "onsubmit", EventArgs.Empty);
        Assert.False(panel.Result.IsCompleted);

        foreach (var (box, label) in new[] { ("navigationItemName", "Name"), ("navigationItemUrl", "URL") })
        {
            var input = site.Renderer.Elements().Single(e => e.Name == "input" && e["name"] == box);
            Assert.Equal("true", input["aria-invalid"]);
            // The message, then the box's help (R3.17, e09-d)
            Assert.Equal($"{box}-error {box}-help", input["aria-describedby"]);
            var message = site.Renderer.Elements().Single(e => e["id"] == $"{box}-error");
            Assert.Equal("zauber-field-message", message["class"]);
            Assert.Contains(site.Renderer.Elements(), e => e.Text.Contains($"The {label} field is required", StringComparison.Ordinal));
        }

        // A name typed clears its own message only
        var name = site.Renderer.Elements().Single(e => e.Name == "input" && e["name"] == "navigationItemName");
        await site.Renderer.RaiseAsync(name, "onchange", new ChangeEventArgs { Value = "Home" });
        name = site.Renderer.Elements().Single(e => e.Name == "input" && e["name"] == "navigationItemName");
        Assert.Null(name["aria-invalid"]);
        Assert.DoesNotContain(site.Renderer.Elements(), e => e["id"] == "navigationItemName-error");
        Assert.Contains(site.Renderer.Elements(), e => e["id"] == "navigationItemUrl-error");

        // Both given: Save closes the panel with the item
        var url = site.Renderer.Elements().Single(e => e.Name == "input" && e["name"] == "navigationItemUrl");
        await site.Renderer.RaiseAsync(url, "onchange", new ChangeEventArgs { Value = "/" });
        await site.Renderer.RaiseAsync(site.Renderer.Elements().Single(e => e.Name == "form"), "onsubmit", EventArgs.Empty);
        var result = await panel.Result.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        Assert.Equal("Home", Assert.IsType<NavigationItem>(result.Data).Name);
    }

    [Fact]
    public void ZA537_the_navigation_item_s_checks_name_their_field()
    {
        var problems = NavigationItemEditor.Problems(new NavigationItem(), null);
        Assert.Equal(["Name", "Url"], problems.Select(p => p.Field).Order(StringComparer.Ordinal));
        Assert.Empty(NavigationItemEditor.Problems(new NavigationItem { Name = "Home", Url = "/" }, null));
    }

    // R6.2 (RV-41): files upload as soon as they are dropped or chosen, so the upload has no Upload or Clear button to
    // press (ZA-537's Upload, which did nothing with no file, is gone with them); its own panel has Close only
    [Fact]
    public async Task R62_the_upload_has_no_upload_or_clear_button_and_its_panel_has_close_only()
    {
        var html = await AdminRenderer.RenderAsync<MultipleMediaUpload>(AddUploadServices);
        var inPanel = await AdminRenderer.RenderAsync<MultipleMediaUpload>(AddUploadServices,
            new Dictionary<string, object?> { [nameof(MultipleMediaUpload.ShowClose)] = true });

        Assert.DoesNotContain(">Upload<", html, StringComparison.Ordinal);
        Assert.DoesNotContain(">Clear<", html, StringComparison.Ordinal);
        Assert.DoesNotContain("zauber-footer-actions", html, StringComparison.Ordinal);
        // The drop zone's input takes the files, named with the zone's sentence
        Assert.Contains("aria-label=\"Choose files to upload or drop them here\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("disabled", SingleButton(inPanel, "Close"), StringComparison.Ordinal);
        Assert.Contains("zauber-upload-zone is-boxed", inPanel, StringComparison.Ordinal);
    }

    // R6.2: on the folder view the page is the drop target and its Upload button the chooser: no zone, and the input
    // out of sight and out of the tab order
    [Fact]
    public async Task R62_with_no_drop_zone_the_input_is_hidden_and_out_of_the_tab_order()
    {
        var html = await AdminRenderer.RenderAsync<MultipleMediaUpload>(AddUploadServices,
            new Dictionary<string, object?> { [nameof(MultipleMediaUpload.DropZone)] = false });

        Assert.DoesNotContain("zauber-upload-drop", html, StringComparison.Ordinal);
        Assert.Matches("<div class=\"zauber-visually-hidden\" aria-hidden=\"true\"[^>]*>\\s*<input[^>]*tabindex=\"-1\"", html);
    }

    private static void AddUploadServices(IServiceCollection services)
    {
        services.AddRadzenComponents();
        services.AddOptions();
        services.AddSingleton<ExtensionManager>();
        services.AddSingleton<ProviderService>();
        services.AddSingleton<AppState>();
        services.AddSingleton<TreeState>();
        services.AddSingleton<IImageUrlGenerator, ImageResizeUrlGenerator>();
    }

    // The <button …>…Text…</button> whose text is <paramref name="text"/>
    private static string SingleButton(string html, string text)
    {
        var matches = System.Text.RegularExpressions.Regex.Matches(html, "<button[^>]*>(?:(?!</button>).)*</button>",
            System.Text.RegularExpressions.RegexOptions.Singleline)
            .Select(m => m.Value)
            .Where(b => b.Contains($">{text}<", StringComparison.Ordinal))
            .ToList();
        return Assert.Single(matches);
    }

    // ZA-538 -----------------------------------------------------------------------------------------------------

    [Fact]
    public void ZA538_the_icon_search_matches_in_any_case_those_starting_with_it_first()
    {
        string[] icons = ["account_circle", "home", "home_work", "house", "other_houses", "store"];

        // "Home" found nothing (a case-sensitive StartsWith)
        Assert.Equal(["home", "home_work"], EditorDialogsMatch(icons, "Home"));
        // Names with the term inside them too, after those that start with it
        Assert.Equal(["house", "other_houses"], EditorDialogsMatch(icons, "HOUSE"));
        // A space is the names' underscore
        Assert.Equal(["home_work"], EditorDialogsMatch(icons, "home work"));
        // No search: every icon
        Assert.Equal(icons, EditorDialogsMatch(icons, "  "));
        Assert.Empty(EditorDialogsMatch(icons, "zzz"));
    }

    private static IReadOnlyList<string> EditorDialogsMatch(string[] icons, string search) =>
        ListMaterialIconsDialog.Match(icons, search);

    [Fact]
    public async Task ZA538_the_icon_chooser_draws_a_page_of_icons_with_Show_more()
    {
        var html = await AdminRenderer.RenderAsync<ListMaterialIconsDialog>(services => services.AddRadzenComponents());

        // All 2,234 names were drawn at once, and again on every key
        var drawn = System.Text.RegularExpressions.Regex.Count(html, "zauber-icon-choice\"");
        Assert.Equal(ListMaterialIconsDialog.PageSize, drawn);
        Assert.Contains("Show 200 more (", html, StringComparison.Ordinal);
        // The count of a search is said politely (WCAG 4.1.3)
        Assert.Contains("role=\"status\" aria-live=\"polite\"", html, StringComparison.Ordinal);
    }

    // ZA-524 -----------------------------------------------------------------------------------------------------

    [Fact]
    public async Task ZA524_a_media_page_for_an_id_not_stored_says_so_and_goes_to_the_section_s_start()
    {
        var media = MediaService(_ => null);
        await using var page = await MediaPage.RenderAsync(media, mayRestore: true);

        // It failed on the item it did not find ("This page could not be shown")
        Assert.Empty(page.Renderer.Errors);
        // A title that says what happened, and one sentence (UI guide §6.7, ZA-781)
        Assert.Contains(page.Notifications.Messages, m => m.Severity == NotificationSeverity.Error &&
            m.Summary == "Media item not found" && m.Detail == "It may have been deleted.");
        Assert.Equal("https://localhost/admin/media", page.Navigation.Requested);
        Assert.True(page.Navigation.Replaced);
        // Nothing of the form: no box, no Save
        Assert.DoesNotContain(page.Renderer.Elements(), e => e["class"]?.Contains("zauber-footer-actions", StringComparison.Ordinal) == true);
    }

    [Fact]
    public async Task ZA524_a_binned_media_item_opens_read_only_with_a_notice_and_Restore()
    {
        // A file: its Details card holds its fields (a folder's page has Info only, R6.3)
        var binned = new MediaItem { Name = "Old logo", MediaType = MediaType.Pdf, Url = "media/old/old-logo.pdf", Deleted = true };
        await using var page = await MediaPage.RenderAsync(MediaService(p => p.IncludeDeleted ? binned : null), mayRestore: true, binned.Id);

        Assert.Empty(page.Renderer.Errors);
        Assert.Contains(page.Renderer.Elements(), e => e.Text.Contains("This item is in the recycle bin", StringComparison.Ordinal));
        // The name can be copied (read-only, not disabled, D491); no Save, no Create (nothing is made in the bin)
        var fields = page.Renderer.Elements().Single(e => e.Name == "fieldset");
        Assert.False(fields.Attributes.ContainsKey("disabled"));
        var name = page.Renderer.Elements().Single(e => e.Name == "input");
        Assert.Equal("True", name["readonly"]);
        Assert.False(name.Attributes.ContainsKey("disabled"));
        Assert.DoesNotContain(page.Renderer.Elements(), e => e.Name == "button" && e["class"]?.Contains("zauber-btn-state", StringComparison.Ordinal) == true);
        Assert.DoesNotContain(page.Renderer.Elements(), e => e.Text.Contains("Create", StringComparison.Ordinal) && e.Name == "button");
        Assert.Single(page.Renderer.Elements(), e => e.Name == "button" && e.Text.EndsWith("Restore", StringComparison.Ordinal));
        // The page asks nothing on leaving: it holds nothing to save
        Assert.Equal(0, page.Prompt.Asked);
    }

    [Fact]
    public async Task ZA524_Restore_is_not_offered_to_a_user_who_may_not_open_Media()
    {
        var binned = new MediaItem { Name = "Old logo", MediaType = MediaType.Pdf, Url = "media/old/old-logo.pdf", Deleted = true };
        await using var page = await MediaPage.RenderAsync(MediaService(p => p.IncludeDeleted ? binned : null), mayRestore: false, binned.Id);

        Assert.Contains(page.Renderer.Elements(), e => e.Text.Contains("This item is in the recycle bin", StringComparison.Ordinal));
        Assert.DoesNotContain(page.Renderer.Elements(), e => e.Name == "button" && e.Text.EndsWith("Restore", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ZA524_Restore_takes_the_item_out_of_the_bin_and_the_page_is_editable_again()
    {
        var item = new MediaItem { Name = "Old logo", MediaType = MediaType.Pdf, Url = "media/old/old-logo.pdf", Deleted = true };
        var restored = new List<Guid>();
        var media = Fake<IMediaService>.Create((method, args) => method.Name switch
        {
            nameof(IMediaService.GetMediaAsync) => Task.FromResult<MediaItem?>(item),
            nameof(IMediaService.QueryMediaAsync) => Task.FromResult(new PaginatedList<MediaItem>()),
            nameof(IMediaService.RestoreMediaAsync) => Restore((RestoreMediaParameters)args![0]!),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        });

        Task<HandlerResult<MediaItem>> Restore(RestoreMediaParameters parameters)
        {
            restored.Add(parameters.MediaId);
            item = new MediaItem { Id = item.Id, Name = item.Name, MediaType = MediaType.Pdf, Url = item.Url };
            return Task.FromResult(new HandlerResult<MediaItem> { Success = true, Entity = item });
        }

        await using var page = await MediaPage.RenderAsync(media, mayRestore: true, item.Id);
        await page.Renderer.RaiseAsync(page.Renderer.Elements().Single(e => e.Name == "button" && e.Text.EndsWith("Restore", StringComparison.Ordinal)),
            "onclick", new MouseEventArgs());

        Assert.Equal([item.Id], restored);
        Assert.Contains(page.Notifications.Messages, m => m.Severity == NotificationSeverity.Success && m.Summary == "'Old logo' restored");
        Assert.DoesNotContain(page.Renderer.Elements(), e => e.Text.Contains("This item is in the recycle bin", StringComparison.Ordinal));
        Assert.False(page.Renderer.Elements().Single(e => e.Name == "fieldset").Attributes.ContainsKey("disabled"));
        Assert.Single(page.Renderer.Elements(), e => e.Name == "button" && e["class"]?.Contains("zauber-btn-state", StringComparison.Ordinal) == true);
        Assert.Empty(page.Renderer.Errors);
    }

    [Fact]
    public void ZA524_a_binned_item_s_page_leaves_on_its_own_delete_not_on_another_item_s()
    {
        var binnedAt = DateTime.UtcNow;
        var folder = new MediaItem { MediaType = MediaType.Folder, Deleted = true, DateUpdated = binnedAt };
        var image = new MediaItem { MediaType = MediaType.Image, ParentId = folder.Id, Deleted = true, DateUpdated = binnedAt };
        image.Path = [folder.Id, image.Id];
        var other = new MediaItem { Deleted = true, DateUpdated = DateTime.UtcNow.AddMinutes(1) };

        // Already in the bin and shown read-only (D421): another item's delete leaves it be; it left on every delete
        Assert.False(EntityPages.MediaPageLeaves(image.Id, image, other));
        // Binned now, on its own or with the folder above it (one stamp), or deleted for good: it leaves
        Assert.True(EntityPages.MediaPageLeaves(image.Id, image, image));
        Assert.True(EntityPages.MediaPageLeaves(image.Id, image, folder));
        Assert.True(EntityPages.MediaPageLeaves(image.Id, null, image));
        // The folder above binned again later (another stamp): not this item's delete
        Assert.False(EntityPages.MediaPageLeaves(image.Id, image,
            new MediaItem { Id = folder.Id, Deleted = true, DateUpdated = binnedAt.AddMinutes(5) }));
        // A live item stays
        Assert.False(EntityPages.MediaPageLeaves(image.Id, new MediaItem { Id = image.Id }, image));
    }

    [Fact]
    public async Task ZA524_a_binned_item_s_page_follows_a_restore_made_elsewhere()
    {
        var item = new MediaItem { Name = "Old logo", MediaType = MediaType.Pdf, Url = "media/old/old-logo.pdf", Deleted = true };
        var media = Fake<IMediaService>.Create((method, args) => method.Name switch
        {
            nameof(IMediaService.GetMediaAsync) => Task.FromResult<MediaItem?>(
                ((GetMediaParameters)args![0]!).IncludeDeleted || !item.Deleted ? item : null),
            nameof(IMediaService.QueryMediaAsync) => Task.FromResult(new PaginatedList<MediaItem>()),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        });
        await using var page = await MediaPage.RenderAsync(media, mayRestore: true, item.Id);
        Assert.Contains(page.Renderer.Elements(), e => e.Text.Contains("This item is in the recycle bin", StringComparison.Ordinal));

        // Restored from the bin's tree, the page's Actions or by someone else: the service tells every admin
        item = new MediaItem { Id = item.Id, Name = item.Name, MediaType = MediaType.Pdf, Url = item.Url };
        await page.Renderer.Dispatcher.InvokeAsync(() => page.AppState.NotifyMediaSaved(item, "someone"));

        Assert.DoesNotContain(page.Renderer.Elements(), e => e.Text.Contains("This item is in the recycle bin", StringComparison.Ordinal));
        Assert.Single(page.Renderer.Elements(), e => e.Name == "button" && e["class"]?.Contains("zauber-btn-state", StringComparison.Ordinal) == true);
        Assert.Empty(page.Renderer.Errors);
    }

    [Fact]
    public async Task ZA524_a_page_s_Restore_saves_nothing_when_it_is_live_already()
    {
        var page = new Content { Name = "Old news" };
        var content = Fake<IContentService>.Create((method, _) => method.Name switch
        {
            nameof(IContentService.GetContentAsync) => Task.FromResult<Content?>(page),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        });
        var membership = Fake<IMembershipService>.Create((_, _) => Task.FromResult<User?>(null));

        // Restored with a page above it, or by someone else: no second save (new stamp, audit row, hooks)
        var result = await RecycleBinRestore.RestoreContentAsync(content, membership, new AppState(), page.Id);

        Assert.True(result!.Success);
        Assert.Same(page, result.Entity);
    }

    [Fact]
    public async Task ZA524_a_folder_page_for_a_binned_folder_opens_its_item_page_and_for_a_missing_one_the_start()
    {
        var binned = new MediaItem { Name = "Archive", MediaType = MediaType.Folder, Deleted = true };
        await using (var page = await MediaPage.RenderFolderAsync(MediaService(p => p.IncludeDeleted ? binned : null), binned.Id))
        {
            // It drew an empty folder: the item page shows it read-only with Restore
            Assert.Equal($"https://localhost/admin/media/updatemedia/{binned.Id}", page.Navigation.Requested);
            Assert.True(page.Navigation.Replaced);
            Assert.Empty(page.Renderer.Errors);
        }

        await using (var page = await MediaPage.RenderFolderAsync(MediaService(_ => null), Guid.NewGuid()))
        {
            Assert.Equal("https://localhost/admin/media", page.Navigation.Requested);
            Assert.Contains(page.Notifications.Messages, m => m.Severity == NotificationSeverity.Error);
            Assert.Empty(page.Renderer.Errors);
        }
    }

    [Fact]
    public async Task ZA524_the_bin_notice_shows_for_a_binned_item_and_offers_Restore_only_when_given()
    {
        var html = await AdminRenderer.RenderAsync<RecycledItemNotice>(services => services.AddRadzenComponents(),
            new Dictionary<string, object?> { [nameof(RecycledItemNotice.Binned)] = true });
        Assert.Contains("This item is in the recycle bin", html, StringComparison.Ordinal);
        Assert.Contains("It cannot be changed here.", html, StringComparison.Ordinal);
        Assert.DoesNotContain(">Restore<", html, StringComparison.Ordinal);

        var restorable = await AdminRenderer.RenderAsync<RecycledItemNotice>(services => services.AddRadzenComponents(),
            new Dictionary<string, object?>
            {
                [nameof(RecycledItemNotice.Binned)] = true,
                [nameof(RecycledItemNotice.Restore)] = EventCallback.Factory.Create(new object(), () => { })
            });
        Assert.Contains("Restore it to edit it again.", restorable, StringComparison.Ordinal);
        Assert.Contains(">Restore<", restorable, StringComparison.Ordinal);

        var live = await AdminRenderer.RenderAsync<RecycledItemNotice>(services => services.AddRadzenComponents());
        Assert.DoesNotContain("recycle bin", live, StringComparison.Ordinal);
    }

    [Fact]
    public async Task D421_read_only_fields_are_a_disabled_fieldset_only_while_read_only()
    {
        RenderFragment box = b => b.AddMarkupContent(0, "<input name=\"title\"/>");
        var readOnly = await AdminRenderer.RenderAsync<ReadOnlyFields>(_ => { },
            new Dictionary<string, object?> { [nameof(ReadOnlyFields.ReadOnly)] = true, [nameof(ReadOnlyFields.ChildContent)] = box });
        Assert.Matches("<fieldset[^>]*class=\"zauber-read-only-fields\"[^>]* disabled", readOnly);
        Assert.Contains("<input name=\"title\"/>", readOnly, StringComparison.Ordinal);

        var editable = await AdminRenderer.RenderAsync<ReadOnlyFields>(_ => { },
            new Dictionary<string, object?> { [nameof(ReadOnlyFields.ChildContent)] = box });
        Assert.DoesNotMatch("<fieldset[^>]* disabled", editable);
    }

    [Fact]
    public async Task ZA524_a_page_s_Restore_takes_it_out_of_the_bin_with_what_went_with_it_and_says_it_changed()
    {
        var page = new Content { Name = "Old news", Deleted = true };
        SaveContentParameters? saved = null;
        var content = Fake<IContentService>.Create((method, args) => method.Name switch
        {
            nameof(IContentService.GetContentAsync) => Task.FromResult<Content?>(
                ((GetContentParameters)args![0]!) is { IncludeDeleted: true, IncludeChildren: true } ? page : null),
            nameof(IContentService.SaveContentAsync) => Save((SaveContentParameters)args![0]!),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        });

        Task<HandlerResult<Content>> Save(SaveContentParameters parameters)
        {
            saved = parameters;
            return Task.FromResult(new HandlerResult<Content> { Success = true, Entity = parameters.Content });
        }

        var membership = Fake<IMembershipService>.Create((_, _) => Task.FromResult<User?>(new User { UserName = "editor" }));
        var appState = new AppState();
        var changed = new List<Guid>();
        Task OnChanged(Content? c, string user)
        {
            changed.Add(c!.Id);
            return Task.CompletedTask;
        }

        appState.OnContentChanged += OnChanged;

        var result = await RecycleBinRestore.RestoreContentAsync(content, membership, appState, page.Id);

        Assert.True(result!.Success);
        Assert.False(saved!.Content!.Deleted);
        Assert.True(saved.ExcludePropertyData);
        Assert.Equal([page.Id], changed);
        appState.OnContentChanged -= OnChanged;
    }

    [Fact]
    public async Task ZA524_a_binned_page_opens_in_the_content_editor_read_only_with_Restore_and_no_Save()
    {
        var type = new ContentType { Name = "Text Page", Alias = "textPage" };
        type.Tabs.Add(new Tab { Name = "Content", SortOrder = 1 });
        var page = new Content { Name = "Old news", ContentTypeId = type.Id, ContentType = type, Deleted = true };
        page.Path = [page.Id];
        await using var editor = await ContentEditorSite.RenderAsync(page, type);

        Assert.Empty(editor.Renderer.Errors);
        Assert.Contains(editor.Renderer.Elements(), e => e.Text.Contains("This item is in the recycle bin", StringComparison.Ordinal));
        Assert.Single(editor.Renderer.Elements(), e => e.Name == "button" && e.Text.EndsWith("Restore", StringComparison.Ordinal));
        // The name and the URL read-only, not disabled, so the text can be copied (D491); the tabs sit outside the
        // fieldsets; no footer
        Assert.Equal("True", editor.Renderer.Elements().Single(e => e.Name == "input" && e["name"] == "Name")["readonly"]);
        var url = editor.Renderer.Elements().Single(e => e.Name == "input" && e["name"] == "Url");
        Assert.Equal("True", url["readonly"]);
        Assert.False(url.Attributes.ContainsKey("disabled"));
        var fieldsets = editor.Renderer.Elements().Where(e => e.Name == "fieldset").ToList();
        Assert.NotEmpty(fieldsets);
        Assert.All(fieldsets, f => Assert.False(f.Attributes.ContainsKey("disabled")));
        Assert.DoesNotContain(editor.Renderer.Elements(), e => e["class"]?.Contains("zauber-footer-actions", StringComparison.Ordinal) == true);
    }

    // R3.4 (RV-27, c02-c) replaced ZA-524's toast and redirect: the page says so in place, at its address, with the
    // way to the section's start; still never the content type list, as if creating a page
    [Fact]
    public async Task ZA524_a_page_not_stored_says_so_in_place_not_the_create_list()
    {
        await using var editor = await ContentEditorSite.RenderAsync(null, null);

        Assert.Empty(editor.Renderer.Errors);
        Assert.Empty(editor.Notifications.Messages);
        Assert.Null(editor.Navigation.Requested);
        Assert.Equal("Content not found", Assert.Single(editor.Renderer.Elements(), e => e.Name == "h1").Text.Trim());
        var link = Assert.Single(editor.Renderer.Elements(), e => e.Name == "a");
        Assert.Equal("Go to Content", link.Text.Trim());
        Assert.EndsWith("/admin/content", link["href"], StringComparison.Ordinal);
        Assert.DoesNotContain(editor.Renderer.Elements(), e => e["class"]?.Contains("zauber-ws-head", StringComparison.Ordinal) == true);
    }

    [Fact]
    public async Task ZA570_the_content_type_page_for_a_type_not_stored_leaves_once_drawn_so_its_notification_stays()
    {
        await using var site = await ContentEditorSite.RenderContentTypeAsync();

        Assert.Empty(site.Renderer.Errors);
        Assert.Contains(site.Notifications.Messages, m => m.Severity == NotificationSeverity.Error && m.Summary == "Content type does not exist");
        // Navigated after the first draw (a navigation during a full page load's first draw loaded the next page in
        // full and lost the notification), in place of the address
        Assert.Equal("https://localhost/admin/structure", site.Navigation.Requested);
        Assert.True(site.Navigation.Replaced);
    }

    /// <summary>The content editor on its page for one stored page (or none), with what it is given in the admin.</summary>
    private sealed class ContentEditorSite : IAsyncDisposable
    {
        private readonly ServiceProvider _provider;

        private ContentEditorSite(ServiceProvider provider)
        {
            _provider = provider;
            Renderer = new InteractiveRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        }

        public InteractiveRenderer Renderer { get; }
        public RecordingNavigationManager Navigation => (RecordingNavigationManager)_provider.GetRequiredService<NavigationManager>();
        public NotificationService Notifications => _provider.GetRequiredService<NotificationService>();

        public static async Task<ContentEditorSite> RenderAsync(Content? page, ContentType? type)
        {
            var content = Fake<IContentService>.Create((method, _) => method.Name switch
            {
                nameof(IContentService.GetContentAsync) => Task.FromResult(page),
                nameof(IContentService.GetContentTypeAsync) => Task.FromResult(type),
                _ => DefaultResult(method.ReturnType)
            });
            var provider = AdminRenderer.CreateServices(services =>
            {
                AdminRenderer.AddActionsMenuServices(services);
                services.AddSingleton(content);
                services.AddSingleton(Fake<IMembershipService>.Create((method, _) => DefaultResult(method.ReturnType)));
                services.AddSingleton(Fake<IContentVersioningService>.Create((method, _) => DefaultResult(method.ReturnType)));
                services.AddSingleton(new Microsoft.AspNetCore.Identity.UserManager<User>(
                    Fake<Microsoft.AspNetCore.Identity.IUserStore<User>>.Create((_, _) => null), null!, null!, null!, null!,
                    null!, null!, null!, null!));
                services.AddSingleton<ValidateService<Content>>();
                services.AddSingleton<IJSRuntime, ModuleJs>();
                services.AddSingleton<NavigationManager, RecordingNavigationManager>();
                services.AddSingleton<IUnsavedChangesPrompt>(new UnsavedChangesTests.FakePrompt(false, false));
                services.AddSingleton(Fake<IBackOfficeAccessService>.Create((method, _) => method.Name switch
                {
                    nameof(IBackOfficeAccessService.CanOpenSectionAsync) => Task.FromResult(true),
                    _ => throw new InvalidOperationException($"{method.Name} was not expected")
                }));
            });
            var site = new ContentEditorSite(provider);
            await site.Renderer.RenderAsync<ZauberCMS.Components.Admin.ContentSection.ContentEditor>(new Dictionary<string, object?>
            {
                [nameof(ZauberCMS.Components.Admin.ContentSection.ContentEditor.ContentId)] = page?.Id ?? Guid.NewGuid()
            });
            return site;
        }

        public static async Task<ContentEditorSite> RenderContentTypeAsync()
        {
            var provider = AdminRenderer.CreateServices(services =>
            {
                AdminRenderer.AddActionsMenuServices(services);
                services.AddSingleton(Fake<IContentService>.Create((method, _) => DefaultResult(method.ReturnType)));
                services.AddSingleton<ValidateService<ContentType>>();
                services.AddSingleton<IModalService, ModalService>();
                services.AddSingleton(Fake<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>.Create((_, _) => null));
                services.AddSingleton<IJSRuntime, ModuleJs>();
                services.AddSingleton<NavigationManager, RecordingNavigationManager>();
                services.AddSingleton<IUnsavedChangesPrompt>(new UnsavedChangesTests.FakePrompt(false, false));
            });
            var site = new ContentEditorSite(provider);
            await site.Renderer.RenderAsync<ZauberCMS.Components.Admin.StructureSection.ContentTypeEditor>(new Dictionary<string, object?>
            {
                [nameof(ZauberCMS.Components.Admin.StructureSection.ContentTypeEditor.ContentTypeId)] = Guid.NewGuid()
            });
            return site;
        }

        // A completed task of nothing (an empty page for a list), for the calls a test does not care about
        private static object? DefaultResult(Type returnType)
        {
            if (!returnType.IsGenericType || returnType.GetGenericTypeDefinition() != typeof(Task<>))
            {
                return returnType == typeof(Task) ? Task.CompletedTask : null;
            }

            var resultType = returnType.GetGenericArguments()[0];
            var value = resultType.IsGenericType && resultType.GetGenericTypeDefinition() == typeof(PaginatedList<>)
                ? Activator.CreateInstance(resultType)
                : resultType.IsValueType ? Activator.CreateInstance(resultType) : null;
            return typeof(Task).GetMethod(nameof(Task.FromResult))!.MakeGenericMethod(resultType).Invoke(null, [value]);
        }

        public async ValueTask DisposeAsync()
        {
            await Renderer.DisposeAsync();
            await _provider.DisposeAsync();
        }
    }

    // ZP-211 -----------------------------------------------------------------------------------------------------

    [Fact]
    public async Task ZP211_the_media_item_s_footer_starts_with_the_folders_above_it()
    {
        var top = new MediaItem { Name = "Photos", MediaType = MediaType.Folder };
        var inner = new MediaItem { Name = "2026", MediaType = MediaType.Folder, ParentId = top.Id };
        var image = new MediaItem { Name = "Beach", MediaType = MediaType.Pdf, Url = "media/beach/beach.pdf", ParentId = inner.Id };
        image.Path = [top.Id, inner.Id, image.Id];
        QueryMediaParameters? asked = null;
        var media = Fake<IMediaService>.Create((method, args) => method.Name switch
        {
            nameof(IMediaService.GetMediaAsync) => Task.FromResult<MediaItem?>(image),
            nameof(IMediaService.QueryMediaAsync) => Query((QueryMediaParameters)args![0]!),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        });

        Task<PaginatedList<MediaItem>> Query(QueryMediaParameters parameters)
        {
            asked = parameters;
            // Not in the path's order: the breadcrumb is
            return Task.FromResult(new PaginatedList<MediaItem> { Items = [inner, top], TotalItems = 2, TotalPages = 1 });
        }

        await using var page = await MediaPage.RenderAsync(media, mayRestore: true, image.Id);

        Assert.Equal([top.Id, inner.Id], asked!.Ids);
        Assert.False(asked.IncludeDeleted);
        var links = page.Renderer.Elements().Where(e => e.Name == "a" && e["href"]?.Contains("/admin/media/folder/", StringComparison.Ordinal) == true).ToList();
        Assert.Equal([$"/admin/media/folder/{top.Id}", $"/admin/media/folder/{inner.Id}"], links.Select(l => l["href"]));
        Assert.Empty(page.Renderer.Errors);
    }

    [Fact]
    public async Task ZP211_an_item_at_the_top_has_media_and_its_name_for_breadcrumb_and_asks_for_no_folders()
    {
        // R6.3 (RV-27): the footer starts with the Media section and ends with the item, with no folder between (the
        // media service answers GetMediaAsync only, so a query for folders fails the test)
        var image = new MediaItem { Name = "Logo", MediaType = MediaType.Pdf, Url = "media/logo/logo.pdf" };
        image.Path = [image.Id];
        await using var page = await MediaPage.RenderAsync(MediaService(_ => image), mayRestore: true, image.Id);

        var elements = page.Renderer.Elements();
        Assert.Single(elements, e => e["class"]?.Contains("zauber-footer-actions-start", StringComparison.Ordinal) == true);
        Assert.Single(elements, e => e.Name == "a" && e["href"] == "/admin/media");
        Assert.DoesNotContain(elements, e => e.Name == "a" && e["href"]?.Contains("/admin/media/folder/", StringComparison.Ordinal) == true);
        Assert.Single(elements, e => e.Name == "span" && e["class"] == "rz-label" && e.Text == "Logo");
        Assert.Single(page.Renderer.Elements(), e => e.Name == "button" && e["class"]?.Contains("zauber-btn-state", StringComparison.Ordinal) == true);
        Assert.Empty(page.Renderer.Errors);
    }

    // ------------------------------------------------------------------------------------------------------------

    private static IMediaService MediaService(Func<GetMediaParameters, MediaItem?> get) =>
        Fake<IMediaService>.Create((method, args) => method.Name switch
        {
            nameof(IMediaService.GetMediaAsync) => Task.FromResult(get((GetMediaParameters)args![0]!)),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        });

    /// <summary>The media item page (the form on its page) or the folder page, in a renderer a test can click in.</summary>
    private sealed class MediaPage : IAsyncDisposable
    {
        private readonly ServiceProvider _provider;

        private MediaPage(ServiceProvider provider)
        {
            _provider = provider;
            Renderer = new InteractiveRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        }

        public InteractiveRenderer Renderer { get; }
        public RecordingNavigationManager Navigation => (RecordingNavigationManager)_provider.GetRequiredService<NavigationManager>();
        public NotificationService Notifications => _provider.GetRequiredService<NotificationService>();
        public AppState AppState => _provider.GetRequiredService<AppState>();
        public UnsavedChangesTests.FakePrompt Prompt => (UnsavedChangesTests.FakePrompt)_provider.GetRequiredService<IUnsavedChangesPrompt>();

        public static async Task<MediaPage> RenderAsync(IMediaService media, bool mayRestore, Guid? mediaId = null)
        {
            var page = new MediaPage(Services(media, mayRestore));
            await page.Renderer.RenderAsync<UpdateMediaForm>(new Dictionary<string, object?>
            {
                [nameof(UpdateMediaForm.MediaId)] = mediaId ?? Guid.NewGuid()
            });
            return page;
        }

        public static async Task<MediaPage> RenderFolderAsync(IMediaService media, Guid folderId)
        {
            var page = new MediaPage(Services(media, mayRestore: true));
            await page.Renderer.RenderAsync<Folder>(new Dictionary<string, object?> { [nameof(Folder.FolderId)] = folderId });
            return page;
        }

        private static ServiceProvider Services(IMediaService media, bool mayRestore) => AdminRenderer.CreateServices(services =>
        {
            AdminRenderer.AddActionsMenuServices(services);
            services.AddSingleton<ValidateService<MediaItem>>();
            services.AddSingleton<IImageUrlGenerator, ImageResizeUrlGenerator>();
            services.AddOptions();
            services.AddSingleton(media);
            services.AddSingleton<IJSRuntime, ModuleJs>();
            services.AddSingleton<NavigationManager, RecordingNavigationManager>();
            services.AddSingleton<IUnsavedChangesPrompt>(new UnsavedChangesTests.FakePrompt(false, false));
            services.AddSingleton(Fake<IBackOfficeAccessService>.Create((method, args) => method.Name switch
            {
                nameof(IBackOfficeAccessService.CanOpenSectionAsync) => Task.FromResult(mayRestore &&
                    (string)args![1]! == ZauberCMS.Core.Constants.Sections.MediaSection),
                _ => throw new InvalidOperationException($"{method.Name} was not expected")
            }));
        });

        public async ValueTask DisposeAsync()
        {
            await Renderer.DisposeAsync();
            await _provider.DisposeAsync();
        }
    }

    /// <summary>Side panels over a page, as the admin has them, with a prompt that answers "Discard changes?".</summary>
    private sealed class PanelSite : IAsyncDisposable
    {
        private readonly ServiceProvider _provider;

        private PanelSite(ServiceProvider provider, UnsavedChangesTests.FakePrompt prompt)
        {
            _provider = provider;
            Prompt = prompt;
            ModalService = provider.GetRequiredService<IModalService>();
            Renderer = new InteractiveRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        }

        public UnsavedChangesTests.FakePrompt Prompt { get; }
        public IModalService ModalService { get; }
        public InteractiveRenderer Renderer { get; }

        public static async Task<PanelSite> CreateAsync(bool answer)
        {
            var prompt = new UnsavedChangesTests.FakePrompt(answer, false);
            var provider = AdminRenderer.CreateServices(services =>
            {
                services.AddRadzenComponents();
                services.AddOptions();
                services.AddSingleton<IJSRuntime, ModuleJs>();
                services.AddSingleton<NavigationManager, LockableNavigationManager>();
                services.AddSingleton<IModalService, ModalService>();
                services.AddSingleton<IErrorBoundaryLogger, ThrowingErrorBoundaryLogger>();
                services.AddSingleton<IUnsavedChangesPrompt>(prompt);
                services.AddSingleton<IImageUrlGenerator, ImageResizeUrlGenerator>();
            });
            var site = new PanelSite(provider, prompt);
            await site.Renderer.RenderAsync<CascadingBlazoredModal>();
            return site;
        }

        public Task<IModalReference> OpenPanelAsync<TPanel>(Dictionary<string, object> parameters) where TPanel : ComponentBase =>
            Renderer.Dispatcher.InvokeAsync(() => ModalService.OpenSidePanel<TPanel>("Panel", parameters));

        // The footer's Save: the primary button that shows its own work (guide §6.1, R1.4; AdminStateButton, R3.3)
        public RenderedElement SaveButton() =>
            Renderer.Elements().Single(e => e.Name == "button" && e["class"]?.Contains("rz-primary", StringComparison.Ordinal) == true &&
                                            e["class"]?.Contains("zauber-btn-state", StringComparison.Ordinal) == true);

        public Task ClickCloseButtonAsync() =>
            Renderer.RaiseAsync(Renderer.Elements().Single(e => e["class"] == "bm-close"), "onclick", new MouseEventArgs());

        public async ValueTask DisposeAsync()
        {
            Assert.Empty(Renderer.Errors);
            await Renderer.DisposeAsync();
            await _provider.DisposeAsync();
        }
    }

    // A panel's content that throws is caught by the panel's boundary: here, a test failure
    private sealed class ThrowingErrorBoundaryLogger : IErrorBoundaryLogger
    {
        public ValueTask LogErrorAsync(Exception exception) => throw new InvalidOperationException("A panel failed", exception);
    }

    /// <summary>A navigation manager that records where it was sent, and whether in place of the address, and goes nowhere.</summary>
    internal sealed class RecordingNavigationManager : NavigationManager
    {
        public RecordingNavigationManager() => Initialize("https://localhost/", "https://localhost/admin/media");

        public string? Requested { get; private set; }
        public bool Replaced { get; private set; }

        // The form's unsaved-changes guard locks navigation, as a circuit's navigation manager allows
        protected override void SetNavigationLockState(bool value)
        {
        }

        protected override void NavigateToCore(string uri, NavigationOptions options)
        {
            Requested = ToAbsoluteUri(uri).ToString();
            Replaced = options.ReplaceHistoryEntry;
        }
    }

    /// <summary>The browser's scripts: an import gives a module whose calls do nothing (a component's module is never null).</summary>
    private sealed class ModuleJs : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => Result<TValue>();

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
            Result<TValue>();

        internal static ValueTask<TValue> Result<TValue>() =>
            ValueTask.FromResult(typeof(TValue) == typeof(IJSObjectReference) ? (TValue)(object)new Module() : default!);

        private sealed class Module : IJSObjectReference
        {
            public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => Result<TValue>();

            public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
                Result<TValue>();

            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }
}
