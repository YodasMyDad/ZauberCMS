using ImageResize.Core.Configuration;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SkiaSharp;
using ZauberCMS.Core.Media;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Middleware;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Media.Services;
using ZauberCMS.Core.Tests.Infrastructure;
using MediaItem = ZauberCMS.Core.Media.Models.Media;

namespace ZauberCMS.Core.Tests.Media;

/// <summary>
/// ZP-020 (Roadmap D242): the crop step serves what the crop helpers write. <c>rmode=crop</c> fills the size round
/// the focal point (<c>rxy</c>) or from an area chosen by hand (<c>cc</c>); every parameter is checked; the image's
/// EXIF orientation is applied, as the browser shows the image the editor chose on; the copies are kept with the
/// image's other resized copies, so a permanent delete removes them (D63); everything else is ImageResize's.
/// </summary>
public class ImageCropTests : IAsyncLifetime
{
    private static readonly SKColor Red = new(255, 0, 0);
    private static readonly SKColor Blue = new(0, 0, 255);
    private static readonly SKColor Green = new(0, 255, 0);
    private static readonly SKColor Yellow = new(255, 255, 0);

    private TestSite _site = null!;

    public async ValueTask InitializeAsync() => _site = await TestSite.CreateAsync();

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private ImageResizeOptions ResizeOptions => _site.Services.GetRequiredService<IOptions<ImageResizeOptions>>().Value;

    [Theory]
    [InlineData("0.1,0.5", 255, 0)]
    [InlineData("0.9,0.5", 0, 255)]
    public async Task D242_a_crop_fills_the_size_round_the_focal_point(string focalPoint, int red, int blue)
    {
        // Left half red, right half blue: a square crop round a point on either side is all one colour
        var url = await AddImageAsync("halves.png", Png(200, 100, (x, _) => x < 100 ? Red : Blue));

        var response = await RequestAsync($"/{url}", $"?rxy={focalPoint}&rmode=crop&width=50&height=50");

        Assert.Equal(StatusCodes.Status200OK, response.Status);
        Assert.Equal("image/png", response.ContentType);
        using var image = Decode(response.Body);
        Assert.Equal((50, 50), (image.Width, image.Height));
        foreach (var (x, y) in Corners(image))
        {
            Assert.Equal((red, blue), ((int)image.GetPixel(x, y).Red, (int)image.GetPixel(x, y).Blue));
        }
    }

    [Fact]
    public async Task D242_a_crop_with_coordinates_is_cut_to_that_area()
    {
        var url = await AddImageAsync("quarters.png", Quarters(200));

        // From the left half way, nothing from the top or right, half from the bottom: the top right quarter
        var response = await RequestAsync($"/{url}", "?cc=0.5,0,0,0.5&rmode=crop&width=40&height=40");

        using var image = Decode(response.Body);
        Assert.Equal((40, 40), (image.Width, image.Height));
        Assert.All(Corners(image), p => Assert.Equal(Green, image.GetPixel(p.X, p.Y)));
    }

    [Fact]
    public async Task D242_coordinates_without_rmode_are_a_crop_and_one_dimension_keeps_the_areas_shape()
    {
        var url = await AddImageAsync("quarters.png", Quarters(200));

        var response = await RequestAsync($"/{url}", "?cc=0,0.5,0.5,0&width=50");

        using var image = Decode(response.Body);
        Assert.Equal((50, 50), (image.Width, image.Height));
        Assert.All(Corners(image), p => Assert.Equal(Blue, image.GetPixel(p.X, p.Y)));
    }

    [Fact]
    public async Task D242_a_crop_is_not_made_bigger_than_the_image_unless_upscaling_is_on()
    {
        var url = await AddImageAsync("small.png", Png(100, 100, (_, _) => Red));

        var response = await RequestAsync($"/{url}", "?rmode=crop&width=400&height=200");

        // The shape asked for, at the image's own size
        using var image = Decode(response.Body);
        Assert.Equal((100, 50), (image.Width, image.Height));
    }

    [Fact]
    public async Task D242_a_jpeg_stays_a_jpeg_at_the_quality_asked_for()
    {
        var url = await AddImageAsync("photo.jpg", Encode(Bitmap(120, 80, (x, y) => new SKColor((byte)x, (byte)y, 128)),
            SKEncodedImageFormat.Jpeg));

        var low = await RequestAsync($"/{url}", "?rmode=crop&width=60&height=60&quality=10");
        var high = await RequestAsync($"/{url}", "?rmode=crop&width=60&height=60&quality=100");

        Assert.Equal("image/jpeg", low.ContentType);
        Assert.True(low.Body.Length < high.Body.Length);
        using var image = Decode(high.Body);
        Assert.Equal((60, 60), (image.Width, image.Height));
    }

    [Fact]
    public async Task D242_the_exif_orientation_is_applied_before_the_crop()
    {
        // Stored 100 x 50 with red on the left and blue on the right, marked "turn 90 degrees clockwise": shown
        // 50 x 100 with red at the top and blue at the bottom, as a browser shows it
        var stored = Encode(Bitmap(100, 50, (x, _) => x < 50 ? Red : Blue), SKEncodedImageFormat.Jpeg);
        var url = await AddImageAsync("turned.jpg", WithExifOrientation(stored, 6));

        var whole = await RequestAsync($"/{url}", "?rmode=crop&width=50");
        var top = await RequestAsync($"/{url}", "?cc=0,0,0,0.5&rmode=crop");

        using var image = Decode(whole.Body);
        Assert.Equal((50, 100), (image.Width, image.Height));
        Assert.True(image.GetPixel(25, 10).Red > 200 && image.GetPixel(25, 10).Blue < 60);
        Assert.True(image.GetPixel(25, 90).Blue > 200 && image.GetPixel(25, 90).Red < 60);
        using var half = Decode(top.Body);
        Assert.Equal((50, 50), (half.Width, half.Height));
        Assert.True(half.GetPixel(25, 40).Red > 200);
    }

    [Theory]
    [InlineData("?width=50")]
    [InlineData("?width=75&height=75&rmode=max")]
    [InlineData("?rmode=crop")]
    [InlineData("")]
    public async Task D242_anything_but_a_crop_is_left_to_ImageResize(string query)
    {
        var url = await AddImageAsync("photo.png", Png(100, 100, (_, _) => Red));

        var response = await RequestAsync($"/{url}", query);

        Assert.True(response.PassedOn);
    }

    [Theory]
    [InlineData("/assets/photo.png")]
    [InlineData("/media/a/readme.txt")]
    public async Task D242_a_path_ImageResize_does_not_serve_is_not_cropped_either(string path)
    {
        var response = await RequestAsync(path, "?rmode=crop&width=20&height=20");

        Assert.True(response.PassedOn);
    }

    [Theory]
    [InlineData("?rxy=1.5,0.5&rmode=crop&width=20&height=20")]
    [InlineData("?rxy=a,b&rmode=crop&width=20&height=20")]
    [InlineData("?rxy=0.5&rmode=crop&width=20&height=20")]
    [InlineData("?rxy=-0.1,0.5&rmode=crop&width=20&height=20")]
    [InlineData("?rmode=crop&width=10&height=20")]
    [InlineData("?cc=0.6,0,0.5,0&rmode=crop&width=20")]
    [InlineData("?cc=0,0,0,1&rmode=crop&width=20")]
    [InlineData("?cc=0.1,0.1,0.1&rmode=crop&width=20")]
    [InlineData("?rmode=crop&width=99999&height=20")]
    [InlineData("?rmode=crop&width=abc&height=20")]
    [InlineData("?rmode=crop&width=20&height=20&quality=0")]
    [InlineData("?rmode=crop&width=20&width=30&height=20")]
    public async Task D242_a_crop_parameter_out_of_its_range_is_refused(string query)
    {
        var url = await AddImageAsync("photo.png", Png(100, 100, (_, _) => Red));

        var response = await RequestAsync($"/{url}", query);

        Assert.Equal(StatusCodes.Status400BadRequest, response.Status);
        Assert.False(response.PassedOn);
    }

    [Fact]
    public async Task D242_an_image_that_is_not_there_is_not_found()
    {
        var response = await RequestAsync($"/media/{Guid.NewGuid()}/none.png", "?rmode=crop&width=20&height=20");

        Assert.Equal(StatusCodes.Status404NotFound, response.Status);
    }

    [Fact]
    public async Task D242_a_path_out_of_the_web_root_is_refused()
    {
        var response = await RequestAsync("/media/../../secret.png", "?rmode=crop&width=20&height=20");

        Assert.Equal(StatusCodes.Status403Forbidden, response.Status);
        Assert.False(response.PassedOn);
    }

    [Fact]
    public async Task D242_a_crop_is_made_once_and_then_answered_from_the_cache_and_by_its_tag()
    {
        var url = await AddImageAsync("photo.png", Png(100, 100, (_, _) => Red));
        var processor = _site.Services.GetRequiredService<ImageCropProcessor>();
        var request = Parse("?rxy=0.2,0.2&rmode=crop&width=20&height=20");

        var (first, _) = await processor.EnsureCroppedAsync(url, request, Ct);
        var written = File.GetLastWriteTimeUtc(first);
        var (second, _) = await processor.EnsureCroppedAsync(url, request, Ct);
        var (other, _) = await processor.EnsureCroppedAsync(url, Parse("?rxy=0.8,0.2&rmode=crop&width=20&height=20"), Ct);
        var tagged = await RequestAsync($"/{url}", "?rxy=0.2,0.2&rmode=crop&width=20&height=20",
            ifNoneMatch: ImageCropProcessor.ETagOf(first));

        Assert.Equal(first, second);
        Assert.Equal(written, File.GetLastWriteTimeUtc(second));
        // Another focal point is another copy
        Assert.NotEqual(first, other);
        Assert.Equal(StatusCodes.Status304NotModified, tagged.Status);
        // A focal point that is not used (coordinates given) makes no other copy
        var (withArea, _) = await processor.EnsureCroppedAsync(url, Parse("?cc=0,0,0,0.5&rmode=crop&width=20"), Ct);
        var (withAreaAndPoint, _) = await processor.EnsureCroppedAsync(url,
            Parse("?cc=0,0,0,0.5&rxy=0.9,0.9&rmode=crop&width=20"), Ct);
        Assert.Equal(withArea, withAreaAndPoint);
    }

    [Fact]
    public async Task D242_requests_for_the_same_crop_at_once_make_one_copy()
    {
        var url = await AddImageAsync("photo.png", Png(400, 400, (x, y) => new SKColor((byte)x, (byte)y, 0)));
        var processor = _site.Services.GetRequiredService<ImageCropProcessor>();
        var request = Parse("?rxy=0.3,0.3&rmode=crop&width=100&height=100");

        var before = processor.CropsMade;

        var results = await Task.WhenAll(Enumerable.Range(0, 8)
            .Select(_ => Task.Run(() => processor.EnsureCroppedAsync(url, request, Ct), Ct)));

        // One decode and one copy for all eight
        Assert.Equal(1, processor.CropsMade - before);
        Assert.Single(results.Select(r => r.CachedPath).Distinct());
        Assert.Single(Directory.GetFiles(Path.GetDirectoryName(results[0].CachedPath)!));
    }

    [Fact]
    public async Task D63_a_crop_is_kept_with_the_images_copies_and_removed_with_the_image()
    {
        var photo = await AddMediaAsync("photo.png", Png(100, 100, (_, _) => Red));
        var processor = _site.Services.GetRequiredService<ImageCropProcessor>();
        var (crop, _) = await processor.EnsureCroppedAsync(photo.Url!, Parse("?rmode=crop&width=20&height=20"), Ct);

        Assert.Equal(ResizedImageCache.FolderFor(ResizeOptions, photo.Url!), Path.GetDirectoryName(crop));

        using (var scope = _site.CreateScope())
        {
            var mediaService = scope.ServiceProvider.GetRequiredService<IMediaService>();
            Assert.True((await mediaService.DeleteMediaAsync(
                new DeleteMediaParameters { MediaId = photo.Id, MoveToRecycleBin = true }, Ct)).Success);
            Assert.True(File.Exists(crop));
            var purged = await mediaService.DeleteMediaAsync(
                new DeleteMediaParameters { MediaId = photo.Id, MoveToRecycleBin = false }, Ct);
            Assert.True(purged.Success, TestSite.Describe(purged.Messages));
        }

        Assert.False(File.Exists(crop));
    }

    [Fact]
    public async Task D243_the_address_a_helper_writes_is_served_as_the_crop_it_describes()
    {
        var url = await AddImageAsync("halves.png", Png(200, 100, (x, _) => x < 100 ? Red : Blue));
        var value = new ImageCropperValue
        {
            Src = url,
            FocalPoint = new ImageCropperFocalPoint { Left = 0.85m, Top = 0.5m },
            Crops = [new ImageCropperCrop { Alias = "square", Width = 40, Height = 40 }]
        };

        var address = value.GetCropUrl("square")!;
        var query = address[address.IndexOf('?', StringComparison.Ordinal)..];
        var response = await RequestAsync($"/{url}", query);

        using var image = Decode(response.Body);
        Assert.Equal((40, 40), (image.Width, image.Height));
        Assert.All(Corners(image), p => Assert.Equal(Blue, image.GetPixel(p.X, p.Y)));
        // The registered generator is the default one, and a site can replace it
        Assert.IsType<ImageResizeUrlGenerator>(_site.Services.GetRequiredService<IImageUrlGenerator>());
    }

    // Every EXIF orientation (1 to 8): a 60 x 40 image of four colours, stored as the camera stored it, is shown as the
    // browser shows it. The expected picture is worked out here pixel by pixel, apart from the crop step's matrices.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    public async Task D242_every_exif_orientation_is_turned_as_a_browser_turns_it(int orientation)
    {
        const int width = 60, height = 40;
        SKColor Stored(int x, int y) => (x < width / 2, y < height / 2) switch
        {
            (true, true) => Red,
            (false, true) => Green,
            (true, false) => Blue,
            _ => Yellow
        };

        var url = await AddImageAsync($"o{orientation}.jpg",
            WithExifOrientation(Encode(Bitmap(width, height, Stored), SKEncodedImageFormat.Jpeg), (ushort)orientation));
        var swapped = orientation >= 5;
        var (shownWidth, shownHeight) = swapped ? (height, width) : (width, height);

        var response = await RequestAsync($"/{url}", $"?rmode=crop&width={shownWidth}");

        Assert.Equal(StatusCodes.Status200OK, response.Status);
        using var image = Decode(response.Body);
        Assert.Equal((shownWidth, shownHeight), (image.Width, image.Height));
        // The centre of each quarter of the shown picture comes from this pixel of the stored one
        foreach (var (x, y) in new[] { (shownWidth / 4, shownHeight / 4), (3 * shownWidth / 4, shownHeight / 4),
                     (shownWidth / 4, 3 * shownHeight / 4), (3 * shownWidth / 4, 3 * shownHeight / 4) })
        {
            var (storedX, storedY) = orientation switch
            {
                2 => (width - 1 - x, y),
                3 => (width - 1 - x, height - 1 - y),
                4 => (x, height - 1 - y),
                5 => (y, x),
                6 => (y, height - 1 - x),
                7 => (width - 1 - y, height - 1 - x),
                8 => (width - 1 - y, x),
                _ => (x, y)
            };

            var expected = Stored(storedX, storedY);
            var actual = image.GetPixel(x, y);
            Assert.True(Math.Abs(actual.Red - expected.Red) < 60 && Math.Abs(actual.Green - expected.Green) < 60 &&
                        Math.Abs(actual.Blue - expected.Blue) < 60,
                $"Orientation {orientation} at ({x}, {y}): expected {expected}, got {actual}");
        }
    }

    // ZA-393: a doubled slash or a dot segment is the same image, so its copies are where a permanent delete looks
    [Theory]
    [InlineData("media//a/photo.png")]
    [InlineData("/media/a/./photo.png")]
    [InlineData("media/b/../a/photo.png")]
    [InlineData("MEDIA\\a\\photo.png")]
    public void ZA393_a_path_written_another_way_keeps_its_copies_in_the_images_folder(string path)
    {
        Assert.Equal(ResizedImageCache.FolderFor(ResizeOptions, "media/a/photo.png"),
            ResizedImageCache.FolderFor(ResizeOptions, path));
    }

    private static ImageCropRequest Parse(string query)
    {
        Assert.True(ImageCropRequest.TryParse(new QueryCollection(Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(query)),
            new ImageResizeOptions(), out var request, out var problem), problem);
        return request!;
    }

    private async Task<(int Status, string? ContentType, byte[] Body, bool PassedOn)> RequestAsync(string path,
        string query, string? ifNoneMatch = null)
    {
        var passedOn = false;
        var middleware = ActivatorUtilities.CreateInstance<ImageCropMiddleware>(_site.Services, (RequestDelegate)(_ =>
        {
            passedOn = true;
            return Task.CompletedTask;
        }));

        var context = new DefaultHttpContext { RequestServices = _site.Services };
        context.Request.Method = HttpMethods.Get;
        context.Request.Path = path;
        context.Request.QueryString = new QueryString(query.Length == 0 ? null : query);
        if (ifNoneMatch != null)
        {
            context.Request.Headers.IfNoneMatch = ifNoneMatch;
        }

        var body = new MemoryStream();
        context.Response.Body = body;
        await middleware.InvokeAsync(context);
        return (context.Response.StatusCode, context.Response.ContentType, body.ToArray(), passedOn);
    }

    /// <summary>An image where the disk storage provider puts uploads (media/{id}/{name}), with no media row.</summary>
    private async Task<string> AddImageAsync(string fileName, byte[] content)
    {
        var url = $"media/{Guid.NewGuid()}/{fileName}";
        var path = Path.Combine(_site.App.Environment.WebRootPath, url.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllBytesAsync(path, content, Ct);
        return url;
    }

    private async Task<MediaItem> AddMediaAsync(string fileName, byte[] content)
    {
        var id = Guid.NewGuid();
        var url = $"media/{id}/{fileName}";
        var path = Path.Combine(_site.App.Environment.WebRootPath, url.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllBytesAsync(path, content, Ct);
        var media = new MediaItem { Id = id, Name = fileName, MediaType = MediaType.Image, Url = url };
        await _site.QueryDatabaseAsync(async db =>
        {
            db.Medias.Add(media);
            return await db.SaveChangesAsync(Ct);
        });
        return media;
    }

    private static byte[] Quarters(int size) => Png(size, size, (x, y) => (x < size / 2, y < size / 2) switch
    {
        (true, true) => Red,
        (false, true) => Green,
        (true, false) => Blue,
        _ => Yellow
    });

    private static byte[] Png(int width, int height, Func<int, int, SKColor> colour) =>
        Encode(Bitmap(width, height, colour), SKEncodedImageFormat.Png);

    private static SKBitmap Bitmap(int width, int height, Func<int, int, SKColor> colour)
    {
        var bitmap = new SKBitmap(width, height);
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                bitmap.SetPixel(x, y, colour(x, y));
            }
        }

        return bitmap;
    }

    private static byte[] Encode(SKBitmap bitmap, SKEncodedImageFormat format)
    {
        using (bitmap)
        using (var image = SKImage.FromBitmap(bitmap))
        using (var data = image.Encode(format, 100))
        {
            return data.ToArray();
        }
    }

    private static SKBitmap Decode(byte[] content) =>
        SKBitmap.Decode(content) ?? throw new InvalidOperationException("The response is not an image");

    // Points a little in from each corner (away from where a resize blends the edges)
    private static (int X, int Y)[] Corners(SKBitmap image) =>
    [
        (2, 2), (image.Width - 3, 2), (2, image.Height - 3), (image.Width - 3, image.Height - 3),
        (image.Width / 2, image.Height / 2)
    ];

    /// <summary>A JPEG with an EXIF block that holds only its orientation (1 to 8), as a camera writes it.</summary>
    private static byte[] WithExifOrientation(byte[] jpeg, ushort orientation)
    {
        byte[] exif =
        [
            0xFF, 0xE1, 0x00, 0x22, // APP1, length 34
            (byte)'E', (byte)'x', (byte)'i', (byte)'f', 0x00, 0x00,
            (byte)'M', (byte)'M', 0x00, 0x2A, 0x00, 0x00, 0x00, 0x08, // big-endian TIFF, first IFD at 8
            0x00, 0x01, // one entry
            0x01, 0x12, 0x00, 0x03, 0x00, 0x00, 0x00, 0x01, // Orientation, SHORT, one value
            (byte)(orientation >> 8), (byte)orientation, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00 // no next IFD
        ];

        return [.. jpeg[..2], .. exif, .. jpeg[2..]];
    }
}
