using System.Globalization;
using AngleSharp.Dom;
using Blazored.Modal;
using Blazored.Modal.Services;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Components.Trees;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Media.Services;
using ZauberCMS.Core.Shared.Models;
using MediaItem = ZauberCMS.Core.Media.Models.Media;
using MediaType = ZauberCMS.Core.Media.Models.MediaType;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>The media the R3.17 E05 and E06 tests pick, and the services the editors are given.</summary>
internal static class MediaFixture
{
    public static readonly MediaItem Folder = new() { Name = "Hackney", MediaType = MediaType.Folder };

    public static readonly MediaItem Kitchen = new()
    {
        Name = "kitchen-extension.jpg", Url = "/media/k/kitchen-extension.jpg", MediaType = MediaType.Image, Width = 1536,
        Height = 1024, FileSize = 412 * 1024, ParentId = Folder.Id
    };

    public static readonly MediaItem Planning = new()
    {
        Name = "planning-statement.pdf", Url = "/media/p/planning-statement.pdf", MediaType = MediaType.Pdf,
        FileSize = 1258291, ParentId = Folder.Id
    };

    public static readonly MediaItem Street = new()
    {
        Name = "street-front-dusk.jpg", Url = "/media/s/street-front-dusk.jpg", MediaType = MediaType.Image, Width = 1600,
        Height = 1000, FileSize = 300 * 1024
    };

    private static readonly MediaItem[] Library = [Folder, Kitchen, Planning, Street];

    /// <summary>A context with the media library, the site's writer of image addresses and the media tree's services.</summary>
    public static AdminTestContext Context()
    {
        var context = new AdminTestContext();
        AdminRenderer.AddActionsMenuServices(context.Services);
        context.Services.AddSingleton(Fake<ZauberCMS.Core.Sections.Interfaces.IBackOfficeAccessService>.Create((method, _) => method.Name switch
        {
            nameof(ZauberCMS.Core.Sections.Interfaces.IBackOfficeAccessService.CanOpenSectionAsync) => Task.FromResult(true),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));
        context.Services.AddSingleton<IImageUrlGenerator, ImageResizeUrlGenerator>();
        context.Services.AddSingleton(Fake<IMediaService>.Create((method, args) => method.Name switch
        {
            nameof(IMediaService.QueryMediaAsync) => Task.FromResult(Query((QueryMediaParameters)args![0]!)),
            nameof(IMediaService.GetMediaAsync) => Task.FromResult(Library.FirstOrDefault(m => m.Id == ((GetMediaParameters)args![0]!).Id)),
            nameof(IMediaService.GetMediaTreeLevelAsync) => Task.FromResult(((MediaTreeLevelParameters)args![0]!).ParentId == null
                ? new TreeLevel<MediaItem> { Items = [Folder], TotalItems = 1, IdsWithChildren = [Folder.Id] }
                : new TreeLevel<MediaItem> { Items = [Kitchen, Planning], TotalItems = 2 }),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));
        return context;
    }

    // By ids (the picks), else by the where clause (the picker panel's folder and its search)
    private static PaginatedList<MediaItem> Query(QueryMediaParameters parameters)
    {
        var items = parameters.Ids.Count != 0
            ? Library.Where(m => parameters.Ids.Contains(m.Id)).ToList()
            : Library.AsQueryable().Where(parameters.WhereClause ?? (_ => true)).ToList();
        return new PaginatedList<MediaItem> { Items = items, TotalItems = items.Count, PageIndex = 1, TotalPages = 1 };
    }

    public static string Ids(params MediaItem[] media) => System.Text.Json.JsonSerializer.Serialize(media.Select(m => m.Id));

    // A button's text without what is hidden from screen readers (the icon's ligature)
    public static string Name(IElement button) => string.Concat(button.ChildNodes
        .Where(n => n is not IElement e || e.GetAttribute("aria-hidden") != "true")
        .Select(n => n.TextContent)).Trim();

    // What a screen reader says of an element: its text without anything aria-hidden, at any depth (a state button's
    // faces it is not showing)
    public static string SpokenName(IElement element) => System.Text.RegularExpressions.Regex.Replace(
        string.Concat(Spoken(element)), @"\s+", " ").Trim();

    private static IEnumerable<string> Spoken(INode node) => node switch
    {
        IElement e when e.GetAttribute("aria-hidden") == "true" => [],
        IElement e => e.ChildNodes.SelectMany(Spoken),
        _ => [node.TextContent]
    };

    /// <summary>Runs <paramref name="test"/> in British English, the culture the meta lines are written in here.</summary>
    public static void InEnglish(Action test)
    {
        var (culture, ui) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-GB");
        try
        {
            test();
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (culture, ui);
        }
    }
}

/// <summary>
/// R3.17, E05 (mock-up editors/e05-a): the media picker's picks as the one picked-item card (RV-33): an image's
/// thumbnail through the site's writer of image addresses, a file's icon, the meta line "1536 × 1024 · JPG · 412 KB",
/// the pick's crops first, then Move up, Move down, Open and Remove; Add as the dashed placeholder, Replace for a picker
/// of one, disabled with its reason at the maximum, its danger edge in error; read-only the cards to read only.
/// </summary>
public class MediaPickerPropertyVisualStateTests
{
    private const string Crops = """{"MaxAllowed":6,"Crops":[{"Alias":"gallery","Width":1200,"Height":800}]}""";

    [Fact]
    public void Default_shows_each_pick_as_a_card_with_its_thumbnail_or_icon_meta_and_actions() => MediaFixture.InEnglish(() =>
    {
        using var context = MediaFixture.Context();
        var kitchen = MediaFixture.Kitchen.Name!;
        var planning = MediaFixture.Planning.Name!;
        var cut = new EditorHost("Gallery").Render<MediaPickerProperty>(context,
            MediaFixture.Ids(MediaFixture.Kitchen, MediaFixture.Planning), Crops);

        Assert.NotNull(cut.Find(".zauber-editor-states"));
        var cards = cut.FindAll(".zauber-picked");
        Assert.Equal(2, cards.Count);
        Assert.Equal(kitchen, cards[0].QuerySelector(".zauber-picked-name")!.TextContent);
        Assert.Equal("1536 × 1024 · JPG · 412 KB", cards[0].QuerySelector(".zauber-picked-meta")!.TextContent);
        Assert.Equal("PDF · 1.2 MB", cards[1].QuerySelector(".zauber-picked-meta")!.TextContent);

        // The image's thumbnail, twice the card's 96 × 64 and cut to fill it; the PDF's type icon
        Assert.Equal("/media/k/kitchen-extension.jpg?rmode=crop&width=192&height=128",
            cards[0].QuerySelector("img.zauber-picked-thumb")!.GetAttribute("src"));
        Assert.Null(cards[1].QuerySelector("img"));
        Assert.Equal("picture_as_pdf", cards[1].QuerySelector(".zauber-picked-icon")!.TextContent.Trim());
        Assert.NotNull(cards[0].QuerySelector(".zauber-picked-handle"));

        // The crops first, on the image only; then Move up, Move down, Open and Remove, each named with the item
        Assert.Equal([$"Focal point and crops of {kitchen}", $"Move {kitchen} up", $"Move {kitchen} down", $"Open {kitchen}", $"Remove {kitchen}"],
            cards[0].QuerySelectorAll(".zauber-picked-actions button").Select(b => b.GetAttribute("aria-label")));
        Assert.Equal([$"Move {planning} up", $"Move {planning} down", $"Open {planning}", $"Remove {planning}"],
            cards[1].QuerySelectorAll(".zauber-picked-actions button").Select(b => b.GetAttribute("aria-label")));

        var add = cut.Find("button.zauber-picker-add");
        Assert.Equal("Add media", MediaFixture.Name(add));
        Assert.False(add.HasAttribute("disabled"));
        Assert.Empty(cut.FindAll(".zauber-editor-hint"));
    });

    [Fact]
    public void At_the_maximum_Add_is_disabled_and_says_why()
    {
        using var context = MediaFixture.Context();
        var cut = new EditorHost("Gallery").Render<MediaPickerProperty>(context,
            MediaFixture.Ids(MediaFixture.Kitchen, MediaFixture.Planning), """{"MaxAllowed":2}""");

        var add = cut.Find("button.zauber-picker-add");
        Assert.True(add.HasAttribute("disabled"));
        var hint = cut.Find(".zauber-editor-hint");
        Assert.Equal("You can pick up to 2 items: remove one to pick another.", hint.TextContent);
        Assert.Contains(hint.Id!, add.GetAttribute("aria-describedby")!.Split(' '));
    }

    [Fact]
    public void A_picker_of_one_has_Replace_and_nothing_to_reorder()
    {
        using var context = MediaFixture.Context();
        var kitchen = MediaFixture.Kitchen.Name!;
        var cut = new EditorHost("Hero image").Render<MediaPickerProperty>(context, MediaFixture.Ids(MediaFixture.Kitchen),
            """{"MaxAllowed":1,"Crops":[{"Alias":"hero","Width":1920,"Height":800}]}""");

        Assert.Empty(cut.FindAll(".zauber-picked-handle"));
        Assert.Equal([$"Focal point and crops of {kitchen}", $"Open {kitchen}", $"Remove {kitchen}"],
            cut.FindAll(".zauber-picked-actions button").Select(b => b.GetAttribute("aria-label")));
        var replace = cut.Find("button.zauber-picker-add");
        Assert.Equal("Replace media", MediaFixture.Name(replace));
        Assert.False(replace.HasAttribute("disabled"));
    }

    [Fact]
    public void Error_draws_the_danger_edge_on_Add_and_it_is_described_by_the_message()
    {
        using var context = MediaFixture.Context();
        var host = new EditorHost("Gallery");
        host.Refuse("Gallery is required");
        var cut = host.Render<MediaPickerProperty>(context, string.Empty, Crops);

        Assert.Empty(cut.FindAll(".zauber-picked"));
        var add = cut.Find("button.zauber-picker-add");
        Assert.Contains("is-invalid", add.ClassList);
        Assert.Equal(cut.Find(".zauber-field-message").Id, add.GetAttribute("aria-describedby"));
        // The editor draws its own error: the group's line beside it is dropped (zauber-editor-states)
        Assert.NotNull(cut.Find("[data-zauber-invalid=\"true\"] > .zauber-editor-states"));
    }

    [Fact]
    public void Read_only_shows_the_cards_to_read_with_no_drag_crops_remove_or_Add()
    {
        using var context = MediaFixture.Context();
        var cut = new EditorHost("Gallery").Render<MediaPickerProperty>(context,
            MediaFixture.Ids(MediaFixture.Kitchen, MediaFixture.Planning), Crops, readOnly: true);

        var cards = cut.FindAll(".zauber-picked");
        Assert.Equal(2, cards.Count);
        Assert.All(cards, card => Assert.Contains("zauber-card-ro", card.ClassList));
        Assert.Empty(cut.FindAll("button"));
        Assert.Empty(cut.FindAll(".zauber-picked-handle"));
        Assert.NotNull(cards[0].QuerySelector("img.zauber-picked-thumb"));
    }

    // ZA-853: a media item already picked, clicked again in the panel, was added a second time. R6.6: the grid panel opens
    // with the picks chosen and gives back the set chosen, which replaces them in its order (a pick is a set, as
    // Umbraco's picker keeps it); its subtitle names the property's maximum
    [Fact]
    public async Task ZA853_a_media_item_picked_again_is_not_added_twice()
    {
        using var context = MediaFixture.Context();
        var panel = new RecordingPanels();
        var values = new List<string>();
        var cut = context.Render<CascadingValue<IModalService>>(p => p
            .Add(c => c.Value, panel.Service)
            .Add(c => c.ChildContent, (RenderFragment)(builder =>
            {
                builder.OpenComponent<MediaPickerProperty>(0);
                builder.AddComponentParameter(1, nameof(MediaPickerProperty.Value), MediaFixture.Ids(MediaFixture.Kitchen));
                builder.AddComponentParameter(2, nameof(MediaPickerProperty.Settings), """{"MaxAllowed":3}""");
                builder.AddComponentParameter(3, nameof(MediaPickerProperty.ValueChanged),
                    EventCallback.Factory.Create<string>(this, values.Add));
                builder.CloseComponent();
            })));

        cut.Find("button.zauber-picker-add").Click();
        var (title, options, parameters) = Assert.Single(panel.Opened);
        Assert.Equal("Choose media", title);
        Assert.Equal("image", options.Icon);
        Assert.Equal("up to 3", options.Subtitle);
        Assert.Equal([MediaFixture.Kitchen.Id], parameters.Get<List<MediaItem>>(nameof(MediaTreeWithUpload.Chosen)).Select(m => m.Id));
        Assert.Equal(3, parameters.Get<int>(nameof(MediaTreeWithUpload.MaxAllowed)));

        await cut.InvokeAsync(() => panel.Complete(0, ModalResult.Ok(new List<MediaItem> { MediaFixture.Kitchen, MediaFixture.Planning })));
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll(".zauber-picked").Count));
        Assert.Equal(MediaFixture.Ids(MediaFixture.Kitchen, MediaFixture.Planning), Assert.Single(values));

        // Cancelled, nothing changes
        cut.Find("button.zauber-picker-add").Click();
        await cut.InvokeAsync(() => panel.Complete(1, ModalResult.Cancel()));
        Assert.Single(values);
        Assert.Equal(2, cut.FindAll(".zauber-picked").Count);
    }

    /// <summary>The modal service as the picker uses it: each side panel opened, and how many were closed.</summary>
    internal sealed class RecordingPanels
    {
        private readonly List<TaskCompletionSource<ModalResult>> _results = [];

        public List<(string Title, ModalOptions Options, ModalParameters Parameters)> Opened { get; } = [];
        public int Closed { get; private set; }

        /// <summary>Ends the <paramref name="index"/>th panel opened with <paramref name="result"/>, as its Choose or Cancel would.</summary>
        public void Complete(int index, ModalResult result) => _results[index].TrySetResult(result);

        public IModalService Service => Fake<IModalService>.Create((method, args) =>
        {
            if (method.Name != nameof(IModalService.Show) || args is not [string title, ModalParameters parameters, ModalOptions options])
            {
                throw new InvalidOperationException($"{method.Name} was not expected");
            }

            Opened.Add((title, options, parameters));
            var result = new TaskCompletionSource<ModalResult>(TaskCreationOptions.RunContinuationsAsynchronously);
            _results.Add(result);
            return Fake<IModalReference>.Create((call, _) =>
            {
                switch (call.Name)
                {
                    case nameof(IModalReference.Close):
                        Closed++;
                        return null;
                    case "get_" + nameof(IModalReference.Result):
                        return result.Task;
                    default:
                        throw new InvalidOperationException($"{call.Name} was not expected");
                }
            });
        });
    }
}

/// <summary>
/// R3.17, E06 (mock-ups editors/e06-a, e06-b): the Image Cropper inline in the row, its crops beside the image; Centre
/// the focal point once it has moved; a crop being edited; no image (the dashed Choose image, its danger edge in
/// error); read-only; the image no longer in the library (the warning, the stored address, no stage or crops).
/// </summary>
public class ImageCropperPropertyVisualStateTests
{
    private const string Settings =
        """{"Crops":[{"Alias":"card","Width":640,"Height":400},{"Alias":"hero","Width":1920,"Height":800},{"Alias":"square","Width":600,"Height":600}]}""";

    private static string Value(decimal left, decimal top, Guid? mediaId = null) => string.Create(CultureInfo.InvariantCulture,
        $$$"""{"mediaId":"{{{mediaId ?? MediaFixture.Street.Id}}}","src":"/media/old/street-front-dusk.jpg","focalPoint":{"left":{{{left}}},"top":{{{top}}}},"crops":[{"alias":"hero","width":1920,"height":800,"coordinates":{"x1":0.08,"y1":0.24,"x2":0.08,"y2":0.41}}]}""");

    private static string[] Buttons<T>(IRenderedComponent<T> cut) where T : IComponent =>
        cut.FindAll("button").Select(MediaFixture.Name).ToArray();

    [Fact]
    public void Default_shows_the_image_with_its_focal_point_and_the_crops_beside_it()
    {
        using var context = MediaFixture.Context();
        var cut = new EditorHost("Hero image").Render<ImageCropperProperty>(context, Value(0.62m, 0.4m), Settings);

        Assert.NotNull(cut.Find(".zauber-cropper.zauber-editor-states"));
        Assert.Equal("street-front-dusk.jpg", cut.Find(".zauber-cropper-name").TextContent);
        Assert.Contains("Change image", Buttons(cut));
        Assert.Contains("Remove image", Buttons(cut));

        // The image and its focal point in the first column, the crops in the second (zauber-cropper-layout has-crops)
        var layout = cut.Find(".zauber-cropper-layout.has-crops");
        Assert.Equal(2, layout.Children.Length);
        Assert.NotNull(layout.Children[0].QuerySelector(".zauber-cropper-stage button.zauber-cropper-focal[aria-label='Focal point']"));
        var side = layout.Children[1];
        Assert.Equal("Crops", side.QuerySelector(".zauber-cropper-heading")!.TextContent);
        var cards = side.QuerySelectorAll("button.zauber-cropper-crop");
        Assert.Equal(["card", "hero", "square"], cards.Select(c => c.QuerySelector(".zauber-cropper-crop-alias")!.TextContent));
        Assert.All(cards, c => Assert.Equal("false", c.GetAttribute("aria-pressed")));
        Assert.Contains("Area chosen by hand", cards[1].TextContent);
        Assert.Contains("Follows the focal point", cards[0].TextContent);

        // The focal point off the centre: Centre the focal point is there
        Assert.Contains("Centre the focal point", Buttons(cut));
        Assert.Equal(2, cut.FindAll(".zauber-num").Count);
    }

    [Fact]
    public void Centre_the_focal_point_is_there_only_once_it_has_moved()
    {
        using var context = MediaFixture.Context();
        var cut = new EditorHost("Hero image").Render<ImageCropperProperty>(context, Value(0.5m, 0.5m), Settings);

        Assert.DoesNotContain("Centre the focal point", Buttons(cut));
        Assert.Empty(cut.FindAll("button[disabled]"));
    }

    [Fact]
    public void Editing_a_crop_shows_its_area_its_numbers_and_Done()
    {
        using var context = MediaFixture.Context();
        var cut = new EditorHost("Hero image").Render<ImageCropperProperty>(context, Value(0.62m, 0.4m), Settings);

        // A crop chosen by hand: its area, "Crop hero", three numbers, Follow the focal point and Done (primary)
        cut.FindAll("button.zauber-cropper-crop")[1].Click();
        Assert.Equal("true", cut.FindAll("button.zauber-cropper-crop")[1].GetAttribute("aria-pressed"));
        Assert.NotNull(cut.Find(".zauber-cropper-box button.zauber-cropper-move[aria-label='Crop area for hero']"));
        Assert.Equal("Crop hero", cut.Find(".zauber-cropper-heading.is-editing").TextContent);
        Assert.Equal(3, cut.FindAll(".zauber-num").Count);
        Assert.Contains("Follow the focal point", Buttons(cut));
        var done = cut.FindAll("button").Single(b => MediaFixture.Name(b) == "Done");
        Assert.Contains("rz-primary", done.ClassList);

        // A crop that follows the focal point has nothing to reset
        cut.FindAll("button.zauber-cropper-crop")[0].Click();
        Assert.Equal("Crop card", cut.Find(".zauber-cropper-heading.is-editing").TextContent);
        Assert.DoesNotContain("Follow the focal point", Buttons(cut));
    }

    [Fact]
    public void Error_with_no_image_draws_the_danger_edge_on_Choose_image()
    {
        using var context = MediaFixture.Context();
        var host = new EditorHost("Hero image");
        host.Refuse("Hero image is required");
        var cut = host.Render<ImageCropperProperty>(context, string.Empty, Settings);

        var hint = cut.Find(".zauber-cropper-empty .zauber-editor-hint");
        Assert.Equal("No image chosen.", hint.TextContent);
        var choose = cut.Find("button.zauber-picker-add");
        Assert.Equal("Choose image", MediaFixture.Name(choose));
        Assert.Contains("is-invalid", choose.ClassList);
        Assert.Equal([cut.Find(".zauber-field-message").Id, hint.Id],
            choose.GetAttribute("aria-describedby")!.Split(' '));
        Assert.Empty(cut.FindAll(".zauber-cropper-stage"));
        Assert.NotNull(cut.Find("[data-zauber-invalid=\"true\"] > .zauber-editor-states"));
    }

    [Fact]
    public void Read_only_shows_the_image_its_focal_point_and_the_crops_with_nothing_to_press()
    {
        using var context = MediaFixture.Context();
        var cut = new EditorHost("Hero image").Render<ImageCropperProperty>(context, Value(0.62m, 0.4m), Settings, readOnly: true);

        Assert.Equal("street-front-dusk.jpg", cut.Find(".zauber-cropper-name").TextContent);
        Assert.Equal("readonly", cut.Find(".zauber-cropper-stage").GetAttribute("data-mode"));
        Assert.Equal("true", cut.Find("span.zauber-cropper-focal").GetAttribute("aria-hidden"));
        // Only the crop cards, and they cannot be chosen; no help, no numbers
        var buttons = cut.FindAll("button");
        Assert.Equal(3, buttons.Count);
        Assert.All(buttons, b => Assert.True(b.HasAttribute("disabled")));
        Assert.Empty(cut.FindAll(".zauber-cropper-help"));
        Assert.Empty(cut.FindAll("input"));
    }

    [Fact]
    public void An_image_no_longer_in_the_library_shows_the_warning_and_the_address_and_no_stage_or_crops()
    {
        using var context = MediaFixture.Context();
        var cut = new EditorHost("Hero image").Render<ImageCropperProperty>(context, Value(0.62m, 0.4m, Guid.NewGuid()), Settings);

        var alert = cut.Find(".zauber-alert.zauber-alert-warning.zauber-alert-sm");
        Assert.Equal("The image is no longer in the media library: it was deleted or is in the recycle bin.",
            alert.QuerySelector(".zauber-alert-text")!.TextContent);
        var name = cut.Find(".zauber-cropper-name");
        Assert.Equal("/media/old/street-front-dusk.jpg", name.TextContent);
        Assert.Equal("/media/old/street-front-dusk.jpg", name.GetAttribute("title"));
        // Change image and Remove image, each described by the warning; a tile where the image was
        var buttons = cut.FindAll("button");
        Assert.Equal(["Change image", "Remove image"], buttons.Select(MediaFixture.Name));
        Assert.All(buttons, b => Assert.Equal(alert.Id, b.GetAttribute("aria-describedby")));
        Assert.Equal("true", cut.Find(".zauber-cropper-missing").GetAttribute("aria-hidden"));
        Assert.Empty(cut.FindAll(".zauber-cropper-stage"));
        Assert.Empty(cut.FindAll("img"));
        Assert.Empty(cut.FindAll(".zauber-cropper-crop"));
    }

    [Fact]
    public void An_image_no_longer_in_the_library_read_only_shows_the_warning_and_the_address_only()
    {
        using var context = MediaFixture.Context();
        var cut = new EditorHost("Hero image").Render<ImageCropperProperty>(context, Value(0.62m, 0.4m, Guid.NewGuid()), Settings,
            readOnly: true);

        Assert.NotNull(cut.Find(".zauber-alert-warning"));
        Assert.Equal("/media/old/street-front-dusk.jpg", cut.Find(".zauber-cropper-name").TextContent);
        Assert.Empty(cut.FindAll("button"));
        Assert.NotNull(cut.Find(".zauber-cropper-missing"));
    }
}

/// <summary>
/// R6.6, E05 (mock-ups editors/e05-b, e05-d, e05-f, e05-h; RV-41): the media picker's panel, Umbraco's grid: the Media and
/// Upload tabs, the cards (a folder's opens it, a file's is chosen), the footer's count, Cancel and Choose.
/// </summary>
public class MediaTreeWithUploadVisualStateTests
{
    private static IRenderedComponent<MediaTreeWithUpload> Render(BunitContext context, int? max = 6,
        List<MediaType>? types = null, List<MediaItem>? chosen = null) =>
        context.Render<MediaTreeWithUpload>(p =>
        {
            p.Add(c => c.MaxAllowed, max);
            p.Add(c => c.AllowedMediaTypes, types);
            p.Add(c => c.Chosen, chosen ?? []);
        });

    // A card by the item it shows
    private static IElement Card<T>(IRenderedComponent<T> cut, MediaItem item) where T : IComponent =>
        cut.Find($"[data-zauber-media-item='{item.Id:D}']");

    private static async Task OpenHackneyAsync<T>(IRenderedComponent<T> cut) where T : IComponent
    {
        await cut.InvokeAsync(() => Card(cut, MediaFixture.Folder).Click());
        cut.WaitForAssertion(() => Assert.Equal("Hackney", cut.Find(".zauber-media-path [aria-current]").TextContent.Trim()));
    }

    [Fact]
    public void The_panel_has_the_Media_and_Upload_tabs_the_cards_and_Cancel_and_Choose()
    {
        using var context = MediaFixture.Context();
        var cut = Render(context, chosen: [MediaFixture.Kitchen]);

        Assert.Equal(["Media", "Upload"], cut.FindAll("[role=tab]").Select(t => t.TextContent.Trim()));
        var panel = cut.Find(".zauber-media-picker[role=tabpanel]");
        Assert.Equal(panel.GetAttribute("aria-labelledby"), cut.FindAll("[role=tab]")[0].Id);
        // At the top level: the folder's card opens it; it is no toggle. ZA-1275: it is named by what it shows ("Hackney
        // Folder"), not "Open Hackney", which left the shown "Folder" out of its name (WCAG 2.5.3, axe
        // label-content-name-mismatch)
        var folder = Card(cut, MediaFixture.Folder);
        Assert.Null(folder.GetAttribute("aria-label"));
        Assert.Equal("Hackney Folder", MediaFixture.SpokenName(folder));
        Assert.Null(folder.GetAttribute("aria-pressed"));
        Assert.Equal("Media", cut.Find(".zauber-media-path [aria-current]").TextContent.Trim());
        Assert.Equal(["Cancel", "Choose"], cut.FindAll(".zauber-footer-actions button").Select(MediaFixture.SpokenName));
        Assert.Equal("1 of 6 chosen", cut.Find(".zauber-picker-count").TextContent.Trim());
    }

    [Fact]
    public async Task A_folder_card_opens_the_folder_and_a_file_card_is_chosen_and_unchosen()
    {
        using var context = MediaFixture.Context();
        var cut = Render(context);

        await OpenHackneyAsync(cut);
        Assert.Equal("false", Card(cut, MediaFixture.Kitchen).GetAttribute("aria-pressed"));

        Card(cut, MediaFixture.Kitchen).Click();
        Assert.Equal("true", Card(cut, MediaFixture.Kitchen).GetAttribute("aria-pressed"));
        Assert.Equal("1 of 6 chosen", cut.Find(".zauber-picker-count").TextContent.Trim());
        Card(cut, MediaFixture.Kitchen).Click();
        Assert.Equal("false", Card(cut, MediaFixture.Kitchen).GetAttribute("aria-pressed"));
        Assert.Equal("0 of 6 chosen", cut.Find(".zauber-picker-count").TextContent.Trim());
    }

    // e05-f: at the maximum the files not chosen are greyed out (aria-disabled), with the line saying why
    [Fact]
    public async Task At_the_maximum_the_files_not_chosen_are_greyed_out_and_the_line_says_why()
    {
        using var context = MediaFixture.Context();
        var cut = Render(context, max: 2, chosen: [MediaFixture.Kitchen, MediaFixture.Street]);

        await OpenHackneyAsync(cut);
        Assert.Equal("true", Card(cut, MediaFixture.Planning).GetAttribute("aria-disabled"));
        Assert.Null(Card(cut, MediaFixture.Kitchen).GetAttribute("aria-disabled"));
        Assert.Contains("You can pick up to 2 items: remove one to pick another.", cut.Find(".zauber-picker-status").TextContent);

        Card(cut, MediaFixture.Planning).Click();
        Assert.Equal("false", Card(cut, MediaFixture.Planning).GetAttribute("aria-pressed"));
    }

    // e05-h: a picker of one, images only: a PDF is greyed out with the line, a click moves the choice, no count
    [Fact]
    public async Task A_picker_of_one_moves_its_choice_and_greys_out_types_it_does_not_take()
    {
        using var context = MediaFixture.Context();
        var cut = Render(context, max: 1, types: [MediaType.Image], chosen: [MediaFixture.Street]);

        await OpenHackneyAsync(cut);
        Assert.Equal("true", Card(cut, MediaFixture.Planning).GetAttribute("aria-disabled"));
        Assert.Contains("Greyed-out files are of a type that can't be chosen here.", cut.Find(".zauber-picker-status").TextContent);
        Assert.Empty(cut.FindAll(".zauber-picker-count"));

        Card(cut, MediaFixture.Kitchen).Click();
        Assert.Equal("true", Card(cut, MediaFixture.Kitchen).GetAttribute("aria-pressed"));
    }

    // ZA-993, RV-276: a folder opens on a click; it is chosen only by its corner checkbox, which shows only when the
    // property allows folders
    [Fact]
    public void ZA993_a_folder_is_chosen_only_by_its_checkbox_when_the_property_allows_folders()
    {
        using var context = MediaFixture.Context();
        var any = Render(context);
        Assert.Empty(any.FindAll(".zauber-mcard-choose"));

        var folders = Render(context, types: [MediaType.Folder, MediaType.Image]);
        var box = folders.Find(".zauber-mcard-choose input[type=checkbox]");
        Assert.Equal("Choose Hackney", box.GetAttribute("aria-label"));
        folders.Find(".zauber-mcard-choose .rz-chkbox-box").Click();
        Assert.Equal("1 of 6 chosen", folders.Find(".zauber-picker-count").TextContent.Trim());
    }

    // ZA-1261: a property whose Allowed media types is Folder alone takes folders only. Every file is greyed out with
    // the line and can't be chosen; before, Folder alone left no file type, which was read as "any file"
    [Fact]
    public async Task ZA1261_a_property_that_takes_folders_only_greys_out_every_file()
    {
        using var context = MediaFixture.Context();
        var cut = Render(context, types: [MediaType.Folder]);

        Assert.Single(cut.FindAll(".zauber-mcard-choose"));
        await OpenHackneyAsync(cut);
        foreach (var file in new[] { MediaFixture.Kitchen, MediaFixture.Planning })
        {
            Assert.Equal("true", Card(cut, file).GetAttribute("aria-disabled"));
            Card(cut, file).Click();
            Assert.Equal("false", Card(cut, file).GetAttribute("aria-pressed"));
        }

        Assert.Contains("Greyed-out files are of a type that can't be chosen here.", cut.Find(".zauber-picker-status").TextContent);
        Assert.Equal("0 of 6 chosen", cut.Find(".zauber-picker-count").TextContent.Trim());
    }

    // ZA-854: the Upload tab uploads into the folder open on the Media tab
    [Fact]
    public async Task ZA854_the_upload_tab_uploads_into_the_folder_open_on_the_media_tab()
    {
        using var context = MediaFixture.Context();
        context.Services.AddSingleton<ZauberCMS.Core.Providers.ProviderService>();
        var cut = Render(context);

        await OpenHackneyAsync(cut);
        cut.FindAll("[role=tab]")[1].Click();
        var upload = cut.FindComponent<MultipleMediaUpload>();
        Assert.Equal(MediaFixture.Folder.Id, upload.Instance.ParentId);
        // The upload is the Upload tab's panel, its footer the picker's (e05-d)
        Assert.Equal(cut.FindAll("[role=tab]")[1].Id, cut.Find(".zauber-upload[role=tabpanel]").GetAttribute("aria-labelledby"));
        Assert.Equal("Hackney", MediaFixture.Name(cut.Find(".zauber-upload-where")));
        Assert.Equal(["Cancel", "Choose"], cut.FindAll(".zauber-footer-actions button").Select(MediaFixture.SpokenName));
    }
}

/// <summary>R6.2: the upload's folder (ZA-1090).</summary>
public class MultipleMediaUploadFolderTests
{
    private static readonly MediaItem Studio = new() { Name = "Studio", MediaType = MediaType.Folder };

    // ZA-1090: Select folder's choice was undone by the next render of the page round the upload (the media picker's
    // panel, re-drawn as its count changed): the same ParentId given again counted as a new folder, so the files went
    // to the folder given, not the one chosen
    [Fact]
    public async Task ZA1090_select_folder_s_choice_stays_when_the_page_round_it_renders_again()
    {
        using var context = MediaFixture.Context();
        context.Services.AddSingleton<ZauberCMS.Core.Providers.ProviderService>();
        var panel = new MediaPickerPropertyVisualStateTests.RecordingPanels();
        RenderFragment Upload(int round) => builder =>
        {
            builder.OpenComponent<MultipleMediaUpload>(0);
            builder.AddComponentParameter(1, nameof(MultipleMediaUpload.ParentId), (Guid?)MediaFixture.Folder.Id);
            builder.AddComponentParameter(2, nameof(MultipleMediaUpload.EnableFolderSelection), true);
            builder.AddComponentParameter(3, "data-round", round);
            builder.CloseComponent();
        };
        var cut = context.Render<CascadingValue<IModalService>>(p => p
            .Add(c => c.Value, panel.Service)
            .Add(c => c.ChildContent, Upload(0)));
        cut.WaitForAssertion(() => Assert.Equal("Hackney", MediaFixture.Name(cut.Find(".zauber-upload-where"))));

        cut.FindAll("button").First(b => MediaFixture.SpokenName(b) == "Select folder").Click();
        var chosen = Assert.Single(panel.Opened).Parameters.Get<EventCallback<object>>(nameof(MediaTree.ValueChanged));
        await cut.InvokeAsync(() => chosen.InvokeAsync(Studio));
        Assert.Equal("Studio", MediaFixture.Name(cut.Find(".zauber-upload-where")));

        // The page round it renders again with the same folder given
        cut.Render(p => p.Add(c => c.Value, panel.Service).Add(c => c.ChildContent, Upload(1)));
        Assert.Equal("Studio", MediaFixture.Name(cut.Find(".zauber-upload-where")));
    }
}
