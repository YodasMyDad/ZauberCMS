using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tests.Infrastructure;
using ContentItem = ZauberCMS.Core.Content.Models.Content;
using MediaItem = ZauberCMS.Core.Media.Models.Media;

namespace ZauberCMS.Core.Tests.Media;

/// <summary>
/// ZP-080 (Roadmap D251–D254): a Media Picker's picks can carry their own focal point and crop areas, stored in
/// Umbraco's Media Picker 3 shape only once one has them, so every value stored before reads as it is and a picker
/// that uses no crops stores what it always did; every reader of picker values takes both shapes; a media item has a
/// focal point of its own, which its crops follow; <c>GetMediaWithCropsAsync</c> gives each pick its crops.
/// </summary>
public class MediaPickerCropsTests : IAsyncLifetime
{
    private static readonly Guid A = Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e");
    private static readonly Guid B = Guid.Parse("7c9e6679-7425-40de-944b-e07fc1f90ae7");

    private TestSite _site = null!;

    public async ValueTask InitializeAsync() => _site = await TestSite.CreateAsync();

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(null, new string[0])]
    [InlineData("", new string[0])]
    [InlineData("not json", new string[0])]
    [InlineData("{\"mediaKey\":\"0f8fad5b-d9cb-469f-a165-70867728950e\"}", new string[0])]
    [InlineData("0f8fad5b-d9cb-469f-a165-70867728950e", new[] { "0f8fad5b-d9cb-469f-a165-70867728950e" })]
    [InlineData("[\"7c9e6679-7425-40de-944b-e07fc1f90ae7\",\"0f8fad5b-d9cb-469f-a165-70867728950e\"]",
        new[] { "7c9e6679-7425-40de-944b-e07fc1f90ae7", "0f8fad5b-d9cb-469f-a165-70867728950e" })]
    [InlineData("[{\"key\":\"c3e3a1f0-0000-4000-8000-000000000001\",\"mediaKey\":\"7c9e6679-7425-40de-944b-e07fc1f90ae7\",\"mediaTypeAlias\":\"Image\",\"crops\":[],\"focalPoint\":null},\"0f8fad5b-d9cb-469f-a165-70867728950e\",{\"mediaKey\":\"7c9e6679-7425-40de-944b-e07fc1f90ae7\"},{\"mediaKey\":\"not an id\"},42]",
        new[] { "7c9e6679-7425-40de-944b-e07fc1f90ae7", "0f8fad5b-d9cb-469f-a165-70867728950e" })]
    [InlineData("[{\"mediaId\":\"0f8fad5b-d9cb-469f-a165-70867728950e\"}]", new[] { "0f8fad5b-d9cb-469f-a165-70867728950e" })]
    public void D251_every_stored_shape_reads_and_the_ids_come_out_in_order(string? stored, string[] ids)
    {
        Assert.Equal(ids.Select(Guid.Parse), MediaPickerValue.Parse(stored).Select(p => p.MediaId));
        // Every reader of picker values (GetMediaItems, GetValue<List<Guid>>, the usage search's callers) takes both
        Assert.Equal(ids.Select(Guid.Parse), stored.ToPickerIds());
    }

    [Fact]
    public void D251_a_pick_from_Umbraco_keeps_its_focal_point_and_areas_and_drops_what_is_outside_the_image()
    {
        var stored = $$$"""
            [{"mediaKey":"{{{A}}}","focalPoint":{"left":0.25,"top":0.75},"crops":[{"alias":"banner","width":1200,"height":400,"coordinates":{"x1":0.1,"y1":0.2,"x2":0.05,"y2":0.3}},{"alias":"bad","width":10,"height":10,"coordinates":{"x1":0.8,"y1":0,"x2":0.5,"y2":0}},{"width":5}]},
             {"mediaKey":"{{{B}}}","focalPoint":{"left":2,"top":0.5}}]
            """;

        var picks = MediaPickerValue.Parse(stored);

        Assert.Equal((0.25m, 0.75m), (picks[0].FocalPoint!.Left, picks[0].FocalPoint!.Top));
        Assert.Equal(["banner", "bad"], picks[0].Crops.Select(c => c.Alias));
        Assert.Equal(0.1m, picks[0].Crops[0].Coordinates!.X1);
        Assert.Null(picks[0].Crops[1].Coordinates);
        Assert.Null(picks[1].FocalPoint);
    }

    [Fact]
    public void D251_an_image_croppers_value_reads_as_one_pick_with_its_focal_point_and_areas()
    {
        var stored = $$$"""{"mediaId":"{{{A}}}","src":"media/a/photo.jpg","focalPoint":{"left":0.3,"top":0.6},"crops":[{"alias":"banner","width":1200,"height":400,"coordinates":{"x1":0.1,"y1":0.2,"x2":0.05,"y2":0.3}},{"alias":"thumb","width":200,"height":200}]}""";

        var pick = Assert.Single(MediaPickerValue.Parse(stored));

        Assert.Equal(A, pick.MediaId);
        Assert.Equal(0.3m, pick.FocalPoint!.Left);
        Assert.Equal("banner", Assert.Single(pick.Crops).Alias);
        Assert.Equal([A], stored.ToPickerIds());
        Assert.Empty(MediaPickerValue.Parse("""{"src":"media/a/photo.jpg"}"""));
    }

    [Fact]
    public void D251_a_picker_with_no_crops_of_its_own_stores_the_id_array_as_before()
    {
        var picks = new[] { new MediaPickerItem { MediaId = B }, new MediaPickerItem { MediaId = A },
            new MediaPickerItem { MediaId = B }, new MediaPickerItem { MediaId = Guid.Empty } };

        Assert.Equal(new[] { B, A }.ToPickerValue(), MediaPickerValue.ToJson(picks));
        Assert.Equal(string.Empty, MediaPickerValue.ToJson([]));
        // A crop that follows the focal point is not the pick's own
        picks[0].Crops.Add(new ImageCropperCrop { Alias = "banner", Width = 100, Height = 50 });
        Assert.Equal(new[] { B, A }.ToPickerValue(), MediaPickerValue.ToJson(picks));
    }

    [Fact]
    public void D251_a_pick_with_its_own_focal_point_or_area_stores_Umbracos_shape_and_reads_back()
    {
        var picks = new List<MediaPickerItem>
        {
            new()
            {
                MediaId = A,
                Crops =
                [
                    new ImageCropperCrop { Alias = "banner", Width = 1200, Height = 400,
                        Coordinates = new ImageCropperCropCoordinates { X1 = 0.1m, Y1 = 0.2m, X2 = 0.05m, Y2 = 0.3m } },
                    new ImageCropperCrop { Alias = "thumb", Width = 200, Height = 200 }
                ]
            },
            new() { MediaId = B, FocalPoint = new ImageCropperFocalPoint { Left = 0.3m, Top = 0.6m } }
        };

        var json = MediaPickerValue.ToJson(picks);

        Assert.Equal(
            $$$"""[{"mediaKey":"{{{A}}}","crops":[{"alias":"banner","width":1200,"height":400,"coordinates":{"x1":0.1,"y1":0.2,"x2":0.05,"y2":0.3}}]},{"mediaKey":"{{{B}}}","focalPoint":{"left":0.3,"top":0.6},"crops":[]}]""",
            json);
        var read = MediaPickerValue.Parse(json);
        Assert.Equal([A, B], read.Select(p => p.MediaId));
        Assert.Equal("banner", Assert.Single(read[0].Crops).Alias);
        Assert.Equal(0.3m, read[1].FocalPoint!.Left);
        Assert.Equal([A, B], json.ToPickerIds());
    }

    [Fact]
    public async Task D252_a_media_items_focal_point_is_kept_with_it_and_its_crops_follow_it()
    {
        var media = await AddMediaAsync("photo.jpg");
        media.SetFocalPoint(new ImageCropperFocalPoint { Left = 0.123456m, Top = 0.9m });
        await SaveAsync(media);

        var stored = await _site.QueryDatabaseAsync(db => db.Medias.AsNoTracking().SingleAsync(m => m.Id == media.Id, Ct));

        Assert.Equal((0.1235m, 0.9m), (stored.GetFocalPoint()!.Left, stored.GetFocalPoint()!.Top));
        Assert.Equal($"{media.Url}?rxy=0.1235,0.9&rmode=crop&width=300&height=200", stored.GetCropUrl(300, 200));
        Assert.Equal($"{media.Url}?width=300", stored.GetResizeUrl(300));

        // The centre is none
        stored.SetFocalPoint(new ImageCropperFocalPoint());
        Assert.Null(stored.GetFocalPoint());
        Assert.Equal($"{media.Url}?rmode=crop&width=300&height=200", stored.GetCropUrl(300, 200));
        Assert.Null(new MediaItem { ExtendedData = { [Constants.ExtendedDataKeys.FocalPoint] = "{not json" } }.GetFocalPoint());
    }

    [Fact]
    public async Task D254_each_pick_has_the_pickers_crops_with_its_own_areas_else_its_media_items_focal_point()
    {
        var own = await AddMediaAsync("own.jpg");
        var plain = await AddMediaAsync("plain.jpg");
        plain.SetFocalPoint(new ImageCropperFocalPoint { Left = 0.2m, Top = 0.4m });
        await SaveAsync(plain);
        var binned = await AddMediaAsync("binned.jpg", deleted: true);
        var value = $$$"""
            [{"mediaKey":"{{{own.Id}}}","focalPoint":{"left":0.7,"top":0.1},"crops":[{"alias":"banner","width":1,"height":1,"coordinates":{"x1":0.1,"y1":0.2,"x2":0.05,"y2":0.3}}]},
             {"mediaKey":"{{{binned.Id}}}"},{"mediaKey":"{{{plain.Id}}}"}]
            """;

        var page = Page(value, """{"MaxAllowed":5,"EnableLocalFocalPoint":true,"Crops":[{"Alias":"banner","Width":1200,"Height":400},{"Alias":"square","Width":300,"Height":300}]}""");
        var picks = await page.GetMediaWithCropsAsync("images", MediaService(), Ct);

        Assert.Equal([own.Id, plain.Id], picks.Select(p => p.Media.Id));
        // The pick's own area at the settings' size, and a crop it gave no area round its own focal point
        Assert.Equal($"{own.Url}?cc=0.1,0.2,0.05,0.3&rmode=crop&width=1200&height=400", picks[0].GetCropUrl("banner"));
        Assert.Equal($"{own.Url}?rxy=0.7,0.1&rmode=crop&width=300&height=300", picks[0].GetCropUrl("square"));
        // No focal point of its own: the media item's
        Assert.Equal($"{plain.Url}?rxy=0.2,0.4&rmode=crop&width=1200&height=400", picks[1].GetCropUrl("banner"));
        Assert.Equal($"{plain.Url}?rxy=0.2,0.4&rmode=crop&width=50&height=50", picks[1].GetCropUrl(50, 50));
        Assert.Null(picks[1].GetCropUrl("none"));
        Assert.Equal(plain.Url, picks[1].Url);

        // Settings that give picks no focal point: the media item's, whatever the pick stored
        var noLocal = Page(value, """{"Crops":[{"Alias":"square","Width":300,"Height":300}]}""");
        var withoutLocal = await noLocal.GetMediaWithCropsAsync("images", MediaService(), Ct);
        Assert.Equal($"{own.Url}?rmode=crop&width=300&height=300", withoutLocal[0].GetCropUrl("square"));
        Assert.Null(withoutLocal[0].GetCropUrl("banner"));

        // The old shape reads too, and GetMediaItems takes the new one
        Assert.Equal([plain.Id, own.Id],
            (await Page($"[\"{plain.Id}\",\"{own.Id}\"]", "{}").GetMediaWithCropsAsync("images", MediaService(), Ct)).Select(p => p.Media.Id));
        Assert.Equal([own.Id, plain.Id], (await page.GetMediaItems("images", MediaService())).Select(m => m.Id));
    }

    [Fact]
    public async Task D251_the_usage_search_finds_a_media_item_picked_with_crops()
    {
        var media = await AddMediaAsync("used.jpg");
        var pageType = await _site.CreateContentTypeAsync("page");
        var page = await _site.CreateContentAsync(pageType, "Picks it with a crop");
        await _site.QueryDatabaseAsync(async db =>
        {
            db.ContentPropertyValues.Add(new ContentPropertyValue
            {
                ContentId = page.Id, Alias = "images", ContentTypePropertyId = Guid.NewGuid(),
                Value = MediaPickerValue.ToJson([new MediaPickerItem
                    { MediaId = media.Id, FocalPoint = new ImageCropperFocalPoint { Left = 0.1m, Top = 0.1m } }])
            });
            return await db.SaveChangesAsync(Ct);
        });

        using var scope = _site.CreateScope();
        var usages = await scope.ServiceProvider.GetRequiredService<IMediaService>()
            .GetMediaUsageAsync(new GetMediaUsageParameters { MediaIds = [media.Id] }, Ct);

        Assert.Equal(page.Id, Assert.Single(usages).ItemId);
    }

    private static ContentItem Page(string value, string settings) => new()
    {
        ContentType = new ContentType
        {
            ContentProperties =
            [
                new PropertyType { Alias = "images", ComponentAlias = MediaPickerValue.EditorAlias, Settings = settings }
            ]
        },
        PropertyData = [new ContentPropertyValue { Alias = "images", Value = value }]
    };

    private IMediaService MediaService() => _site.CreateScope().ServiceProvider.GetRequiredService<IMediaService>();

    private async Task<MediaItem> AddMediaAsync(string name, bool deleted = false)
    {
        var id = Guid.NewGuid();
        var media = new MediaItem
            { Id = id, Name = name, MediaType = MediaType.Image, Url = $"media/{id}/{name}", Deleted = deleted };
        await _site.QueryDatabaseAsync(async db =>
        {
            db.Medias.Add(media);
            return await db.SaveChangesAsync(Ct);
        });
        return media;
    }

    private async Task SaveAsync(MediaItem media)
    {
        using var scope = _site.CreateScope();
        var result = await scope.ServiceProvider.GetRequiredService<IMediaService>()
            .SaveMediaAsync(new SaveMediaParameters { MediaToSave = media, IsUpdate = true }, Ct);
        Assert.True(result.Success, TestSite.Describe(result.Messages));
    }
}
