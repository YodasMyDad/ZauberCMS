using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Radzen;
using ZauberCMS.Components.Admin.MediaSection;
using ZauberCMS.Components.Admin.MediaSection.Dialogs;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Tests.Editors;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Components.Shared;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Media.Services;
using ZauberCMS.Core.Sections.Interfaces;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Services;
using MediaItem = ZauberCMS.Core.Media.Models.Media;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// The media item's workspace (UI redesign R6.3; guide §6.14, §7.8; RV-40; mock-ups media/g05-a…g05-g, k07-a, k07-b):
/// the content workspace's band (Back, the type's tile, the name, Details | Info, Actions), one Details card (the file's
/// row, Alt text, Requires authentication), Info (Links, Referenced by ten a page, General) and the footer (Media, the
/// folders, the item; Save). A folder's page has Info only; an item in the recycle bin shows its values to read. The
/// browser's side is MediaItemTests (E2E).
/// </summary>
public class MediaItemWorkspaceTests
{
    private static readonly MediaItem Folder = new() { Name = "Hackney", MediaType = MediaType.Folder };

    private static MediaItem Image(bool binned = false)
    {
        var image = new MediaItem
        {
            Name = "Sash window", MediaType = MediaType.Image, Url = "media/sash/sash-window.jpg", ParentId = Folder.Id,
            AltTag = "Timber sash window", Width = 1536, Height = 1024, FileSize = 274_432, Deleted = binned
        };
        image.Path = [Folder.Id, image.Id];
        return image;
    }

    private static IEnumerable<RenderedElement> Buttons(MediaPage page, string text) =>
        page.Renderer.Elements().Where(e => e.Name == "button" && e.Text.EndsWith(text, StringComparison.Ordinal));

    [Fact]
    public async Task R63_an_image_s_page_is_the_band_the_details_card_and_the_footer()
    {
        var image = Image();
        await using var page = await MediaPage.RenderAsync(Service(image), image.Id);
        var elements = page.Renderer.Elements();

        Assert.Empty(page.Renderer.Errors);
        // The band: the stored name as the page's h1 (for screen readers), Back named by the folder, the name box, the views
        Assert.Single(elements, e => e.Name == "h1" && e.Text == "Sash window");
        Assert.Single(elements, e => e.Name == "button" && e["aria-label"] == "Back to Hackney");
        Assert.Single(elements, e => e.Name == "input" && e["aria-label"] == "Name" && e["value"] == "Sash window");
        Assert.Single(Buttons(page, "Details"));
        Assert.Single(Buttons(page, "Info"));
        // Nothing is created under a file: no Create in the band (RV-40)
        Assert.DoesNotContain(elements, e => e.Name == "button" && e.Text.Contains("Create", StringComparison.Ordinal));
        // Details: the Image row (its focal point's help), Alt text, Requires authentication; Remove image in the bar
        Assert.Contains(elements, e => e.Name == "label" && e.Text == "Image");
        Assert.Contains(elements, e => e.Text.StartsWith("The focal point is the part that crops keep in view", StringComparison.Ordinal));
        Assert.Contains(elements, e => e.Name == "label" && e.Text == "Alt text");
        Assert.Contains(elements, e => e.Name == "label" && e.Text == "Requires authentication");
        Assert.Single(Buttons(page, "Remove image"));
        // The bar names the file, from its address
        Assert.Contains(elements, e => e.Name == "span" && e.Text == "sash-window.jpg");
        // The footer: Media, the folder, the item; Save
        Assert.Single(elements, e => e.Name == "a" && e["href"] == "/admin/media");
        Assert.Single(elements, e => e.Name == "a" && e["href"] == $"/admin/media/folder/{Folder.Id}");
        Assert.Single(elements, e => e.Name == "span" && e["class"] == "rz-label" && e.Text == "Sash window");
        Assert.Single(elements, e => e.Name == "button" && e["type"] == "submit");
    }

    [Fact]
    public async Task R63_a_file_shows_its_tile_and_Remove_file_and_no_alt_text()
    {
        var pdf = new MediaItem { Name = "Planning statement", MediaType = MediaType.Pdf, Url = "media/p/planning-statement.pdf" };
        await using var page = await MediaPage.RenderAsync(Service(pdf), pdf.Id);
        var elements = page.Renderer.Elements();

        Assert.Contains(elements, e => e.Name == "label" && e.Text == "File");
        Assert.Single(Buttons(page, "Remove file"));
        Assert.Contains(elements, e => e.Name == "span" && e.Text == "PDF");
        Assert.DoesNotContain(elements, e => e.Name == "label" && e.Text == "Alt text");
        // At the top level Back goes to the Media start
        Assert.Single(elements, e => e.Name == "button" && e["aria-label"] == "Back to Media");
    }

    [Fact]
    public async Task R63_a_folder_s_page_has_info_only_and_no_views()
    {
        var folder = new MediaItem { Name = "Hackney", MediaType = MediaType.Folder };
        folder.Path = [folder.Id];
        var asked = new List<GetMediaUsageParameters>();
        await using var page = await MediaPage.RenderAsync(Service(folder, usages: asked), folder.Id);
        var elements = page.Renderer.Elements();

        Assert.DoesNotContain(Buttons(page, "Details"), _ => true);
        // Info: no Links (a folder has no file), Referenced by of the folder itself, General with its type
        Assert.DoesNotContain(elements, e => e.Name == "h2" && e.Text == "Links");
        Assert.Contains(elements, e => e.Name == "h2" && e.Text == "Referenced by");
        Assert.Contains(elements, e => e.Name == "h2" && e.Text == "General");
        var usage = Assert.Single(asked);
        Assert.Equal([folder.Id], usage.MediaIds);
        Assert.False(usage.IncludeDescendants);
        Assert.Contains(elements, e => e.Text == "No page or member uses this item.");
        // Its page is where it is renamed: Back goes to the folder's own page, and Save is there
        Assert.Single(elements, e => e.Name == "button" && e["aria-label"] == "Back to Hackney");
        Assert.Single(elements, e => e.Name == "button" && e["type"] == "submit");
        Assert.Empty(page.Renderer.Errors);
    }

    [Fact]
    public async Task R63_info_lists_the_uses_ten_a_page_linking_only_what_the_user_may_open()
    {
        var image = Image();
        // Eleven pages, one in the bin, and a member; this user may open Content, not Users
        var uses = Enumerable.Range(1, 11)
            .Select(i => new MediaUsage(image.Id, MediaUsageSource.Content, Guid.NewGuid(), $"Page {i:00}", i == 3))
            .Append(new MediaUsage(image.Id, MediaUsageSource.User, Guid.NewGuid(), "Amara Okafor", false))
            .ToList();
        await using var page = await MediaPage.RenderAsync(Service(image, uses), image.Id,
            sections: [ZauberCMS.Core.Constants.Sections.ContentSection, ZauberCMS.Core.Constants.Sections.MediaSection]);

        await page.Renderer.RaiseAsync(Buttons(page, "Info").Single(), "onclick", new MouseEventArgs());
        var rows = page.Renderer.Elements().Where(e => e.Name == "li" && e.Attributes.ContainsKey("data-zauber-reference")).ToList();

        Assert.Equal(10, rows.Count);
        Assert.Contains(page.Renderer.Elements(), e => e.Name == "span" && e.Text == "1–10 of 12");
        var first = uses[0];
        Assert.Contains(page.Renderer.Elements(), e => e.Name == "a" && e["href"] == $"/admin/content/updatecontent/{first.ItemId}");
        // The binned page is tagged
        Assert.Single(page.Renderer.Elements(), e => e.Text == "In the recycle bin");

        // Page 2: the eleventh page and the member, whose name is no link for this user
        await page.Renderer.RaiseAsync(page.Renderer.Elements().Single(e => e.Name == "button" && e["aria-label"] == "Page 2"),
            "onclick", new MouseEventArgs());
        var member = uses[^1];
        Assert.Equal(2, page.Renderer.Elements().Count(e => e.Name == "li" && e.Attributes.ContainsKey("data-zauber-reference")));
        Assert.Single(page.Renderer.Elements(), e => e.Name == "span" && e.Text == "Amara Okafor");
        Assert.DoesNotContain(page.Renderer.Elements(), e => e.Name == "a" && e["href"]?.Contains(member.ItemId.ToString(), StringComparison.Ordinal) == true);
        Assert.Contains(page.Renderer.Elements(), e => e.Text == "Member");
        // General: the size as people read it and the image's dimensions (none for an SVG, whose size is 0 × 0)
        Assert.Contains(page.Renderer.Elements(), e => e.Name == "dd" && e.Text == "268 KB");
        Assert.Contains(page.Renderer.Elements(), e => e.Name == "dd" && e.Text == "1536 × 1024 px");
        Assert.Empty(page.Renderer.Errors);
    }

    [Fact]
    public async Task R63_an_svg_s_info_has_no_dimensions()
    {
        var svg = new MediaItem { Name = "Logo", MediaType = MediaType.Image, Url = "media/l/logo.svg", FileSize = 2048 };
        await using var page = await MediaPage.RenderAsync(Service(svg), svg.Id);

        // An SVG can't be cropped: its picture, no focal point
        Assert.DoesNotContain(page.Renderer.Elements(), e => e.Text.StartsWith("The focal point", StringComparison.Ordinal));
        Assert.Contains(page.Renderer.Elements(), e => e.Name == "img" && e["src"] == "/media/l/logo.svg");
        await page.Renderer.RaiseAsync(Buttons(page, "Info").Single(), "onclick", new MouseEventArgs());
        Assert.DoesNotContain(page.Renderer.Elements(), e => e.Name == "dt" && e.Text == "Dimensions");
        Assert.Contains(page.Renderer.Elements(), e => e.Name == "dt" && e.Text == "Size");
    }

    [Fact]
    public async Task R63_a_binned_image_shows_its_values_as_text_and_its_info_puts_status_first()
    {
        var image = Image(binned: true);
        await using var page = await MediaPage.RenderAsync(Service(image), image.Id);
        var elements = page.Renderer.Elements();

        // Back to Recycle bin; the values to read (guide §6.2), nothing to remove; no footer
        Assert.Single(elements, e => e.Name == "button" && e["aria-label"] == "Back to Recycle bin");
        Assert.Single(elements, e => e.Name == "input" && e["class"]?.Contains("zauber-ro", StringComparison.Ordinal) == true &&
                                     e["value"] == "Timber sash window" && e["readonly"] is not null);
        Assert.Single(elements, e => e.Name == "div" && e["class"] == "zauber-ro" && e.Text == "Off");
        Assert.Empty(Buttons(page, "Remove image"));
        Assert.DoesNotContain(elements, e => e.Name == "button" && e["type"] == "submit");

        await page.Renderer.RaiseAsync(Buttons(page, "Info").Single(), "onclick", new MouseEventArgs());
        var terms = page.Renderer.Elements().Where(e => e.Name == "dt").Select(e => e.Text).ToList();
        Assert.Equal("Status", terms[0]);
        Assert.Contains(page.Renderer.Elements(), e => e.Text == "In the recycle bin");
    }

    [Fact]
    public async Task R63_remove_image_shows_the_drop_zone_and_a_save_refused_for_no_file_marks_it_with_no_toast()
    {
        var image = Image();
        await using var page = await MediaPage.RenderAsync(Service(image, refuseSave: true), image.Id);

        await page.Renderer.RaiseAsync(Buttons(page, "Remove image").Single(), "onclick", new MouseEventArgs());
        var input = page.Renderer.Elements().Single(e => e.Name == "input" && e["type"] == "file");
        Assert.Equal("Choose a file", input["aria-label"]);

        await page.Renderer.RaiseAsync(page.Renderer.Elements().Single(e => e.Name == "form"), "onsubmit", EventArgs.Empty);

        // The summary, the zone's danger edge and its message; no toast (g05-f, guide §6.7)
        Assert.Contains(page.Renderer.Elements(), e => e.Name == "div" && e["class"] == "zauber-mfile-drop is-invalid");
        Assert.Contains(page.Renderer.Elements(), e => e.Text.Contains("Choose a file for this item.", StringComparison.Ordinal));
        Assert.Equal("true", page.Renderer.Elements().Single(e => e.Name == "input" && e["type"] == "file")["aria-invalid"]);
        Assert.Empty(page.Notifications.Messages);
        Assert.Empty(page.Renderer.Errors);
    }

    [Fact]
    public async Task R63_info_shows_the_item_as_stored_and_details_stay_drawn_while_it_shows()
    {
        var image = Image();
        // ZA-1273: every time Info is asked for its uses is counted, so a view that read them again each time fails
        var asked = new List<GetMediaUsageParameters>();
        await using var page = await MediaPage.RenderAsync(Service(image, usages: asked), image.Id);

        // Remove image (not saved), then Info: the link is the stored file's; Details is hidden, not gone, so its drop
        // zone's input (which a chosen file is read through) is still in the page
        await page.Renderer.RaiseAsync(Buttons(page, "Remove image").Single(), "onclick", new MouseEventArgs());
        await page.Renderer.RaiseAsync(Buttons(page, "Info").Single(), "onclick", new MouseEventArgs());

        Assert.Contains(page.Renderer.Elements(), e => e.Name == "h2" && e.Text == "Links");
        Assert.Contains(page.Renderer.Elements(), e => e.Name == "span" && e.Text == "/media/sash/sash-window.jpg");
        Assert.Single(page.Renderer.Elements(), e => e.Name == "input" && e["type"] == "file");
        Assert.Single(page.Renderer.Elements(), e => e.Name == "div" && e.Attributes.ContainsKey("hidden") &&
                                                     e["hidden"] != "False");

        // Back to Details: Info is kept, hidden, and asked for its uses once, also when it is shown again
        await page.Renderer.RaiseAsync(Buttons(page, "Details").Single(), "onclick", new MouseEventArgs());
        Assert.Contains(page.Renderer.Elements(), e => e.Name == "h2" && e.Text == "Links");
        await page.Renderer.RaiseAsync(Buttons(page, "Info").Single(), "onclick", new MouseEventArgs());
        Assert.Equal([image.Id], Assert.Single(asked).MediaIds);
        Assert.Empty(page.Renderer.Errors);
    }

    // ZA-1270: a save refused for a field of Details (here no file) while Info shows: Details shows, so the drop zone,
    // its danger edge and its message are seen and the focus can go to it, as the content page shows the tab of its
    // first field in error
    [Fact]
    public async Task ZA1270_a_save_refused_for_a_details_field_while_info_shows_shows_details()
    {
        var image = Image();
        await using var page = await MediaPage.RenderAsync(Service(image, refuseSave: true), image.Id);
        await page.Renderer.RaiseAsync(Buttons(page, "Remove image").Single(), "onclick", new MouseEventArgs());
        await page.Renderer.RaiseAsync(Buttons(page, "Info").Single(), "onclick", new MouseEventArgs());
        Assert.Equal("true", Buttons(page, "Info").Single()["aria-checked"]);

        await page.Renderer.RaiseAsync(page.Renderer.Elements().Single(e => e.Name == "form"), "onsubmit", EventArgs.Empty);

        Assert.Equal("true", Buttons(page, "Details").Single()["aria-checked"]);
        Assert.Contains(page.Renderer.Elements(), e => e.Name == "div" && e["class"] == "zauber-mfile-drop is-invalid");
        Assert.Empty(page.Notifications.Messages);
        Assert.Empty(page.Renderer.Errors);
    }

    // ZA-1273: the focal point moved on the item's own image is what the cropper shows after Info and back, and what
    // Save stores (11798142's "the cropper's value follows the focal point" had no test)
    [Fact]
    public async Task ZA1273_a_focal_point_moved_stays_through_info_and_is_saved()
    {
        var image = Image();
        var saved = new List<MediaItem>();
        var media = Fake<IMediaService>.Create((method, args) => method.Name switch
        {
            nameof(IMediaService.GetMediaAsync) => Task.FromResult<MediaItem?>(image),
            nameof(IMediaService.QueryMediaAsync) => Task.FromResult(new PaginatedList<MediaItem>
                { Items = [Folder], TotalItems = 1, TotalPages = 1 }),
            nameof(IMediaService.GetMediaUsageAsync) => Task.FromResult(new List<MediaUsage>()),
            nameof(IMediaService.SaveMediaAsync) => Save((SaveMediaParameters)args![0]!),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        });
        await using var page = await MediaPage.RenderAsync(media, image.Id);

        var cropper = page.Renderer.Components<ImageCropperProperty>().Single();
        var moved = new ImageCropperValue { Src = image.Url, FocalPoint = new ImageCropperFocalPoint { Left = 0.25m, Top = 0.75m } }.ToJson();
        await page.Renderer.Dispatcher.InvokeAsync(() => cropper.ValueChanged.InvokeAsync(moved));
        await page.Renderer.RaiseAsync(Buttons(page, "Info").Single(), "onclick", new MouseEventArgs());
        await page.Renderer.RaiseAsync(Buttons(page, "Details").Single(), "onclick", new MouseEventArgs());

        var shown = ImageCropperValue.Parse(page.Renderer.Components<ImageCropperProperty>().Single().Value).FocalPoint;
        Assert.Equal((0.25m, 0.75m), (shown!.Left, shown.Top));
        await page.Renderer.RaiseAsync(page.Renderer.Elements().Single(e => e.Name == "form"), "onsubmit", EventArgs.Empty);
        var point = Assert.Single(saved).GetFocalPoint();
        Assert.Equal((0.25m, 0.75m), (point!.Left, point.Top));
        Assert.Empty(page.Renderer.Errors);

        Task<HandlerResult<MediaItem>> Save(SaveMediaParameters parameters)
        {
            saved.Add(parameters.MediaToSave!);
            return Task.FromResult(new HandlerResult<MediaItem> { Success = true, Entity = parameters.MediaToSave });
        }
    }

    [Fact]
    public async Task R63_a_binned_image_with_no_file_shows_its_tile_not_a_broken_picture()
    {
        var image = Image(binned: true);
        image.Url = string.Empty;
        await using var page = await MediaPage.RenderAsync(Service(image), image.Id);

        Assert.DoesNotContain(page.Renderer.Elements(), e => e.Name == "img");
        Assert.DoesNotContain(page.Renderer.Elements(), e => e.Name == "input" && e["type"] == "file");
        Assert.Contains(page.Renderer.Elements(), e => e.Name == "span" && e.Text == "Image");
    }

    [Theory]
    [InlineData(100, false)]
    [InlineData(101, true)]
    public async Task R63_referenced_by_says_only_the_first_hundred_are_shown_when_there_are_more(int count, bool more)
    {
        var image = Image();
        var uses = Enumerable.Range(1, count)
            .Select(i => new MediaUsage(image.Id, MediaUsageSource.Content, Guid.NewGuid(), $"Page {i:000}", false)).ToList();
        var asked = new List<GetMediaUsageParameters>();
        await using var page = await MediaPage.RenderAsync(Service(image, uses, asked), image.Id);

        await page.Renderer.RaiseAsync(Buttons(page, "Info").Single(), "onclick", new MouseEventArgs());

        Assert.Equal(101, Assert.Single(asked).Max);
        Assert.Equal(more, page.Renderer.Elements().Any(e => e.Text == "The first 100 are shown."));
        Assert.Contains(page.Renderer.Elements(), e => e.Name == "span" && e.Text == "1–10 of 100");
    }

    [Fact]
    public void R63_Back_goes_to_the_item_s_folder_the_start_a_folder_s_own_page_or_the_bin()
    {
        var folder = new MediaItem { Name = "Hackney", MediaType = MediaType.Folder };
        var inFolder = new MediaItem { MediaType = MediaType.Image, ParentId = folder.Id };
        var atTop = new MediaItem { MediaType = MediaType.Image };
        var binned = new MediaItem { MediaType = MediaType.Image, ParentId = folder.Id, Deleted = true };

        Assert.Equal(($"/admin/media/folder/{folder.Id}", "Hackney"), UpdateMediaForm.BackTo(inFolder, [folder], "Media", "Recycle bin"));
        Assert.Equal(("/admin/media", "Media"), UpdateMediaForm.BackTo(atTop, [], "Media", "Recycle bin"));
        Assert.Equal(($"/admin/media/folder/{folder.Id}", "Hackney"), UpdateMediaForm.BackTo(folder, [], "Media", "Recycle bin"));
        Assert.Equal(("/admin/media/recyclebin", "Recycle bin"), UpdateMediaForm.BackTo(binned, [folder], "Media", "Recycle bin"));
    }

    [Fact]
    public void R63_the_workspace_is_a_form_whose_footer_Save_submits_it_with_no_Cancel()
    {
        var source = EditorPanelFixesTests.Source("Admin/MediaSection/Dialogs/UpdateMediaForm.razor");

        // Enter in a box saves, as the footer's Save does (ZP-231); a page has no Cancel
        Assert.Contains("<form class=\"zauber-ws\" @onsubmit=\"Save\" @onsubmit:preventDefault>", source, StringComparison.Ordinal);
        Assert.Contains("<AdminFooterActions SaveSubmitsForm=\"true\"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("Cancel=", source, StringComparison.Ordinal);
        Assert.DoesNotContain("ButtonType.Submit", source, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task R64_the_old_create_folder_addresses_open_the_panel_over_the_folder_or_the_start(bool inFolder)
    {
        var parent = Folder.Id;
        await using var provider = AdminRenderer.CreateServices(services =>
        {
            services.AddSingleton<NavigationManager, EditorAndMediaFixesTests.RecordingNavigationManager>();
            // The folder is looked up first (ZA-1271)
            services.AddRadzenComponents();
            services.AddSingleton(Service(Folder));
        });
        await using var renderer = new InteractiveRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        await renderer.RenderAsync<CreateMediaFolder>(inFolder
            ? new Dictionary<string, object?> { [nameof(CreateMediaFolder.ParentId)] = parent }
            : null);

        var navigation = (EditorAndMediaFixesTests.RecordingNavigationManager)provider.GetRequiredService<NavigationManager>();
        Assert.Equal(inFolder
            ? $"https://localhost/admin/media/folder/{parent}?panel=createfolder"
            : "https://localhost/admin/media?panel=createfolder", navigation.Requested);
        Assert.True(navigation.Replaced);
        Assert.Empty(renderer.Errors);
    }

    // ZA-1271: an old Create folder address whose parent is a file, a folder in the recycle bin or not stored opened that
    // item's page with no panel and no reason; it says why and goes to the Media start, as the create form refused it
    [Theory]
    [InlineData("file", "Media can only go into a folder")]
    [InlineData("binned", "The folder is in the recycle bin: restore it first")]
    [InlineData("missing", "Media item not found")]
    public async Task ZA1271_an_old_create_folder_address_under_no_live_folder_says_why_and_goes_to_the_start(string parent,
        string toast)
    {
        var item = parent switch
        {
            "file" => new MediaItem { Name = "contract.pdf", MediaType = MediaType.Pdf, Url = "media/c/contract.pdf" },
            "binned" => new MediaItem { Name = "Old", MediaType = MediaType.Folder, Deleted = true },
            _ => null
        };
        await using var provider = AdminRenderer.CreateServices(services =>
        {
            services.AddSingleton<NavigationManager, EditorAndMediaFixesTests.RecordingNavigationManager>();
            services.AddRadzenComponents();
            services.AddSingleton(Fake<IMediaService>.Create((method, _) => method.Name == nameof(IMediaService.GetMediaAsync)
                ? Task.FromResult(item)
                : throw new InvalidOperationException($"{method.Name} was not expected")));
        });
        await using var renderer = new InteractiveRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        await renderer.RenderAsync<CreateMediaFolder>(new Dictionary<string, object?>
            { [nameof(CreateMediaFolder.ParentId)] = item?.Id ?? Guid.NewGuid() });

        var navigation = (EditorAndMediaFixesTests.RecordingNavigationManager)provider.GetRequiredService<NavigationManager>();
        Assert.Equal("https://localhost/admin/media", navigation.Requested);
        Assert.True(navigation.Replaced);
        Assert.Contains(provider.GetRequiredService<NotificationService>().Messages, m => m.Summary == toast);
        Assert.Empty(renderer.Errors);
    }

    // ------------------------------------------------------------------------------------------------------------

    // The media service of a test: the item (and its folder), the uses Info asks for, and Save (refused for no file)
    private static IMediaService Service(MediaItem item, List<MediaUsage>? uses = null, List<GetMediaUsageParameters>? usages = null,
        bool refuseSave = false)
    {
        return Fake<IMediaService>.Create((method, args) => method.Name switch
        {
            nameof(IMediaService.GetMediaAsync) => Task.FromResult<MediaItem?>(item),
            nameof(IMediaService.QueryMediaAsync) => Task.FromResult(new PaginatedList<MediaItem>
                { Items = [Folder], TotalItems = 1, TotalPages = 1 }),
            nameof(IMediaService.GetMediaUsageAsync) => Usages((GetMediaUsageParameters)args![0]!),
            nameof(IMediaService.SaveMediaAsync) when refuseSave => Refuse(),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        });

        Task<List<MediaUsage>> Usages(GetMediaUsageParameters parameters)
        {
            usages?.Add(parameters);
            return Task.FromResult(uses ?? []);
        }

        static Task<HandlerResult<MediaItem>> Refuse()
        {
            var result = new HandlerResult<MediaItem>();
            result.AddMessage("Choose a file for this item.", ResultMessageType.Error, nameof(SaveMediaParameters.FileToSave));
            return Task.FromResult(result);
        }
    }

    /// <summary>The media item's page in a renderer a test can click in.</summary>
    private sealed class MediaPage : IAsyncDisposable
    {
        private readonly ServiceProvider _provider;

        private MediaPage(ServiceProvider provider)
        {
            _provider = provider;
            Renderer = new InteractiveRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        }

        public InteractiveRenderer Renderer { get; }
        public NotificationService Notifications => _provider.GetRequiredService<NotificationService>();

        public static async Task<MediaPage> RenderAsync(IMediaService media, Guid mediaId, string[]? sections = null)
        {
            var page = new MediaPage(AdminRenderer.CreateServices(services =>
            {
                AdminRenderer.AddActionsMenuServices(services);
                services.AddSingleton<ValidateService<MediaItem>>();
                services.AddSingleton<IImageUrlGenerator, ImageResizeUrlGenerator>();
                services.AddOptions();
                services.AddSingleton(media);
                services.AddSingleton<IJSRuntime, ModuleJs>();
                services.AddSingleton<NavigationManager, EditorAndMediaFixesTests.RecordingNavigationManager>();
                services.AddSingleton<IUnsavedChangesPrompt>(new UnsavedChangesTests.FakePrompt(false, false));
                var open = sections ?? [ZauberCMS.Core.Constants.Sections.MediaSection];
                services.AddSingleton(Fake<IBackOfficeAccessService>.Create((method, args) => method.Name switch
                {
                    nameof(IBackOfficeAccessService.CanOpenSectionAsync) => Task.FromResult(open.Contains((string)args![1]!)),
                    _ => throw new InvalidOperationException($"{method.Name} was not expected")
                }));
            }));
            await page.Renderer.RenderAsync<UpdateMediaForm>(new Dictionary<string, object?> { [nameof(UpdateMediaForm.MediaId)] = mediaId });
            return page;
        }

        public async ValueTask DisposeAsync()
        {
            await Renderer.DisposeAsync();
            await _provider.DisposeAsync();
        }
    }

    /// <summary>The browser's scripts: an import gives a module whose calls do nothing.</summary>
    private sealed class ModuleJs : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => Result<TValue>();

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
            Result<TValue>();

        private static ValueTask<TValue> Result<TValue>() =>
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
