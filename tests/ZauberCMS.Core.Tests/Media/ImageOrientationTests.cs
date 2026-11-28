using ImageResize.Core.Codecs;
using ImageResize.Core.Configuration;
using ImageResize.Core.Extensions;
using ImageResize.Core.Interfaces;
using ImageResize.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SkiaSharp;
using ZauberCMS.Core.Media;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Providers;
using ZauberCMS.Core.Tests.Infrastructure;
using MediaItem = ZauberCMS.Core.Media.Models.Media;

namespace ZauberCMS.Core.Tests.Media;

/// <summary>
/// ZA-390 (Roadmap D250): a photo stored on its side with an EXIF orientation is resized the way a browser shows it,
/// in every copy ImageResize makes (<c>?width=</c>, the admin's thumbnails) and in an upload that is made smaller; the
/// probe gives the size as shown, so an upload stores it; copies made before get new names.
/// </summary>
public class ImageOrientationTests : IAsyncLifetime
{
    private static readonly SKColor Red = new(255, 0, 0);
    private static readonly SKColor Blue = new(0, 0, 255);
    private static readonly SKColor Green = new(0, 255, 0);
    private static readonly SKColor Yellow = new(255, 255, 0);

    private TestSite _site = null!;

    public async ValueTask InitializeAsync() => _site = await TestSite.CreateAsync();

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private IImageResizerService Resizer => _site.Services.GetRequiredService<IImageResizerService>();

    // A 60 x 40 image of four colours, stored as the camera stored it; the copy at half the shown width must be the
    // picture the browser shows, worked out here pixel by pixel
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    public async Task ZA390_a_resized_copy_is_turned_as_a_browser_turns_the_photo(int orientation)
    {
        const int width = 60, height = 40;
        var url = await AddImageAsync($"o{orientation}.jpg",
            WithExifOrientation(Jpeg(width, height, Stored), (ushort)orientation));
        var (shownWidth, shownHeight) = orientation >= 5 ? (height, width) : (width, height);

        var result = await Resizer.EnsureResizedAsync(url, new ResizeOptions(shownWidth / 2, null, null), Ct);

        using var image = Decode(await File.ReadAllBytesAsync(result.CachedPath, Ct));
        Assert.Equal((shownWidth / 2, shownHeight / 2), (image.Width, image.Height));
        foreach (var (x, y) in new[] { (shownWidth / 8, shownHeight / 8), (3 * shownWidth / 8, shownHeight / 8),
                     (shownWidth / 8, 3 * shownHeight / 8), (3 * shownWidth / 8, 3 * shownHeight / 8) })
        {
            // The copy's pixel (x, y) is the shown picture's (2x, 2y), which comes from this pixel of the stored one
            var (sx, sy) = (2 * x, 2 * y);
            var (storedX, storedY) = orientation switch
            {
                2 => (width - 1 - sx, sy),
                3 => (width - 1 - sx, height - 1 - sy),
                4 => (sx, height - 1 - sy),
                5 => (sy, sx),
                6 => (sy, height - 1 - sx),
                7 => (width - 1 - sy, height - 1 - sx),
                8 => (width - 1 - sy, sx),
                _ => (sx, sy)
            };

            var expected = Stored(storedX, storedY);
            var actual = image.GetPixel(x, y);
            Assert.True(Math.Abs(actual.Red - expected.Red) < 60 && Math.Abs(actual.Green - expected.Green) < 60 &&
                        Math.Abs(actual.Blue - expected.Blue) < 60,
                $"Orientation {orientation} at ({x}, {y}): expected {expected}, got {actual}");
        }

        return;

        static SKColor Stored(int x, int y) => (x < width / 2, y < height / 2) switch
        {
            (true, true) => Red,
            (false, true) => Green,
            (true, false) => Blue,
            _ => Yellow
        };
    }

    [Fact]
    public async Task ZA390_a_turned_photo_is_fitted_inside_the_size_as_it_is_shown_and_never_made_bigger()
    {
        // 100 x 50 stored, "turn 90 degrees clockwise": shown 50 x 100 (the report's case gave 50 x 25)
        var url = await AddImageAsync("phone.jpg", WithExifOrientation(Jpeg(100, 50, (_, _) => Red), 6));

        var byWidth = await Resizer.EnsureResizedAsync(url, new ResizeOptions(25, null, null), Ct);
        var inBox = await Resizer.EnsureResizedAsync(url, new ResizeOptions(40, 40, 80), Ct);
        var bigger = await Resizer.EnsureResizedAsync(url, new ResizeOptions(500, null, null), Ct);

        Assert.Equal((25, 50), Size(byWidth.CachedPath));
        Assert.Equal((20, 40), Size(inBox.CachedPath));
        Assert.Equal((50, 100), Size(bigger.CachedPath));
        // Still a JPEG
        Assert.Equal(SKEncodedImageFormat.Jpeg, Format(byWidth.CachedPath));
    }

    [Fact]
    public async Task ZA390_the_probe_gives_the_size_a_browser_shows()
    {
        var codec = Resizer.GetCodec();
        using var turned = new MemoryStream(WithExifOrientation(Jpeg(100, 50, (_, _) => Red), 6));
        using var upright = new MemoryStream(Jpeg(100, 50, (_, _) => Red));

        Assert.Equal((50, 100, "image/jpeg"), await codec.ProbeAsync(turned, Ct));
        Assert.Equal((100, 50, "image/jpeg"), await codec.ProbeAsync(upright, Ct));
        Assert.IsType<OrientingImageCodec>(codec);
    }

    [Fact]
    public async Task ZA390_an_upload_made_smaller_is_stored_upright_with_the_size_it_is_shown_at()
    {
        // What DiskStorageProvider does with an image over the site's MaxImageSizeInPixels
        await using var upload = new MemoryStream(WithExifOrientation(Jpeg(100, 50, (x, _) => x < 50 ? Red : Blue), 6));

        using var stored = await upload.OverMaxSizeCheckAsync(40, Resizer, ct: Ct);

        Assert.Equal((20, 40), (stored.Width, stored.Height));
        using var copy = new MemoryStream();
        await stored.Stream.CopyToAsync(copy, Ct);
        using var image = Decode(copy.ToArray());
        Assert.Equal((20, 40), (image.Width, image.Height));
        // Turned clockwise, the stored left half (red) is the top
        Assert.True(image.GetPixel(10, 5).Red > 200 && image.GetPixel(10, 35).Blue > 200);
    }

    [Fact]
    public async Task ZA390_an_upload_keeps_its_file_and_records_the_size_it_is_shown_at()
    {
        var content = WithExifOrientation(Jpeg(100, 50, (_, _) => Red), 6);
        var media = new MediaItem { Id = Guid.NewGuid(), Name = "phone.jpg", MediaType = MediaType.Image };

        using var scope = _site.CreateScope();
        var disk = ActivatorUtilities.CreateInstance<DiskStorageProvider>(scope.ServiceProvider);
        var saved = await disk.SaveFile(new JpegBrowserFile("phone.jpg", content), media, media.Id.ToString());

        Assert.True(saved.Success, TestSite.Describe(saved.Messages));
        Assert.Equal((50L, 100L), (saved.Entity!.Width, saved.Entity.Height));
        // Under the site's largest size the file is stored as uploaded, with its EXIF (the browser turns it)
        var path = Path.Combine(_site.App.Environment.WebRootPath, saved.Entity.Url!.Replace('/', Path.DirectorySeparatorChar));
        Assert.Equal(content, await File.ReadAllBytesAsync(path, Ct));
    }

    [Fact]
    public void ZA390_copies_made_before_the_fix_are_not_served_again_and_a_sites_own_codec_is_left_alone()
    {
        var options = _site.Services.GetRequiredService<IOptions<ImageResizeOptions>>();
        var inner = _site.Services.GetRequiredService<IImageCache>();
        var resizeOptions = new ResizeOptions(25, null, null);

        var before = new ResizedImageCache(inner, options).GetCachedFilePath("media/a/b.jpg", resizeOptions, "1:2");
        var after = new ResizedImageCache(inner, options, OrientingImageCodec.CopyVersion)
            .GetCachedFilePath("media/a/b.jpg", resizeOptions, "1:2");

        Assert.NotEqual(before, after);
        // In the image's own folder still, so a permanent delete removes the old copies and the new (D63)
        Assert.Equal(Path.GetDirectoryName(before), Path.GetDirectoryName(after));

        var skia = new SkiaCodec(options, NullLogger<SkiaCodec>.Instance);
        Assert.IsType<OrientingImageCodec>(OrientingImageCodec.For(skia, options));
        var own = new OwnCodec();
        Assert.Same(own, OrientingImageCodec.For(own, options));
    }

    // ZA-404: the file's size is checked before anything of it is read (SkiaSharp reads a whole WebP for its orientation)
    [Fact]
    public async Task ZA404_a_file_over_the_largest_size_is_refused_before_it_is_read()
    {
        var options = Options.Create(new ImageResizeOptions { MaxSourceBytes = 100 });
        var codec = new OrientingImageCodec(new SkiaCodec(options, NullLogger<SkiaCodec>.Instance), options);
        await using var file = new MemoryStream(WithExifOrientation(Jpeg(100, 50, (_, _) => Red), 6));

        var resize = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            codec.ResizeAsync(file, null, new ResizeOptions(20, null, null), Ct));
        var probe = await Assert.ThrowsAsync<InvalidOperationException>(() => codec.ProbeAsync(file, Ct));

        Assert.Contains("MaxSourceBytes", resize.Message, StringComparison.Ordinal);
        Assert.Contains("MaxSourceBytes", probe.Message, StringComparison.Ordinal);
        Assert.Equal(0, file.Position);
    }

    private async Task<string> AddImageAsync(string fileName, byte[] content)
    {
        var url = $"media/{Guid.NewGuid()}/{fileName}";
        var path = Path.Combine(_site.App.Environment.WebRootPath, url.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllBytesAsync(path, content, Ct);
        return url;
    }

    private static (int Width, int Height) Size(string path)
    {
        using var image = Decode(File.ReadAllBytes(path));
        return (image.Width, image.Height);
    }

    private static SKEncodedImageFormat Format(string path)
    {
        using var codec = SKCodec.Create(path);
        return codec.EncodedFormat;
    }

    private static byte[] Jpeg(int width, int height, Func<int, int, SKColor> colour)
    {
        using var bitmap = new SKBitmap(width, height);
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                bitmap.SetPixel(x, y, colour(x, y));
            }
        }

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, 100);
        return data.ToArray();
    }

    private static SKBitmap Decode(byte[] content) =>
        SKBitmap.Decode(content) ?? throw new InvalidOperationException("Not an image");

    /// <summary>A JPEG with an EXIF block that holds only its orientation (1 to 8), as a camera writes it.</summary>
    internal static byte[] WithExifOrientation(byte[] jpeg, ushort orientation)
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

    private sealed class OwnCodec : IImageCodec
    {
        public Task<(int Width, int Height, string ContentType)> ProbeAsync(Stream input, CancellationToken ct = default) =>
            throw new NotSupportedException();

        public Task<(Stream Output, string ContentType, int OutW, int OutH)> ResizeAsync(Stream input,
            string? originalContentType, ResizeOptions resizeOptions, CancellationToken ct = default) =>
            throw new NotSupportedException();
    }

    private sealed class JpegBrowserFile(string name, byte[] content) : Microsoft.AspNetCore.Components.Forms.IBrowserFile
    {
        public string Name => name;
        public DateTimeOffset LastModified => DateTimeOffset.UtcNow;
        public long Size => content.Length;
        public string ContentType => "image/jpeg";

        public Stream OpenReadStream(long maxAllowedSize = 512000, CancellationToken cancellationToken = default) =>
            new MemoryStream(content);
    }
}
