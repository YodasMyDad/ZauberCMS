using System.Globalization;
using System.Reflection;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Shared.Models;
using ContentItem = ZauberCMS.Core.Content.Models.Content;
using MediaItem = ZauberCMS.Core.Media.Models.Media;

namespace ZauberCMS.Core.Tests.Media;

/// <summary>
/// ZP-020 (Roadmap D241, D243): the Image Cropper's value is read safely whatever is stored, keeps Umbraco's shape,
/// takes its crops from the property's settings, and writes crop addresses the crop step serves.
/// </summary>
public class ImageCropperValueTests
{
    private const string Umbraco =
        """{"src":"media/a/photo.jpg","focalPoint":{"left":0.3,"top":0.6},"crops":[{"alias":"banner","width":1200,"height":400,"coordinates":{"x1":0.1,"y1":0.2,"x2":0.05,"y2":0.3}},{"alias":"thumb","width":200,"height":200}]}""";

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{not json")]
    [InlineData("{\"crops\":42}")]
    [InlineData("[]")]
    public void D241_an_empty_or_unreadable_value_is_no_image(string? stored)
    {
        var value = ImageCropperValue.Parse(stored);

        Assert.False(value.HasImage);
        Assert.Null(value.MediaId);
        Assert.Empty(value.Crops);
        Assert.Equal(string.Empty, value.ToJson());
    }

    [Fact]
    public void D241_a_value_in_Umbracos_shape_is_read()
    {
        var value = ImageCropperValue.Parse(Umbraco);

        Assert.Equal("media/a/photo.jpg", value.Src);
        Assert.Equal(0.3m, value.FocalPoint!.Left);
        Assert.Equal(0.6m, value.FocalPoint.Top);
        Assert.Equal(["banner", "thumb"], value.Crops.Select(c => c.Alias));
        var banner = value.GetCrop("BANNER")!;
        Assert.Equal((1200, 400), (banner.Width, banner.Height));
        Assert.Equal((0.1m, 0.2m, 0.05m, 0.3m), (banner.Coordinates!.X1, banner.Coordinates.Y1, banner.Coordinates.X2, banner.Coordinates.Y2));
        Assert.Null(value.GetCrop("thumb")!.Coordinates);
    }

    [Fact]
    public void D241_the_value_is_written_back_in_the_same_shape_with_the_media_id()
    {
        var mediaId = Guid.NewGuid();
        var value = ImageCropperValue.Parse(Umbraco);
        value.MediaId = mediaId;

        var json = value.ToJson();
        var again = ImageCropperValue.Parse(json);

        Assert.Contains($"\"mediaId\":\"{mediaId}\"", json);
        Assert.Contains("\"focalPoint\":{\"left\":0.3,\"top\":0.6}", json);
        Assert.Contains("\"coordinates\":{\"x1\":0.1,\"y1\":0.2,\"x2\":0.05,\"y2\":0.3}", json);
        // A crop that follows the focal point has no coordinates written
        Assert.Contains("{\"alias\":\"thumb\",\"width\":200,\"height\":200}", json);
        Assert.Equal(mediaId, again.MediaId);
        Assert.Equal(value.Src, again.Src);
        Assert.Equal(2, again.Crops.Count);
    }

    [Fact]
    public void D241_a_media_pickers_value_is_that_image_with_no_crops()
    {
        var id = Guid.NewGuid();

        Assert.Equal(id, ImageCropperValue.Parse($"[\"{id}\"]").MediaId);
        Assert.Equal(id, ImageCropperValue.Parse(id.ToString()).MediaId);
        Assert.Empty(ImageCropperValue.Parse(id.ToString()).Crops);
    }

    [Fact]
    public void D241_a_plain_address_is_the_image_as_Umbraco_reads_one()
    {
        var value = ImageCropperValue.Parse("media/old/upload.png");

        Assert.Equal("media/old/upload.png", value.Src);
        Assert.Null(value.MediaId);
    }

    [Theory]
    [InlineData("""{"src":"a.jpg","focalPoint":{"left":1.5,"top":0.5}}""")]
    [InlineData("""{"src":"a.jpg","focalPoint":{"left":0.5,"top":-0.1}}""")]
    public void D241_a_focal_point_outside_the_image_is_the_centre(string stored)
    {
        var value = ImageCropperValue.Parse(stored);

        Assert.Null(value.FocalPoint);
        Assert.False(value.HasFocalPoint());
    }

    [Theory]
    [InlineData(0.6, 0, 0.5, 0)]
    [InlineData(0, 0.5, 0, 0.5)]
    [InlineData(-0.1, 0, 0, 0)]
    [InlineData(0, 0, 1.2, 0)]
    public void D241_coordinates_that_leave_no_area_are_dropped(double x1, double y1, double x2, double y2)
    {
        var stored = string.Create(CultureInfo.InvariantCulture,
            $$$"""{"src":"a.jpg","crops":[{"alias":"c","width":10,"height":10,"coordinates":{"x1":{{{x1}}},"y1":{{{y1}}},"x2":{{{x2}}},"y2":{{{y2}}}}}]}""");

        Assert.Null(ImageCropperValue.Parse(stored).Crops.Single().Coordinates);
    }

    [Fact]
    public void D241_the_settings_give_the_crops_and_keep_an_area_chosen_by_hand()
    {
        var value = ImageCropperValue.Parse(Umbraco).ApplySettings(new ImageCropperSettings
        {
            Crops =
            [
                new ImageCropDefinition { Alias = "square", Width = 300, Height = 300 },
                new ImageCropDefinition { Alias = "Banner", Width = 1500, Height = 500 },
                new ImageCropDefinition { Alias = "banner", Width = 1, Height = 1 },
                new ImageCropDefinition { Alias = " ", Width = 1, Height = 1 }
            ]
        });

        // The settings' order and sizes; "thumb" is no longer defined; a repeated or blank alias is left out
        Assert.Equal(["square", "Banner"], value.Crops.Select(c => c.Alias));
        var banner = value.GetCrop("banner")!;
        Assert.Equal((1500, 500), (banner.Width, banner.Height));
        Assert.Equal(0.1m, banner.Coordinates!.X1);
        Assert.Null(value.GetCrop("square")!.Coordinates);
    }

    [Fact]
    public void D243_a_crop_without_an_area_is_cut_round_the_focal_point()
    {
        var value = ImageCropperValue.Parse(Umbraco);

        Assert.Equal("media/a/photo.jpg?rxy=0.3,0.6&rmode=crop&width=200&height=200", value.GetCropUrl("thumb"));
    }

    [Fact]
    public void D243_a_crop_with_an_area_chosen_by_hand_is_cut_to_it()
    {
        var value = ImageCropperValue.Parse(Umbraco);

        Assert.Equal("media/a/photo.jpg?cc=0.1,0.2,0.05,0.3&rmode=crop&width=1200&height=400&quality=80",
            value.GetCropUrl("banner", quality: 80));
    }

    [Fact]
    public void D243_the_centre_writes_no_focal_point_and_any_size_can_be_asked_for()
    {
        var value = ImageCropperValue.Parse("""{"src":"media/a/photo.jpg?v=2","focalPoint":{"left":0.5,"top":0.5}}""");

        Assert.Equal("media/a/photo.jpg?v=2&rmode=crop&width=640&height=360", value.GetCropUrl(640, 360));
        Assert.Null(value.GetCropUrl("missing"));
        Assert.Null(new ImageCropperValue().GetCropUrl(10, 10));
    }

    [Fact]
    public void D243_crop_addresses_are_written_the_invariant_way_in_any_culture()
    {
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            Assert.Equal("media/a/photo.jpg?rxy=0.3,0.6&rmode=crop&width=200&height=200",
                ImageCropperValue.Parse(Umbraco).GetCropUrl("thumb"));
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Fact]
    public void D243_a_site_writes_crop_addresses_with_its_own_generator()
    {
        var value = ImageCropperValue.Parse(Umbraco);

        var url = value.GetCropUrl("banner", new CdnUrlGenerator());

        Assert.Equal("https://cdn.example/media/a/photo.jpg?fit=crop&w=1200&h=400&rect=0.1", url);
    }

    [Fact]
    public void D243_a_media_items_image_is_cut_from_its_centre()
    {
        var media = new MediaItem { Url = "media/b/logo.png" };

        Assert.Equal("media/b/logo.png?rmode=crop&width=100&height=50", media.GetCropUrl(100, 50));
        Assert.Null(new MediaItem().GetCropUrl(100, 50));
    }

    [Theory]
    // A wide image and a square crop: the full height, half the width, round the focal point and stopped by the edge
    [InlineData(2000, 1000, 0.5, 0.25, 0.5)]
    [InlineData(2000, 1000, 0.9, 0.5, 0.5)]
    [InlineData(2000, 1000, 0.1, 0, 0.5)]
    public void D242_the_area_of_a_crop_round_the_focal_point_stays_in_the_image(int width, int height, double focalLeft,
        double expectedLeft, double expectedWidth)
    {
        var value = new ImageCropperValue
        {
            Src = "a.jpg",
            FocalPoint = new ImageCropperFocalPoint { Left = (decimal)focalLeft, Top = 0.5m }
        };

        var area = value.GetCropArea(new ImageCropperCrop { Alias = "square", Width = 100, Height = 100 }, width, height);

        Assert.Equal((decimal)expectedLeft, area.X1);
        Assert.Equal((decimal)expectedWidth, area.Width);
        Assert.Equal(0m, area.Y1);
        Assert.Equal(1m, area.Height);
    }

    [Fact]
    public void D244_an_area_of_another_shape_is_trimmed_to_the_crops_shape_as_the_site_trims_it()
    {
        // The whole of a 2:1 image was chosen when the crop was 2:1; it is square now
        var value = new ImageCropperValue { Src = "a.jpg" };
        var crop = new ImageCropperCrop
        {
            Alias = "c", Width = 100, Height = 100,
            Coordinates = new ImageCropperCropCoordinates { X1 = 0, Y1 = 0, X2 = 0, Y2 = 0 }
        };

        var area = value.GetCropArea(crop, 200, 100);

        Assert.Equal((0.25m, 0m, 0.5m, 1m), (area.X1, area.Y1, area.Width, area.Height));
        // Of the right shape already, or of an unknown size, it is the area as stored
        Assert.Same(crop.Coordinates, value.GetCropArea(crop, 100, 100));
        Assert.Same(crop.Coordinates, value.GetCropArea(crop, 0, 0));
    }

    // ZA-392: a WebP upload is an image (it was Unknown, so image pickers refused it)
    [Theory]
    [InlineData("photo.webp")]
    [InlineData("media/a/PHOTO.WEBP")]
    public void ZA392_a_webp_file_is_an_image(string fileName)
    {
        Assert.Equal(MediaType.Image, fileName.GetMediaTypeFromUrl());
    }

    [Fact]
    public void D243_a_page_gives_the_crops_its_property_defines_now()
    {
        var page = new ContentItem
        {
            ContentType = new ContentType
            {
                ContentProperties =
                [
                    new PropertyType
                    {
                        Alias = "hero", ComponentAlias = ImageCropperValue.EditorAlias,
                        Settings = """{"Crops":[{"Alias":"thumb","Width":200,"Height":200},{"Alias":"wide","Width":1600,"Height":900}]}"""
                    }
                ]
            },
            PropertyData = [new ContentPropertyValue { Alias = "hero", Value = Umbraco }]
        };

        var hero = page.GetImageCropper("hero")!;

        // "wide" was added to the settings after the value was saved: it follows the focal point
        Assert.Equal(["thumb", "wide"], hero.Crops.Select(c => c.Alias));
        Assert.Equal("media/a/photo.jpg?rxy=0.3,0.6&rmode=crop&width=1600&height=900", hero.GetCropUrl("wide"));
        Assert.Null(new ContentItem().GetImageCropper("hero"));
    }

    [Fact]
    public async Task D243_the_media_item_gives_the_image_its_address_now()
    {
        var media = new MediaItem { Id = Guid.NewGuid(), Url = "media/new/photo.jpg", AltTag = "A view" };
        var page = new ContentItem
        {
            PropertyData =
            [
                new ContentPropertyValue { Alias = "hero", Value = $$"""{"mediaId":"{{media.Id}}","src":"media/old/photo.jpg"}""" },
                new ContentPropertyValue { Alias = "gone", Value = $$"""{"mediaId":"{{Guid.NewGuid()}}","src":"media/x/y.jpg"}""" }
            ]
        };
        var mediaService = MediaQueryProxy.For(media);

        var hero = await page.GetImageCropperAsync("hero", mediaService, TestContext.Current.CancellationToken);
        var gone = await page.GetImageCropperAsync("gone", mediaService, TestContext.Current.CancellationToken);

        Assert.Equal("media/new/photo.jpg", hero!.Src);
        Assert.Same(media, hero.Media);
        // A media item that is gone or recycled (the query leaves recycled media out) is no image
        Assert.Null(gone);
    }

    private sealed class CdnUrlGenerator : IImageUrlGenerator
    {
        public string? GetImageUrl(ImageUrlOptions options) => string.Create(CultureInfo.InvariantCulture,
            $"https://cdn.example/{options.ImageUrl}?fit={options.Mode.ToString().ToLowerInvariant()}&w={options.Width}&h={options.Height}&rect={options.Crop?.X1}");
    }

    /// <summary>A media service that knows one item and is asked only for it.</summary>
    public class MediaQueryProxy : DispatchProxy
    {
        private MediaItem? _item;

        public static IMediaService For(MediaItem item)
        {
            var proxy = Create<IMediaService, MediaQueryProxy>();
            ((MediaQueryProxy)(object)proxy)._item = item;
            return proxy;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name != nameof(IMediaService.QueryMediaAsync))
            {
                throw new InvalidOperationException($"{targetMethod?.Name} was not expected");
            }

            var parameters = (QueryMediaParameters)args![0]!;
            return Task.FromResult(new PaginatedList<MediaItem>
            {
                Items = _item != null && parameters.Ids.Contains(_item.Id) ? [_item] : []
            });
        }
    }
}
