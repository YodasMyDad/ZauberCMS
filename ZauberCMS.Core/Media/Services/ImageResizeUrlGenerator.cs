using System.Globalization;
using System.Text;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Models;

namespace ZauberCMS.Core.Media.Services;

/// <summary>
/// The default <see cref="IImageUrlGenerator"/> (Roadmap D243): the query string ZauberCMS's resizer serves.
/// <c>width</c>, <c>height</c> and <c>quality</c> fit the image inside the size (ImageResize); a crop adds
/// <c>rmode=crop</c> and, as Umbraco's <c>GetCropUrl</c> writes them, <c>cc=x1,y1,x2,y2</c> (an area chosen by hand)
/// or <c>rxy=left,top</c> (the focal point), which ZauberCMS's crop step serves (D242). The address stays as the media
/// item has it, relative to the page's base address, so it keeps a path base (D101). With
/// <c>Zauber:ImageResize:HmacSecretKey</c> set, the instance the site registers signs each address it writes with
/// <c>hmac</c>, which the server asks for (ZP-081, D255).
/// </summary>
public class ImageResizeUrlGenerator : IImageUrlGenerator
{
    /// <summary>
    /// An instance that signs nothing: the crop helpers' last resort outside a request or circuit (where they use the
    /// site's registered generator, D256).
    /// </summary>
    public static readonly ImageResizeUrlGenerator Default = new();

    private readonly byte[]? _signingKey;

    /// <summary>
    /// A generator that signs nothing (code with no settings). A subclass a site registers calls the other
    /// constructor, or the addresses it writes are refused while <c>Zauber:ImageResize:HmacSecretKey</c> is set (a
    /// start-up warning says so).
    /// </summary>
    public ImageResizeUrlGenerator()
    {
    }

    /// <summary>The site's generator: it signs what it writes when <c>Zauber:ImageResize:HmacSecretKey</c> is set.</summary>
    [Microsoft.Extensions.DependencyInjection.ActivatorUtilitiesConstructor]
    public ImageResizeUrlGenerator(Microsoft.Extensions.Options.IOptions<Settings.ZauberSettings> settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _signingKey = ImageUrlSignature.KeyFrom(settings.Value.ImageResize.HmacSecretKey);
    }

    /// <inheritdoc />
    public virtual string? GetImageUrl(ImageUrlOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (string.IsNullOrWhiteSpace(options.ImageUrl))
        {
            return null;
        }

        var query = new List<string>();
        if (options.Mode == ImageCropMode.Crop)
        {
            if (options.Crop is { IsValid: true } crop)
            {
                query.Add($"{ImageCropQuery.Coordinates}={Number(crop.X1)},{Number(crop.Y1)},{Number(crop.X2)},{Number(crop.Y2)}");
            }
            else if (options.FocalPoint is { } focalPoint)
            {
                query.Add($"{ImageCropQuery.FocalPoint}={Number(focalPoint.Left)},{Number(focalPoint.Top)}");
            }

            query.Add($"{ImageCropQuery.Mode}={ImageCropQuery.CropMode}");
        }

        if (options.Width is { } width)
        {
            query.Add($"{ImageCropQuery.Width}={width.ToString(CultureInfo.InvariantCulture)}");
        }

        if (options.Height is { } height)
        {
            query.Add($"{ImageCropQuery.Height}={height.ToString(CultureInfo.InvariantCulture)}");
        }

        if (options.Quality is { } quality)
        {
            query.Add($"{ImageCropQuery.Quality}={quality.ToString(CultureInfo.InvariantCulture)}");
        }

        return Sign(AppendQuery(options.ImageUrl.Trim(), query));
    }

    /// <summary>Whether this generator signs the addresses it writes.</summary>
    internal bool Signs => _signingKey != null;

    /// <summary>
    /// <paramref name="url"/> with its signature when this generator signs and the address asks the server to cut or
    /// size the image (D255); unchanged otherwise. A subclass that writes its own query for ZauberCMS's resizer signs it
    /// with this.
    /// </summary>
    protected string Sign(string url)
    {
        ArgumentNullException.ThrowIfNull(url);
        return _signingKey == null ? url : ImageUrlSignature.Sign(_signingKey, url);
    }

    /// <summary>A fraction as the crop step reads it: invariant, at most four places, no trailing zeros.</summary>
    protected static string Number(decimal value) =>
        Math.Round(Math.Clamp(value, 0, 1), 4, MidpointRounding.AwayFromZero)
            .ToString("0.####", CultureInfo.InvariantCulture);

    private static string AppendQuery(string url, List<string> query)
    {
        if (query.Count == 0)
        {
            return url;
        }

        // A fragment stays at the end; a query the address already has is kept
        var hash = url.IndexOf('#', StringComparison.Ordinal);
        var fragment = hash >= 0 ? url[hash..] : string.Empty;
        var address = hash >= 0 ? url[..hash] : url;
        var separator = !address.Contains('?', StringComparison.Ordinal) ? "?" : address.EndsWith('?') || address.EndsWith('&') ? "" : "&";
        return new StringBuilder(address).Append(separator).AppendJoin('&', query).Append(fragment).ToString();
    }
}

/// <summary>The query string names of ZauberCMS's resizer and crop step (Roadmap D242).</summary>
internal static class ImageCropQuery
{
    public const string Width = "width";
    public const string Height = "height";
    public const string Quality = "quality";
    public const string Mode = "rmode";
    public const string CropMode = "crop";
    public const string FocalPoint = "rxy";
    public const string Coordinates = "cc";
}
