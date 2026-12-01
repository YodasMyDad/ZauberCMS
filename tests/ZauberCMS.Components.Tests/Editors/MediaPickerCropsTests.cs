using System.Text.RegularExpressions;
using Blazored.Modal.Services;
using Microsoft.Extensions.DependencyInjection;
using Radzen;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Settings;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Media.Services;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Shared.Models;
using MediaItem = ZauberCMS.Core.Media.Models.Media;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// ZP-080 (Roadmap D252, D253): a Media Picker whose settings give picks crops or a focal point shows a named button by
/// each picked image that opens them; one without shows none; the cropper used for a pick or a media item keeps the
/// image fixed, shows the media item's focal point while the pick has none, and can leave the focal point out; the
/// picker's settings name their new fields; thumbnails go through the site's writer of image addresses (D255).
/// </summary>
public class MediaPickerCropsTests
{
    private static readonly MediaItem Photo = new()
    {
        Id = Guid.NewGuid(), Name = "Harbour", Url = "media/p/harbour.jpg", MediaType = MediaType.Image, Width = 400,
        Height = 200
    };

    private static readonly MediaItem Pdf = new()
        { Id = Guid.NewGuid(), Name = "Price list", Url = "media/q/prices.pdf", MediaType = MediaType.Pdf };

    private const string CropSettings =
        """{"MaxAllowed":3,"EnableLocalFocalPoint":true,"Crops":[{"Alias":"banner","Width":800,"Height":200}]}""";

    [Fact]
    public async Task D253_each_picked_image_has_a_named_button_for_its_crops_when_the_settings_give_crops()
    {
        var html = await RenderPickerAsync(CropSettings);

        var button = Assert.Single(Regex.Matches(html, "<button [^>]*aria-label=\"Focal point and crops of [^\"]*\"[^>]*>"));
        Assert.Contains("Focal point and crops of Harbour", button.Value);
        Assert.Contains("title=\"Focal point and crops of Harbour\"", button.Value);
        // The thumbnail through the site's writer of image addresses
        Assert.Contains("src=\"media/p/harbour.jpg?width=27&amp;height=27\"", html);
    }

    [Theory]
    [InlineData("")]
    [InlineData("""{"MaxAllowed":3}""")]
    public async Task D253_a_picker_whose_settings_give_no_crops_shows_no_crops_button(string settings)
    {
        var html = await RenderPickerAsync(settings);

        Assert.DoesNotContain("Focal point and crops of", html);
        Assert.Contains("Remove Harbour", html);
    }

    [Fact]
    public async Task D252_the_cropper_for_a_given_image_cannot_change_it_and_shows_the_inherited_focal_point()
    {
        var html = await RenderCropperAsync(new Dictionary<string, object?>
        {
            [nameof(ImageCropperProperty.FixedImage)] = true,
            [nameof(ImageCropperProperty.InheritedFocalPoint)] = new ImageCropperFocalPoint { Left = 0.2m, Top = 0.4m }
        });

        Assert.DoesNotContain("Change image", html);
        Assert.DoesNotContain("Remove image", html);
        Assert.Contains("style=\"--zc-cropper-focal-x: 20%; --zc-cropper-focal-y: 40%\"", html);
        // Nothing of its own to reset yet
        var reset = Regex.Match(html, "<button[^>]*>(?:(?!<button).)*?Use the media item&#x27;s focal point", RegexOptions.Singleline);
        Assert.True(reset.Success, html[Math.Max(0, html.IndexOf("Reset", StringComparison.Ordinal) - 400)..]);
        Assert.Contains("disabled", reset.Value[..reset.Value.IndexOf('>', StringComparison.Ordinal)], StringComparison.Ordinal);
    }

    [Fact]
    public async Task D253_the_cropper_without_a_focal_point_offers_only_the_crops()
    {
        var html = await RenderCropperAsync(new Dictionary<string, object?>
        {
            [nameof(ImageCropperProperty.FixedImage)] = true,
            [nameof(ImageCropperProperty.AllowFocalPoint)] = false
        });

        Assert.DoesNotContain("aria-label=\"Focal point\"", html);
        Assert.DoesNotContain("Centre the focal point", html);
        Assert.DoesNotContain("media item&#x27;s focal point", html);
        Assert.Contains("Choose a crop below to set the area of the image it shows.", html);
        Assert.Contains("zauber-cropper-crop", html);
    }

    [Fact]
    public async Task D253_the_pickers_settings_name_the_focal_point_switch_and_each_crops_fields()
    {
        var html = await AdminRenderer.RenderAsync<MediaPickerPropertySettings>(AddScreenServices,
            new Dictionary<string, object?> { [nameof(MediaPickerPropertySettings.SettingsModel)] = CropSettings });

        Assert.Contains("Focal point per item", html);
        Assert.Matches("<label [^>]*for=\"mediaPickerSettingsLocalFocalPoint\"", html);
        Assert.Contains("aria-label=\"Width (px) of banner\"", html);
        Assert.Contains("name=\"mediaPickerSettingsCropAlias0\"", html);
        Assert.Contains("Add crop", html);
    }

    private static async Task<string> RenderPickerAsync(string settings)
    {
        var caught = new List<Exception>();
        var html = await AdminRenderer.RenderAsync<MediaPickerProperty>(services =>
        {
            AddScreenServices(services);
            services.AddSingleton(MediaService());
        }, new Dictionary<string, object?>
        {
            [nameof(MediaPickerProperty.Settings)] = settings,
            [nameof(MediaPickerProperty.Value)] = $"[\"{Photo.Id}\",\"{Pdf.Id}\"]"
        }, caught);

        Assert.Empty(caught);
        return html;
    }

    private static async Task<string> RenderCropperAsync(Dictionary<string, object?> parameters)
    {
        parameters[nameof(ImageCropperProperty.Value)] = $$"""{"mediaId":"{{Photo.Id}}","src":"{{Photo.Url}}"}""";
        parameters[nameof(ImageCropperProperty.Settings)] = """{"Crops":[{"Alias":"banner","Width":800,"Height":200}]}""";
        var caught = new List<Exception>();
        var html = await AdminRenderer.RenderAsync<ImageCropperProperty>(services =>
        {
            AddScreenServices(services);
            services.AddSingleton(MediaService());
        }, parameters, caught);

        Assert.Empty(caught);
        return html;
    }

    private static IMediaService MediaService() => Fake<IMediaService>.Create((method, args) => method.Name switch
    {
        nameof(IMediaService.QueryMediaAsync) => Task.FromResult(new PaginatedList<MediaItem>
        {
            Items = new[] { Photo, Pdf }.Where(m => ((QueryMediaParameters)args![0]!).Ids.Contains(m.Id)).ToList()
        }),
        _ => throw new InvalidOperationException($"{method.Name} was not expected")
    });

    private static void AddScreenServices(IServiceCollection services)
    {
        services.AddRadzenComponents();
        services.AddSingleton<ExtensionManager>();
        services.AddSingleton<IImageUrlGenerator, ImageResizeUrlGenerator>();
        services.AddSingleton(Fake<IModalService>.Create((method, _) =>
            throw new InvalidOperationException($"{method.Name} was not expected")));
    }
}
