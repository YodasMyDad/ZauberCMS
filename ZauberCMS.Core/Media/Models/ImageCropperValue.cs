using System.Text.Json;
using System.Text.Json.Serialization;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Services;

namespace ZauberCMS.Core.Media.Models;

/// <summary>
/// The value of the Image Cropper property editor (Roadmap D240, D241): an image from the media library, its focal
/// point and the named crops its settings define, with the area an editor chose by hand for a crop. The stored image
/// is never changed: a crop is data, and the image is cut and resized when it is served (D156), as Umbraco's Image
/// Cropper does. Stored as JSON in the shape of Umbraco's image cropper value, with the media item's id added:
/// <c>{"mediaId":"…","src":"media/…/photo.jpg","focalPoint":{"left":0.5,"top":0.3},
/// "crops":[{"alias":"banner","width":1200,"height":400,"coordinates":{"x1":0,"y1":0.1,"x2":0,"y2":0.4}}]}</c>.
/// Read a stored value with <see cref="Parse"/> (or <c>content.GetImageCropper(alias)</c>), which never throws.
/// </summary>
public class ImageCropperValue
{
    /// <summary>The alias of the built-in Image Cropper property editor.</summary>
    public const string EditorAlias = "ZauberCMS.ImageCropper";

    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>The media item the image is (picked from the media library).</summary>
    [JsonPropertyName("mediaId")]
    public Guid? MediaId { get; set; }

    /// <summary>
    /// The image's address as the media item had it when the value was written (<c>media/…/photo.jpg</c>, read against
    /// the page's base address). <c>content.GetImageCropperAsync</c> replaces it with the media item's address now.
    /// </summary>
    [JsonPropertyName("src")]
    public string? Src { get; set; }

    /// <summary>The point of the image that a crop keeps in view; none is the centre.</summary>
    [JsonPropertyName("focalPoint")]
    public ImageCropperFocalPoint? FocalPoint { get; set; }

    /// <summary>The named crops, each with the area an editor chose, when they chose one.</summary>
    [JsonPropertyName("crops")]
    public List<ImageCropperCrop> Crops { get; set; } = [];

    /// <summary>The media item, when it was loaded with the value (<c>content.GetImageCropperAsync</c>); not stored.</summary>
    [JsonIgnore]
    public Media? Media { get; set; }

    /// <summary>Whether there is an image.</summary>
    [JsonIgnore]
    public bool HasImage => !string.IsNullOrWhiteSpace(Src);

    /// <summary>Whether a focal point other than the centre is set.</summary>
    public bool HasFocalPoint() => FocalPoint is { } point && (point.Left != 0.5m || point.Top != 0.5m);

    /// <summary>The crop with this alias (the first crop when the alias is empty), or null.</summary>
    public ImageCropperCrop? GetCrop(string? alias) =>
        string.IsNullOrWhiteSpace(alias)
            ? Crops.FirstOrDefault()
            : Crops.FirstOrDefault(c => string.Equals(c.Alias, alias, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// The address of the image cut to the crop <paramref name="alias"/> at its width and height: the area chosen for
    /// it by hand, else the largest area of its shape round the focal point. Null when there is no image or no crop of
    /// that alias. <paramref name="urlGenerator"/> writes the address; null is the site's registered
    /// <see cref="IImageUrlGenerator"/> in a request or circuit (Roadmap D256), else ZauberCMS's resizer
    /// (<see cref="ImageResizeUrlGenerator.Default"/>).
    /// </summary>
    public string? GetCropUrl(string alias, IImageUrlGenerator? urlGenerator = null, int? quality = null)
    {
        var crop = GetCrop(alias);
        if (crop == null || !HasImage)
        {
            return null;
        }

        return (urlGenerator ?? ImageUrlGeneratorScope.Current).GetImageUrl(new ImageUrlOptions
        {
            ImageUrl = Src,
            Width = crop.Width > 0 ? crop.Width : null,
            Height = crop.Height > 0 ? crop.Height : null,
            Quality = quality,
            Mode = ImageCropMode.Crop,
            Crop = crop.Coordinates is { IsValid: true } ? crop.Coordinates : null,
            FocalPoint = crop.Coordinates is { IsValid: true } || !HasFocalPoint() ? null : FocalPoint
        });
    }

    /// <summary>
    /// The address of the image cut to <paramref name="width"/> × <paramref name="height"/> round the focal point (a
    /// size no crop defines: a thumbnail, a size for <c>srcset</c>). Null when there is no image.
    /// </summary>
    public string? GetCropUrl(int width, int height, IImageUrlGenerator? urlGenerator = null, int? quality = null)
    {
        if (!HasImage)
        {
            return null;
        }

        return (urlGenerator ?? ImageUrlGeneratorScope.Current).GetImageUrl(new ImageUrlOptions
        {
            ImageUrl = Src,
            Width = width,
            Height = height,
            Quality = quality,
            Mode = ImageCropMode.Crop,
            FocalPoint = HasFocalPoint() ? FocalPoint : null
        });
    }

    /// <summary>
    /// The area of the image a crop shows, as fractions of an image of <paramref name="imageWidth"/> ×
    /// <paramref name="imageHeight"/> pixels as it is shown (turned as its EXIF orientation says): the area chosen for
    /// it by hand (trimmed to the crop's shape round its centre, when the crop's size changed since), else the largest
    /// area of the crop's shape round the focal point, as the image is cut when it is served. The whole image (or the
    /// area as stored) when a size is not known.
    /// </summary>
    public ImageCropperCropCoordinates GetCropArea(ImageCropperCrop crop, double imageWidth, double imageHeight)
    {
        ArgumentNullException.ThrowIfNull(crop);
        var known = crop.Width > 0 && crop.Height > 0 && imageWidth > 0 && imageHeight > 0;
        if (crop.Coordinates is { IsValid: true } coordinates)
        {
            if (!known)
            {
                return coordinates;
            }

            // An area of another shape (the crop's size changed after it was chosen) is trimmed to the crop's shape
            // round its centre, as the crop step trims it
            var width = (double)coordinates.Width;
            var height = (double)coordinates.Height;
            var fit = ImageCropMath.FocalArea(0.5, 0.5, (double)crop.Width / crop.Height, width * imageWidth,
                height * imageHeight);
            return fit is { Width: >= 0.9999, Height: >= 0.9999 }
                ? coordinates
                : ImageCropperCropCoordinates.FromArea((double)coordinates.X1 + fit.Left * width,
                    (double)coordinates.Y1 + fit.Top * height, fit.Width * width, fit.Height * height);
        }

        if (!known)
        {
            return new ImageCropperCropCoordinates();
        }

        var area = ImageCropMath.FocalArea((double)(FocalPoint?.Left ?? 0.5m), (double)(FocalPoint?.Top ?? 0.5m),
            (double)crop.Width / crop.Height, imageWidth, imageHeight);
        return ImageCropperCropCoordinates.FromArea(area.Left, area.Top, area.Width, area.Height);
    }

    /// <summary>
    /// Makes the crops the ones <paramref name="settings"/> define, in their order and at their sizes, keeping the
    /// area an editor chose for a crop of the same alias, as Umbraco applies its data type's crops to a value. A
    /// crop the settings no longer have is left out. Returns this value.
    /// </summary>
    public ImageCropperValue ApplySettings(ImageCropperSettings? settings)
    {
        var crops = new List<ImageCropperCrop>();
        foreach (var definition in settings?.Crops ?? [])
        {
            if (string.IsNullOrWhiteSpace(definition.Alias) ||
                crops.Any(c => string.Equals(c.Alias, definition.Alias, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            crops.Add(new ImageCropperCrop
            {
                Alias = definition.Alias,
                Width = definition.Width,
                Height = definition.Height,
                Coordinates = GetCrop(definition.Alias)?.Coordinates
            });
        }

        Crops = crops;
        return this;
    }

    /// <summary>
    /// Reads a stored value and never throws: empty or unreadable is an empty value; a media picker's value (a JSON
    /// array of ids, or one id: the property's editor was a Media Picker) is that image with no crops; any other text
    /// is the image's address (as Umbraco reads one). Focal points and coordinates outside the image are dropped.
    /// </summary>
    public static ImageCropperValue Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return new ImageCropperValue();
        }

        var text = value.Trim();
        if (text.StartsWith('{'))
        {
            try
            {
                return (JsonSerializer.Deserialize<ImageCropperValue>(text, ReadOptions) ?? new ImageCropperValue())
                    .Normalise();
            }
            catch (JsonException)
            {
                return new ImageCropperValue();
            }
        }

        if (text.StartsWith('[') || Guid.TryParse(text, out _))
        {
            var ids = text.ToPickerIds();
            return new ImageCropperValue { MediaId = ids.Count == 0 ? null : ids[0] };
        }

        return new ImageCropperValue { Src = text };
    }

    /// <summary>The value as the editor stores it (empty when there is no image).</summary>
    public string ToJson() =>
        HasImage || MediaId != null ? JsonSerializer.Serialize(this, WriteOptions) : string.Empty;

    private ImageCropperValue Normalise()
    {
        Crops = (Crops ?? []).Where(c => c != null && !string.IsNullOrWhiteSpace(c.Alias)).ToList();
        foreach (var crop in Crops)
        {
            if (crop.Coordinates is { IsValid: false })
            {
                crop.Coordinates = null;
            }
        }

        if (FocalPoint is { } point && (point.Left is < 0 or > 1 || point.Top is < 0 or > 1))
        {
            FocalPoint = null;
        }

        return this;
    }
}

/// <summary>The focal point of an image, as fractions of its width and height from its top left corner.</summary>
public class ImageCropperFocalPoint
{
    /// <summary>From the left edge, 0 to 1.</summary>
    [JsonPropertyName("left")]
    public decimal Left { get; set; } = 0.5m;

    /// <summary>From the top edge, 0 to 1.</summary>
    [JsonPropertyName("top")]
    public decimal Top { get; set; } = 0.5m;
}

/// <summary>A named crop of an image: its size, and the area an editor chose for it, if they chose one.</summary>
public class ImageCropperCrop
{
    /// <summary>The crop's alias, as its settings name it (<c>banner</c>).</summary>
    [JsonPropertyName("alias")]
    public string? Alias { get; set; }

    /// <summary>The width of the image the crop gives, in pixels.</summary>
    [JsonPropertyName("width")]
    public int Width { get; set; }

    /// <summary>The height of the image the crop gives, in pixels.</summary>
    [JsonPropertyName("height")]
    public int Height { get; set; }

    /// <summary>The area chosen by hand; none follows the focal point.</summary>
    [JsonPropertyName("coordinates")]
    public ImageCropperCropCoordinates? Coordinates { get; set; }
}

/// <summary>
/// An area of an image as Umbraco stores a crop's coordinates: <see cref="X1"/> and <see cref="Y1"/> are the fractions
/// of the width and height from the left and top edges to the area, <see cref="X2"/> and <see cref="Y2"/> the
/// fractions from the right and bottom edges to it (so the whole image is 0, 0, 0, 0).
/// </summary>
public class ImageCropperCropCoordinates
{
    /// <summary>From the left edge to the area, 0 to 1.</summary>
    [JsonPropertyName("x1")]
    public decimal X1 { get; set; }

    /// <summary>From the top edge to the area, 0 to 1.</summary>
    [JsonPropertyName("y1")]
    public decimal Y1 { get; set; }

    /// <summary>From the right edge to the area, 0 to 1.</summary>
    [JsonPropertyName("x2")]
    public decimal X2 { get; set; }

    /// <summary>From the bottom edge to the area, 0 to 1.</summary>
    [JsonPropertyName("y2")]
    public decimal Y2 { get; set; }

    /// <summary>The fraction of the image's width the area takes.</summary>
    [JsonIgnore]
    public decimal Width => 1 - X1 - X2;

    /// <summary>The fraction of the image's height the area takes.</summary>
    [JsonIgnore]
    public decimal Height => 1 - Y1 - Y2;

    /// <summary>Each fraction is 0 to 1 and an area is left (all four 0 is the whole image, and valid).</summary>
    [JsonIgnore]
    public bool IsValid =>
        X1 is >= 0 and <= 1 && Y1 is >= 0 and <= 1 && X2 is >= 0 and <= 1 && Y2 is >= 0 and <= 1 &&
        Width > 0 && Height > 0;

    /// <summary>The coordinates of an area given by its left, top, width and height as fractions (rounded to 4 places).</summary>
    public static ImageCropperCropCoordinates FromArea(double left, double top, double width, double height)
    {
        var x1 = Round(left);
        var y1 = Round(top);
        return new ImageCropperCropCoordinates
        {
            X1 = x1,
            Y1 = y1,
            X2 = Math.Max(0, 1 - x1 - Round(width)),
            Y2 = Math.Max(0, 1 - y1 - Round(height))
        };
    }

    private static decimal Round(double fraction) =>
        Math.Round((decimal)Math.Clamp(fraction, 0, 1), 4, MidpointRounding.AwayFromZero);
}
