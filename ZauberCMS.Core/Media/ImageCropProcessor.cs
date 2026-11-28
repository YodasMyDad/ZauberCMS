using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using ImageResize.Core.Configuration;
using ImageResize.Core.Interfaces;
using ImageResize.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SkiaSharp;

namespace ZauberCMS.Core.Media;

/// <summary>
/// Cuts and resizes an image for a crop (Roadmap D242): the area of the coordinates, else the largest area of the
/// size's shape round the focal point, scaled to the size (never up unless <c>AllowUpscale</c>), with the image's EXIF
/// orientation applied first, as a browser shows it and as the editor chose the area. The copy is kept in the
/// resized-image cache in the image's own folder (<see cref="ResizedImageCache"/>, D63), so a permanent delete of the
/// image removes its crops too, and the cache's size limit counts them. One copy is made at a time per address, as
/// many at once as the server has processors, and a copy nobody waits for any more is not started.
/// </summary>
internal sealed class ImageCropProcessor(IImageCache cache, IOptions<ImageResizeOptions> options,
    ILogger<ImageCropProcessor> logger)
{
    /// <summary>
    /// The largest image the crop step decodes, in pixels (about 400 MB in memory): a small file can hold a huge
    /// image, and <c>MaxSourceBytes</c> only limits the file.
    /// </summary>
    internal const long MaxSourcePixels = 100_000_000;

    private readonly ResizedImageCache _cache = new(cache, options);
    private readonly ConcurrentDictionary<string, CropWork> _inProgress = new(StringComparer.Ordinal);

    // A decode holds the whole image in memory: at most one per processor at a time, the others wait their turn
    private readonly SemaphoreSlim _decodes = new(Environment.ProcessorCount, Environment.ProcessorCount);
    private long _cropsMade;

    /// <summary>How many copies this processor has made (for tests).</summary>
    internal long CropsMade => Interlocked.Read(ref _cropsMade);

    /// <summary>
    /// The cached copy of the image at <paramref name="relativePath"/> (its path under the web root) cut as asked,
    /// made when there is none.
    /// </summary>
    /// <exception cref="FileNotFoundException">There is no such image.</exception>
    /// <exception cref="UnauthorizedAccessException">The path leads out of the web root.</exception>
    /// <exception cref="InvalidOperationException">The file is too big, or is not an image this can read.</exception>
    public async Task<(string CachedPath, string ContentType)> EnsureCroppedAsync(string relativePath,
        ImageCropRequest request, CancellationToken cancellationToken)
    {
        var resizeOptions = options.Value;
        var originalPath = ResolveOriginalPath(resizeOptions, relativePath);
        var file = new FileInfo(originalPath);
        if (!file.Exists)
        {
            throw new FileNotFoundException("Original image not found", originalPath);
        }

        if (resizeOptions.MaxSourceBytes > 0 && file.Length > resizeOptions.MaxSourceBytes)
        {
            throw new InvalidOperationException($"Source image exceeds MaxSourceBytes ({resizeOptions.MaxSourceBytes} bytes)");
        }

        var signature = $"{file.LastWriteTimeUtc.Ticks}:{file.Length}";
        if (resizeOptions.HashOriginalContent)
        {
            await using var stream = file.OpenRead();
            signature += ":" + Convert.ToHexStringLower(await SHA256.HashDataAsync(stream, cancellationToken));
        }

        var cachedPath = _cache.GetCachedFilePath(relativePath,
            new ResizeOptions(request.Width, request.Height, request.Quality), $"{signature}|{request.CacheSignature()}");

        while (!await _cache.ExistsAsync(cachedPath, cancellationToken))
        {
            // Every request for the same copy waits for the one work making it. The work is not cancelled by a
            // visitor who leaves while others wait; when every one of them has left before it starts, it is dropped
            var work = _inProgress.GetOrAdd(cachedPath, path => new CropWork(this, originalPath, path, request));
            if (!work.TryJoin())
            {
                // Dropped as everyone left, and not out of the list yet: a new work for this request
                _inProgress.TryRemove(new KeyValuePair<string, CropWork>(cachedPath, work));
                continue;
            }

            try
            {
                await work.Task.WaitAsync(cancellationToken);
                break;
            }
            finally
            {
                work.Leave();
            }
        }

        return (cachedPath, ContentTypeOf(cachedPath));
    }

    private async Task CreateAsync(CropWork work, string originalPath, string cachedPath, ImageCropRequest request)
    {
        // Never synchronous, so the work is in the list before it can take itself out of it
        await Task.Yield();
        try
        {
            await _decodes.WaitAsync(work.Abandoned);
            try
            {
                work.Abandoned.ThrowIfCancellationRequested();
                if (await _cache.ExistsAsync(cachedPath, CancellationToken.None))
                {
                    return;
                }

                // Once started it runs to the end: the copy is there for the next visitor
                using var output = Crop(originalPath, request, options.Value);
                await _cache.WriteAtomicallyAsync(cachedPath, output, CancellationToken.None);
                Interlocked.Increment(ref _cropsMade);
                logger.LogDebug("Cropped {Original} to {Cached}", originalPath, cachedPath);
            }
            finally
            {
                _decodes.Release();
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException && !work.HasWaiters)
        {
            // A visitor who waits is told (the middleware logs it); with nobody left, this is the only trace
            logger.LogWarning(ex, "Cropping {Original} failed", originalPath);
            throw;
        }
        finally
        {
            // Done, failed or dropped, the next request starts afresh (a failure is not kept)
            _inProgress.TryRemove(new KeyValuePair<string, CropWork>(cachedPath, work));
        }
    }

    /// <summary>
    /// The making of one copy, shared by the requests that wait for it. It starts when the first one joins, and is
    /// dropped (before its decode starts) when the last one has left.
    /// </summary>
    private sealed class CropWork
    {
        private readonly Lazy<Task> _task;
        private readonly CancellationTokenSource _abandoned = new();
        private readonly Lock _lock = new();
        private int _waiters;

        public CropWork(ImageCropProcessor processor, string originalPath, string cachedPath, ImageCropRequest request) =>
            _task = new Lazy<Task>(() => processor.CreateAsync(this, originalPath, cachedPath, request));

        public Task Task => _task.Value;

        public CancellationToken Abandoned => _abandoned.Token;

        public bool HasWaiters
        {
            get
            {
                lock (_lock)
                {
                    return _waiters > 0;
                }
            }
        }

        public bool TryJoin()
        {
            lock (_lock)
            {
                if (_abandoned.IsCancellationRequested)
                {
                    return false;
                }

                _waiters++;
                return true;
            }
        }

        public void Leave()
        {
            lock (_lock)
            {
                if (--_waiters == 0 && !(_task.IsValueCreated && _task.Value.IsCompleted))
                {
                    _abandoned.Cancel();
                }
            }
        }
    }

    /// <summary>The cropped image, encoded as the original is (JPEG, PNG or WebP; any other kind becomes a PNG).</summary>
    internal static MemoryStream Crop(string originalPath, ImageCropRequest request, ImageResizeOptions resizeOptions)
    {
        // The file once, in native memory, and closed again before the decode
        SKData data;
        using (var file = File.OpenRead(originalPath))
        {
            data = SKData.Create(file) ?? throw new InvalidOperationException("Unable to read image");
        }

        using (data)
        {
            return Crop(data, request, resizeOptions);
        }
    }

    private static MemoryStream Crop(SKData data, ImageCropRequest request, ImageResizeOptions resizeOptions)
    {
        using var codec = SKCodec.Create(data) ?? throw new InvalidOperationException("Unable to decode image");
        var format = codec.EncodedFormat;
        using var image = DecodeUpright(codec);
        var area = CropArea(image.Width, image.Height, request);
        var (outputWidth, outputHeight) = OutputSize(area.Width, area.Height, request, resizeOptions.AllowUpscale);

        using var region = new SKBitmap();
        if (!image.ExtractSubset(region, area))
        {
            throw new InvalidOperationException("The crop area is outside the image");
        }

        using var resized = outputWidth == area.Width && outputHeight == area.Height
            ? null
            : region.Resize(new SKImageInfo(outputWidth, outputHeight, region.ColorType, region.AlphaType, region.ColorSpace),
                new SKSamplingOptions(SKCubicResampler.Mitchell))
              ?? throw new InvalidOperationException("Failed to resize image");

        using var result = SKImage.FromBitmap(resized ?? region);
        return Encode(result, format, request.Quality, resizeOptions).Output;
    }

    /// <summary>
    /// The image of <paramref name="codec"/> decoded and turned as its EXIF orientation says, as a browser shows it
    /// (the crop step, and the resizer for a turned photo: ZA-390). At most <see cref="MaxSourcePixels"/> pixels.
    /// </summary>
    /// <exception cref="InvalidOperationException">The image is too big, or cannot be decoded.</exception>
    internal static SKBitmap DecodeUpright(SKCodec codec)
    {
        var image = Decode(codec);
        // A turned image replaces the decoded one at once: two full-size bitmaps are held only while it is turned
        var turned = Orient(image, codec.EncodedOrigin);
        if (turned == null)
        {
            return image;
        }

        image.Dispose();
        return turned;
    }

    /// <summary>
    /// The image of <paramref name="codec"/> decoded as it is stored (not turned), to the platform's colour type, which
    /// every canvas draws to (a grey JPEG decodes to one it may not). At most <see cref="MaxSourcePixels"/> pixels.
    /// </summary>
    /// <exception cref="InvalidOperationException">The image is too big, or cannot be decoded.</exception>
    internal static SKBitmap Decode(SKCodec codec)
    {
        if ((long)codec.Info.Width * codec.Info.Height > MaxSourcePixels)
        {
            throw new InvalidOperationException($"Source image has more than {MaxSourcePixels} pixels ({codec.Info.Width} x {codec.Info.Height})");
        }

        var info = codec.Info.WithColorType(SKImageInfo.PlatformColorType)
            .WithAlphaType(codec.Info.AlphaType == SKAlphaType.Opaque ? SKAlphaType.Opaque : SKAlphaType.Premul);
        return SKBitmap.Decode(codec, info) ?? throw new InvalidOperationException("Unable to decode image");
    }

    /// <summary>
    /// <paramref name="image"/> written as the original (<paramref name="originalFormat"/>) is: JPEG and WebP at the
    /// quality (the site's default when none), PNG at the site's compression level; any other kind as a PNG, which
    /// SkiaSharp can write.
    /// </summary>
    internal static (MemoryStream Output, string ContentType) Encode(SKImage image, SKEncodedImageFormat originalFormat,
        int? quality, ImageResizeOptions resizeOptions)
    {
        var outputFormat = originalFormat is SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Webp
            ? originalFormat
            : SKEncodedImageFormat.Png;
        using var encoded = outputFormat == SKEncodedImageFormat.Png
            ? image.Encode(outputFormat, resizeOptions.PngCompressionLevel)
            : image.Encode(outputFormat, quality ?? resizeOptions.DefaultQuality);
        if (encoded == null)
        {
            throw new InvalidOperationException("Unable to encode the image");
        }

        var output = new MemoryStream();
        encoded.SaveTo(output);
        output.Position = 0;
        return (output, outputFormat switch
        {
            SKEncodedImageFormat.Jpeg => "image/jpeg",
            SKEncodedImageFormat.Webp => "image/webp",
            _ => "image/png"
        });
    }

    /// <summary>The area of the oriented image the crop takes, in whole pixels.</summary>
    internal static SKRectI CropArea(int imageWidth, int imageHeight, ImageCropRequest request)
    {
        // The coordinates first, then the shape of the size round the focal point, inside them
        double left = 0, top = 0, width = imageWidth, height = imageHeight;
        if (request.Coordinates is { } c)
        {
            left = c.X1 * imageWidth;
            top = c.Y1 * imageHeight;
            width = (1 - c.X1 - c.X2) * imageWidth;
            height = (1 - c.Y1 - c.Y2) * imageHeight;
        }

        if (request is { Width: { } w, Height: { } h })
        {
            // Inside an area chosen by hand the shape is taken from its centre (the editor keeps the crop's shape, so
            // this only trims rounding); otherwise round the focal point
            var (focalLeft, focalTop) = request.Coordinates == null ? (request.FocalLeft, request.FocalTop) : (0.5, 0.5);
            var fit = ImageCropMath.FocalArea(focalLeft, focalTop, (double)w / h, width, height);
            left += fit.Left * width;
            top += fit.Top * height;
            width *= fit.Width;
            height *= fit.Height;
        }

        var x = Math.Clamp((int)Math.Round(left), 0, imageWidth - 1);
        var y = Math.Clamp((int)Math.Round(top), 0, imageHeight - 1);
        var right = Math.Clamp((int)Math.Round(left + width), x + 1, imageWidth);
        var bottom = Math.Clamp((int)Math.Round(top + height), y + 1, imageHeight);
        return new SKRectI(x, y, right, bottom);
    }

    /// <summary>The size of the copy: the size asked for, or the area scaled to the one dimension asked for.</summary>
    internal static (int Width, int Height) OutputSize(int areaWidth, int areaHeight, ImageCropRequest request,
        bool allowUpscale)
    {
        var scale = request switch
        {
            { Width: { } w } => (double)w / areaWidth,
            { Height: { } h } => (double)h / areaHeight,
            _ => 1d
        };

        var capped = !allowUpscale && scale > 1;
        if (capped)
        {
            scale = 1;
        }

        // With both asked for, the area already has their shape: the copy is that size, or the area itself when that
        // is smaller and the image may not be made bigger
        return request is { Width: { } width, Height: { } height } && !capped
            ? (width, height)
            : (Math.Max(1, (int)Math.Round(areaWidth * scale)), Math.Max(1, (int)Math.Round(areaHeight * scale)));
    }

    /// <summary>The image turned as its EXIF orientation says (as a browser shows it); null when it needs no turn.</summary>
    internal static SKBitmap? Orient(SKBitmap bitmap, SKEncodedOrigin origin)
    {
        if (origin is SKEncodedOrigin.TopLeft or SKEncodedOrigin.Default)
        {
            return null;
        }

        var swap = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom
            or SKEncodedOrigin.LeftBottom;
        var width = swap ? bitmap.Height : bitmap.Width;
        var height = swap ? bitmap.Width : bitmap.Height;

        // Each maps a pixel of the stored image to where it is shown: x' = sx·x + kx·y + tx, y' = ky·x + sy·y + ty
        var matrix = origin switch
        {
            SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, width, 0, 1, 0, 0, 0, 1),
            SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, width, 0, -1, height, 0, 0, 1),
            SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, height, 0, 0, 1),
            SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightTop => new SKMatrix(0, -1, width, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, width, -1, 0, height, 0, 0, 1),
            SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, height, 0, 0, 1),
            _ => SKMatrix.Identity
        };

        var turned = new SKBitmap(new SKImageInfo(width, height, bitmap.ColorType, bitmap.AlphaType, bitmap.ColorSpace));
        using var canvas = new SKCanvas(turned);
        canvas.SetMatrix(matrix);
        canvas.DrawBitmap(bitmap, 0, 0);
        canvas.Flush();
        return turned;
    }

    private static string ResolveOriginalPath(ImageResizeOptions resizeOptions, string relativePath)
    {
        // As ImageResize resolves it: under the web root, never out of it
        var webRoot = Path.GetFullPath(resizeOptions.WebRoot);
        var fullPath = Path.GetFullPath(Path.Combine(webRoot, relativePath));
        var root = webRoot.EndsWith(Path.DirectorySeparatorChar) ? webRoot : webRoot + Path.DirectorySeparatorChar;
        if (!fullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Path traversal attempt detected");
        }

        return fullPath;
    }

    /// <summary>The entity tag of a cached copy: its path, length and time, as ImageResize makes one.</summary>
    internal static string ETagOf(string cachedPath)
    {
        var file = new FileInfo(cachedPath);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{file.FullName}|{file.Length}|{file.LastWriteTimeUtc.Ticks}"));
        return $"\"{Convert.ToHexStringLower(hash, 0, 16)}\"";
    }

    /// <summary>The type of a cached copy, from its first bytes (a GIF's crop is a PNG in a file named .gif).</summary>
    internal static string ContentTypeOf(string cachedPath)
    {
        Span<byte> head = stackalloc byte[12];
        int read;
        using (var stream = File.OpenRead(cachedPath))
        {
            read = stream.ReadAtLeast(head, head.Length, throwOnEndOfStream: false);
        }

        head = head[..read];
        if (head is [0xFF, 0xD8, 0xFF, ..])
        {
            return "image/jpeg";
        }

        if (head.Length >= 12 && head[..4].SequenceEqual("RIFF"u8) && head[8..12].SequenceEqual("WEBP"u8))
        {
            return "image/webp";
        }

        return "image/png";
    }
}
