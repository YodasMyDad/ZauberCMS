using ImageResize.Core.Codecs;
using ImageResize.Core.Configuration;
using ImageResize.Core.Interfaces;
using ImageResize.Models;
using Microsoft.Extensions.Options;
using SkiaSharp;

namespace ZauberCMS.Core.Media;

/// <summary>
/// ImageResize's codec with the image's EXIF orientation applied (ZA-390, Roadmap D250). ImageResize decodes with
/// <c>SKBitmap.Decode</c>, which does not turn the image, and writes no EXIF, so a resized copy of a phone photo stored
/// on its side was shown on its side while the browser shows the original upright. An image that needs no turn goes
/// to ImageResize's codec as it did; a turned one is decoded and turned as the crop step turns it (D242), fitted inside
/// the size as ImageResize fits an image, scaled with its Mitchell filter and written as the original's kind (any kind
/// SkiaSharp cannot write as a PNG). The probe gives the size as shown, so an upload stores the width and height a
/// visitor sees, and an upload over <c>MaxImageSizeInPixels</c> is fitted and stored the right way round.
/// </summary>
internal sealed class OrientingImageCodec(IImageCodec inner, IOptions<ImageResizeOptions> options) : IImageCodec
{
    /// <summary>
    /// Added to the source signature of the resizer's copies, so a copy made before ZA-390 (of a turned photo, on its
    /// side) is never served again; it stays in its image's folder until the image goes (D63) or the cache's size limit
    /// removes it. The crop step's copies were always turned and keep their names.
    /// </summary>
    internal const string CopyVersion = "|upright";

    /// <summary>
    /// The codec the resizer uses: ImageResize's own, turned; a codec a site registered instead of it is the site's,
    /// and is used as it is.
    /// </summary>
    internal static IImageCodec For(IImageCodec registered, IOptions<ImageResizeOptions> options) =>
        registered is SkiaCodec ? new OrientingImageCodec(registered, options) : registered;

    // A turned photo is decoded whole: at most one per processor at a time, as the crop step's decodes (ZA-394, ZA-403)
    private readonly SemaphoreSlim _decodes = new(Environment.ProcessorCount, Environment.ProcessorCount);

    /// <inheritdoc />
    public async Task<(int Width, int Height, string ContentType)> ProbeAsync(Stream input,
        CancellationToken ct = default)
    {
        var (stream, owned) = await SeekableAsync(input, options.Value.MaxSourceBytes, ct);
        try
        {
            CheckLength(stream);
            var swaps = Swaps(ReadOrigin(stream));
            var (width, height, contentType) = await inner.ProbeAsync(stream, ct);
            return swaps ? (height, width, contentType) : (width, height, contentType);
        }
        finally
        {
            if (owned)
            {
                await stream.DisposeAsync();
            }
        }
    }

    /// <inheritdoc />
    public async Task<(Stream Output, string ContentType, int OutW, int OutH)> ResizeAsync(Stream input,
        string? originalContentType, ResizeOptions resizeOptions, CancellationToken ct = default)
    {
        var (stream, owned) = await SeekableAsync(input, options.Value.MaxSourceBytes, ct);
        try
        {
            // Before the header is read: SkiaSharp reads a whole WebP to find its orientation (ZA-404)
            CheckLength(stream);
            return Turns(ReadOrigin(stream))
                ? await ResizeTurnedAsync(stream, resizeOptions, ct)
                : await inner.ResizeAsync(stream, originalContentType, resizeOptions, ct);
        }
        finally
        {
            if (owned)
            {
                await stream.DisposeAsync();
            }
        }
    }

    private async Task<(Stream Output, string ContentType, int OutW, int OutH)> ResizeTurnedAsync(Stream input,
        ResizeOptions resizeOptions, CancellationToken ct)
    {
        var settings = options.Value;
        // The file once in native memory; the managed copy is let go before the decode
        SKData data;
        using (var file = await CopyAsync(input, settings.MaxSourceBytes, ct))
        {
            data = SKData.CreateCopy(file.GetBuffer(), (ulong)file.Length);
        }

        using (data)
        {
            await _decodes.WaitAsync(ct);
            try
            {
                return Resize(data, resizeOptions, settings);
            }
            finally
            {
                _decodes.Release();
            }
        }
    }

    // Decoded as stored, scaled to the size it fits as shown, then the small copy turned: one full-size bitmap only
    private static (Stream Output, string ContentType, int OutW, int OutH) Resize(SKData data,
        ResizeOptions resizeOptions, ImageResizeOptions settings)
    {
        using var codec = SKCodec.Create(data) ?? throw new InvalidOperationException("Unable to decode image");
        var format = codec.EncodedFormat;
        var origin = codec.EncodedOrigin;
        var swaps = Swaps(origin);
        using var image = ImageCropProcessor.Decode(codec);
        var (shownWidth, shownHeight) = swaps ? (image.Height, image.Width) : (image.Width, image.Height);
        var (width, height) = Fit(shownWidth, shownHeight, resizeOptions.Width, resizeOptions.Height,
            settings.AllowUpscale);
        var (storedWidth, storedHeight) = swaps ? (height, width) : (width, height);

        using var resized = storedWidth == image.Width && storedHeight == image.Height
            ? null
            : image.Resize(new SKImageInfo(storedWidth, storedHeight, image.ColorType, image.AlphaType, image.ColorSpace),
                  new SKSamplingOptions(SKCubicResampler.Mitchell))
              ?? throw new InvalidOperationException("Failed to resize image");
        using var turned = ImageCropProcessor.Orient(resized ?? image, origin)
                           ?? throw new InvalidOperationException("The image needs no turn");
        using var result = SKImage.FromBitmap(turned);
        var (output, contentType) = ImageCropProcessor.Encode(result, format, resizeOptions.Quality, settings);
        return (output, contentType, width, height);
    }

    // ImageResize's limit on the file, before anything of it is read
    private void CheckLength(Stream stream)
    {
        var maxBytes = options.Value.MaxSourceBytes;
        if (maxBytes > 0 && stream.Length - stream.Position > maxBytes)
        {
            throw new InvalidOperationException($"Source image exceeds MaxSourceBytes ({maxBytes} bytes).");
        }
    }

    /// <summary>The size an image is fitted to, as ImageResize's codec works it out (inside the size, never bigger
    /// unless upscaling is on).</summary>
    internal static (int Width, int Height) Fit(int sourceWidth, int sourceHeight, int? width, int? height,
        bool allowUpscale)
    {
        var scaleWidth = width.HasValue ? (double)width.Value / sourceWidth : double.PositiveInfinity;
        var scaleHeight = height.HasValue ? (double)height.Value / sourceHeight : double.PositiveInfinity;
        var scale = Math.Min(scaleWidth, scaleHeight);
        if (double.IsInfinity(scale))
        {
            // Neither asked for: the image's own size
            scale = 1;
        }

        if (!allowUpscale)
        {
            scale = Math.Min(scale, 1.0);
        }

        return (Math.Max(1, (int)Math.Round(sourceWidth * scale)), Math.Max(1, (int)Math.Round(sourceHeight * scale)));
    }

    /// <summary>The orientation an image's EXIF gives (read from its header only); the stream is left where it was.</summary>
    private static SKEncodedOrigin ReadOrigin(Stream stream)
    {
        var start = stream.Position;
        try
        {
            using var managed = new SKManagedStream(stream, disposeManagedStream: false);
            using var codec = SKCodec.Create(managed);
            return codec?.EncodedOrigin ?? SKEncodedOrigin.TopLeft;
        }
        finally
        {
            stream.Position = start;
        }
    }

    private static bool Turns(SKEncodedOrigin origin) =>
        origin is not (SKEncodedOrigin.TopLeft or SKEncodedOrigin.Default);

    private static bool Swaps(SKEncodedOrigin origin) =>
        origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom
            or SKEncodedOrigin.LeftBottom;

    // The resizer passes a file and an upload a buffered copy, both seekable; anything else (a remote store's
    // stream, ZA-440) is read into memory first, no further than ImageResize's MaxSourceBytes
    private static async Task<(Stream Stream, bool Owned)> SeekableAsync(Stream input, long maxBytes,
        CancellationToken ct) =>
        input.CanSeek ? (input, false) : (await CopyAsync(input, maxBytes, ct), true);

    private static async Task<MemoryStream> CopyAsync(Stream input, long maxBytes, CancellationToken ct)
    {
        if (maxBytes > 0 && input.CanSeek && input.Length - input.Position > maxBytes)
        {
            throw new InvalidOperationException($"Source image exceeds MaxSourceBytes ({maxBytes} bytes).");
        }

        var copy = new MemoryStream();
        try
        {
            var buffer = new byte[81920];
            int read;
            while ((read = await input.ReadAsync(buffer, ct)) > 0)
            {
                if (maxBytes > 0 && copy.Length + read > maxBytes)
                {
                    throw new InvalidOperationException($"Source image exceeds MaxSourceBytes ({maxBytes} bytes).");
                }

                copy.Write(buffer, 0, read);
            }

            copy.Position = 0;
            return copy;
        }
        catch
        {
            await copy.DisposeAsync();
            throw;
        }
    }
}
