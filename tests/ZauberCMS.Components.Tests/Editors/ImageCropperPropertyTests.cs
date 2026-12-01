using System.Globalization;
using System.Text.RegularExpressions;
using Blazored.Modal.Services;
using ImageResize.Core.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.Admin;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Settings;
using ZauberCMS.Components.Shared;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Media.Services;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Shared.Models;
using MediaItem = ZauberCMS.Core.Media.Models.Media;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// ZP-020 (Roadmap D244): the Image Cropper shows the image with its focal point, a card per crop with the area the
/// site will show, and fields that say what they are (D150–D153), with CSS numbers written the invariant way in any
/// admin language; its settings screen lists the crops with named fields.
/// </summary>
public class ImageCropperPropertyTests
{
    private static readonly MediaItem Photo = new()
    {
        Id = Guid.NewGuid(), Name = "Harbour", Url = "media/p/harbour.jpg", MediaType = MediaType.Image, Width = 400,
        Height = 200
    };

    private const string Settings =
        """{"Crops":[{"Alias":"square","Width":200,"Height":200},{"Alias":"banner","Width":800,"Height":200}]}""";

    private static string Value(decimal focalLeft) => string.Create(CultureInfo.InvariantCulture,
        $$$"""{"mediaId":"{{{Photo.Id}}}","src":"media/old/harbour.jpg","focalPoint":{"left":{{{focalLeft}}},"top":0.5},"crops":[{"alias":"banner","width":800,"height":200,"coordinates":{"x1":0,"y1":0.25,"x2":0,"y2":0.25}}]}""");

    [Fact]
    public async Task D244_the_image_its_focal_point_and_the_crops_are_shown_and_named()
    {
        var html = await RenderInHostAsync(Value(0.3m), Photo);

        // The media item's address now, shown through the crop step (which turns it as its EXIF says)
        Assert.Contains("src=\"media/p/harbour.jpg?rmode=crop&amp;width=1600\"", html);
        Assert.DoesNotContain("media/old/harbour.jpg", html);
        Assert.Contains(">Harbour</span>", html);

        var focal = TagWith(html, "aria-label=\"Focal point\"");
        Assert.StartsWith("<button type=\"button\"", focal);
        Assert.Contains("style=\"--zc-cropper-focal-x: 30%; --zc-cropper-focal-y: 50%\"", focal);
        var help = Regex.Match(focal, "aria-describedby=\"(?<id>[^\"]+)\"").Groups["id"].Value;
        Assert.Contains($"id=\"{help}\"", html);
        Assert.Contains("role=\"status\"", html);

        // A card per crop of the settings, in their order: "square" follows the focal point, "banner" has its area
        var cards = Regex.Matches(html, "<button type=\"button\" class=\"zauber-plain-button zauber-cropper-crop[^>]*>")
            .Select(m => m.Value).ToList();
        Assert.Equal(2, cards.Count);
        Assert.All(cards, c => Assert.Contains("aria-pressed=\"false\"", c));
        Assert.True(html.IndexOf(">square</span>", StringComparison.Ordinal) < html.IndexOf(">banner</span>", StringComparison.Ordinal));
        // The renderer encodes the multiplication sign
        Assert.Contains("200 &#xD7; 200 px", html);
        Assert.Contains("Follows the focal point", html);
        Assert.Contains("Area chosen by hand", html);
        // The square of a 2:1 image round 30%: half the width from 5%, shown filling its card
        Assert.Contains("style=\"--zc-cropper-preview-x: -10%; --zc-cropper-preview-y: 0%; --zc-cropper-preview-width: 200%; --zc-cropper-preview-height: 100%\"", html);
        Assert.Contains("style=\"--zc-cropper-crop-ratio: 200/200\"", html);

        AssertEveryFieldIsNamed(html);
    }

    [Fact]
    public async Task D244_the_styles_are_written_the_invariant_way_in_any_admin_language()
    {
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            var html = await RenderInHostAsync(Value(0.255m), Photo);

            Assert.Contains("style=\"--zc-cropper-focal-x: 25.5%; --zc-cropper-focal-y: 50%\"", html);
            Assert.DoesNotContain("25,5%", html);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Fact]
    public async Task D244_with_no_image_it_offers_to_choose_one()
    {
        var html = await RenderInHostAsync(string.Empty, null);

        Assert.Contains("No image chosen.", html);
        Assert.Contains("Choose image", html);
        Assert.DoesNotContain("zauber-cropper-stage", html);
    }

    [Fact]
    public async Task D244_an_image_no_longer_in_the_library_is_said_so()
    {
        var html = await RenderInHostAsync(Value(0.5m), null);

        Assert.Contains("The image is no longer in the media library", html);
        // The stored address still shows what it was, to change or remove
        Assert.Contains("media/old/harbour.jpg", html);
    }

    [Fact]
    public async Task D244_the_settings_list_each_crop_with_named_fields()
    {
        var html = await AdminRenderer.RenderAsync<ImageCropperPropertySettings>(AddScreenServices,
            new Dictionary<string, object?> { [nameof(ImageCropperPropertySettings.SettingsModel)] = Settings });

        Assert.Contains("aria-label=\"Width (px) of square\"", html);
        Assert.Contains("aria-label=\"Height (px) of banner\"", html);
        Assert.Contains("aria-label=\"Remove banner\"", html);
        Assert.Contains("value=\"square\"", html);
        Assert.Contains("Add crop", html);
        AssertEveryFieldIsNamed(html);
        // The panel's summary is there from the start, a live region for a refused save (Roadmap D232)
        Assert.Contains("class=\"zauber-form-errors-empty\" role=\"alert\"", html);
        // A removed crop's focus goes to the next crop's Remove, else Add crop (D216)
        Assert.Contains("data-zauber-list", html);
        Assert.Equal(2, Regex.Count(html, "data-zauber-remove=\"crop\""));
        Assert.Contains("data-zauber-list-add=\"crop\"", html);
    }

    [Fact]
    public void D232_a_refused_crop_has_each_message_under_its_own_field()
    {
        var settings = new ImageCropperSettings
        {
            Crops =
            [
                new ImageCropDefinition { Alias = "square", Width = 200, Height = 200 },
                new ImageCropDefinition { Alias = " ", Width = 200, Height = 200 },
                new ImageCropDefinition { Alias = "SQUARE", Width = 5, Height = 9000 }
            ]
        };
        var bounds = new ImageResizeOptions.BoundsOptions { MinWidth = 16, MaxWidth = 4000, MinHeight = 16, MaxHeight = 4000 };
        var validation = new FormValidation();

        Assert.False(ImageCropDefinitionsEditor.Validate(settings.Crops, bounds, Text, validation));

        // The first crop is valid; the second has no alias; the third repeats the first's alias (case ignored), and
        // its width and height are outside the resizer's bounds, each said under its own box
        Assert.Empty(validation.MessagesFor("Crops[0].Alias"));
        Assert.Equal(["Enter an alias for the crop"], validation.MessagesFor("Crops[1].Alias"));
        Assert.Equal(["Two crops are called SQUARE: give each its own alias."], validation.MessagesFor("Crops[2].Alias"));
        Assert.Equal(["The width must be 16 to 4000 pixels"], validation.MessagesFor("Crops[2].Width"));
        Assert.Equal(["The height must be 16 to 4000 pixels"], validation.MessagesFor("Crops[2].Height"));
        Assert.Equal(4, validation.InvalidFieldCount(
            Enumerable.Range(0, 3).SelectMany(i => CropFields.Select(field => ImageCropDefinitionsEditor.CropField(i, field)))));

        var valid = new FormValidation();
        Assert.True(ImageCropDefinitionsEditor.Validate(
            [new ImageCropDefinition { Alias = "square", Width = 200, Height = 200 }], bounds, Text, valid));
        Assert.False(valid.HasErrors);
    }

    private static async Task<string> RenderInHostAsync(string value, MediaItem? media)
    {
        var caught = new List<Exception>();
        var html = await AdminRenderer.RenderAsync<DynamicContentProperty>(services =>
        {
            AddScreenServices(services);
            services.AddSingleton(Fake<IMediaService>.Create((method, args) => method.Name switch
            {
                nameof(IMediaService.QueryMediaAsync) => Task.FromResult(new PaginatedList<MediaItem>
                {
                    Items = media != null && ((QueryMediaParameters)args![0]!).Ids.Contains(media.Id) ? [media] : []
                }),
                _ => throw new InvalidOperationException($"{method.Name} was not expected")
            }));
        }, new Dictionary<string, object?>
        {
            [nameof(DynamicContentProperty.ComponentType)] = typeof(ImageCropperProperty),
            [nameof(DynamicContentProperty.PropertyName)] = "Hero image",
            [nameof(DynamicContentProperty.Settings)] = Settings,
            [nameof(DynamicContentProperty.Value)] = value
        }, caught);

        Assert.Empty(caught);
        Assert.Contains("<div role=\"group\" aria-label=\"Hero image\">", html);
        return html;
    }

    private static readonly string[] CropFields =
        [nameof(ImageCropDefinition.Alias), nameof(ImageCropDefinition.Width), nameof(ImageCropDefinition.Height)];

    // ZauberCMS's English text, as the settings pass their L (Roadmap D90)
    private static readonly ServiceProvider TextServices = CreateTextServices();
    private static IStringLocalizer<ZauberText> Text => TextServices.GetRequiredService<IStringLocalizer<ZauberText>>();

    private static ServiceProvider CreateTextServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        AdminRenderer.AddImportedServices(services);
        return services.BuildServiceProvider();
    }

    private static void AddScreenServices(IServiceCollection services)
    {
        services.AddRadzenComponents();
        services.AddSingleton<ExtensionManager>();
        services.AddSingleton<IImageUrlGenerator, ImageResizeUrlGenerator>();
        services.AddSingleton(Fake<IModalService>.Create((method, _) =>
            throw new InvalidOperationException($"{method.Name} was not expected")));
    }

    // Every input is named: by a label for its id, or its own aria-label; every label names one element
    private static void AssertEveryFieldIsNamed(string html)
    {
        var ids = Regex.Matches(html, " id=\"(?<id>[^\"]+)\"").Select(m => m.Groups["id"].Value).ToList();
        var labelled = Regex.Matches(html, "<label [^>]*for=\"(?<for>[^\"]+)\"").Select(m => m.Groups["for"].Value).ToList();
        Assert.All(labelled, target => Assert.Equal(1, ids.Count(id => id == target)));
        foreach (Match input in Regex.Matches(html, "<input [^>]*>"))
        {
            if (input.Value.Contains("type=\"hidden\"", StringComparison.Ordinal))
            {
                continue;
            }

            var id = Regex.Match(input.Value, " id=\"(?<id>[^\"]+)\"").Groups["id"].Value;
            Assert.True(input.Value.Contains("aria-label=\"", StringComparison.Ordinal) || labelled.Contains(id),
                $"An input has no name: {input.Value}");
        }
    }

    private static string TagWith(string html, string text)
    {
        var match = Regex.Match(html, "<[a-z]+ [^>]*" + Regex.Escape(text) + "[^>]*>");
        Assert.True(match.Success, $"No element with {text}");
        return match.Value;
    }
}
