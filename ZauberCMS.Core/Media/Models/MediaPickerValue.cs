using System.Text.Json;
using System.Text.Json.Serialization;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Media.Interfaces;

namespace ZauberCMS.Core.Media.Models;

/// <summary>
/// A Media Picker's stored value (Roadmap D30, D251): the picked media items in the order the editor chose, each with
/// the focal point and crop areas an editor set for it there, when the picker's settings allow them (Umbraco's Media
/// Picker 3 "local crops"). Two shapes are stored: the JSON array of ids (<c>["…","…"]</c>) while no pick has a focal
/// point or an area of its own, as every picker wrote before; and, once one has, Umbraco's array of picked items
/// (<c>[{"mediaKey":"…","focalPoint":{"left":0.3,"top":0.6},"crops":[{"alias":"banner","width":1200,"height":400,
/// "coordinates":{…}}]}]</c>). <see cref="Parse"/> reads both, a bare id (before D30), Umbraco's value and an Image
/// Cropper's value (one pick), and never throws; <see cref="PickerValueExtensions.ToPickerIds"/> reads the ids of either shape.
/// </summary>
public static class MediaPickerValue
{
    /// <summary>The alias of the built-in Media Picker property editor.</summary>
    public const string EditorAlias = "ZauberCMS.MediaPicker";

    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>
    /// The picked items of a stored value, in stored order, without empty or repeated ids (the first pick of an id is
    /// kept). Empty or unreadable is no item; a focal point or area outside the image is dropped.
    /// </summary>
    public static List<MediaPickerItem> Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        var text = value.Trim();
        if (Guid.TryParse(text, out var single))
        {
            return single == Guid.Empty ? [] : [new MediaPickerItem { MediaId = single }];
        }

        if (text.StartsWith('{'))
        {
            // An Image Cropper's value (the property's editor was changed, as D241 reads a picker's): its image as one
            // pick, with its focal point and areas
            var cropper = ImageCropperValue.Parse(text);
            return cropper.MediaId is { } mediaId && mediaId != Guid.Empty
                ? [new MediaPickerItem
                {
                    MediaId = mediaId, FocalPoint = cropper.FocalPoint,
                    Crops = cropper.Crops.Where(c => c.Coordinates != null).ToList()
                }]
                : [];
        }

        List<JsonElement>? elements;
        try
        {
            elements = JsonSerializer.Deserialize<List<JsonElement>>(text);
        }
        catch (JsonException)
        {
            return [];
        }

        var items = new List<MediaPickerItem>();
        foreach (var element in elements ?? [])
        {
            var item = Read(element);
            if (item != null && item.MediaId != Guid.Empty && items.All(i => i.MediaId != item.MediaId))
            {
                items.Add(item.Normalise());
            }
        }

        return items;
    }

    /// <summary>
    /// The value a Media Picker stores for <paramref name="items"/>: empty when there are none; the JSON array of ids
    /// while none has a focal point or area of its own (so a picker that uses no crops stores what it always did);
    /// else the array of picked items, each with its own focal point and the crops given an area.
    /// </summary>
    public static string ToJson(IEnumerable<MediaPickerItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        var list = new List<MediaPickerItem>();
        foreach (var item in items)
        {
            if (item != null && item.MediaId != Guid.Empty && list.All(i => i.MediaId != item.MediaId))
            {
                list.Add(item);
            }
        }

        if (list.Count == 0)
        {
            return string.Empty;
        }

        if (!list.Any(i => i.HasLocalCrops))
        {
            return list.Select(i => i.MediaId).ToPickerValue();
        }

        return JsonSerializer.Serialize(list.Select(i => new MediaPickerItem
        {
            MediaId = i.MediaId,
            FocalPoint = i.FocalPoint,
            Crops = i.Crops.Where(c => !string.IsNullOrWhiteSpace(c.Alias) && c.Coordinates is { IsValid: true }).ToList()
        }), WriteOptions);
    }

    private static MediaPickerItem? Read(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.String:
                return Guid.TryParse(element.GetString(), out var id) ? new MediaPickerItem { MediaId = id } : null;
            case JsonValueKind.Object:
                try
                {
                    var item = element.Deserialize<MediaPickerItem>(ReadOptions);
                    if (item != null && item.MediaId == Guid.Empty &&
                        element.TryGetProperty("mediaId", out var mediaId) && mediaId.TryGetGuid(out var other))
                    {
                        // Written by hand or by an import with ZauberCMS's name for it
                        item.MediaId = other;
                    }

                    return item;
                }
                catch (JsonException)
                {
                    return null;
                }
            default:
                return null;
        }
    }
}

/// <summary>
/// One pick of a Media Picker (Roadmap D251): the media item, and the focal point and crop areas an editor set for it
/// in the picker (none: the media item's own focal point, D252, and areas round it).
/// </summary>
public class MediaPickerItem
{
    /// <summary>The picked media item (stored as <c>mediaKey</c>, Umbraco's name).</summary>
    [JsonPropertyName("mediaKey")]
    public Guid MediaId { get; set; }

    /// <summary>The focal point set for this pick; none follows the media item's own.</summary>
    [JsonPropertyName("focalPoint")]
    public ImageCropperFocalPoint? FocalPoint { get; set; }

    /// <summary>The crops given an area for this pick, by alias; the picker's settings give the rest.</summary>
    [JsonPropertyName("crops")]
    public List<ImageCropperCrop> Crops { get; set; } = [];

    /// <summary>Whether the pick has a focal point or an area of its own.</summary>
    [JsonIgnore]
    public bool HasLocalCrops => FocalPoint != null || Crops.Any(c => c.Coordinates is { IsValid: true });

    /// <summary>
    /// The pick as an Image Cropper value of <paramref name="media"/>: its address now, the pick's focal point (when
    /// <paramref name="settings"/> allow one) else the media item's own, and the crops the settings define with the
    /// areas set for this pick (as Umbraco applies a Media Picker's configuration to a pick). Without settings, the
    /// crops as stored.
    /// </summary>
    public ImageCropperValue ToCropperValue(Media media, MediaPickerCropSettings? settings)
    {
        ArgumentNullException.ThrowIfNull(media);
        var local = settings == null || settings.EnableLocalFocalPoint ? FocalPoint : null;
        var value = new ImageCropperValue
        {
            MediaId = media.Id,
            Src = media.Url,
            Media = media,
            FocalPoint = Copy(local ?? media.GetFocalPoint()),
            Crops = Crops.Select(c => new ImageCropperCrop
            {
                Alias = c.Alias, Width = c.Width, Height = c.Height,
                Coordinates = c.Coordinates is { IsValid: true } area
                    ? new ImageCropperCropCoordinates { X1 = area.X1, Y1 = area.Y1, X2 = area.X2, Y2 = area.Y2 }
                    : null
            }).ToList()
        };

        return settings == null ? value : value.ApplySettings(new ImageCropperSettings { Crops = settings.Crops });
    }

    internal MediaPickerItem Normalise()
    {
        Crops = (Crops ?? []).Where(c => c != null && !string.IsNullOrWhiteSpace(c.Alias)).ToList();
        foreach (var crop in Crops.Where(c => c.Coordinates is { IsValid: false }))
        {
            crop.Coordinates = null;
        }

        if (FocalPoint is { } point && (point.Left is < 0 or > 1 || point.Top is < 0 or > 1))
        {
            FocalPoint = null;
        }

        return this;
    }

    private static ImageCropperFocalPoint? Copy(ImageCropperFocalPoint? point) =>
        point == null ? null : new ImageCropperFocalPoint { Left = point.Left, Top = point.Top };
}

/// <summary>
/// What a Media Picker's settings say about crops (Roadmap D253), as Umbraco's Media Picker 3 configuration does:
/// the crops a picked image can be given an area for, and whether a pick can have a focal point of its own. The
/// picker's settings (<c>MediaPickerSettings</c> in ZauberCMS.Components) extend this; a view's helper reads it.
/// </summary>
public class MediaPickerCropSettings
{
    /// <summary>The crops of each picked image, in the order the editor shows them.</summary>
    public List<ImageCropDefinition> Crops { get; set; } = [];

    /// <summary>Whether an editor can set a focal point for a pick (else each image uses its media item's own).</summary>
    public bool EnableLocalFocalPoint { get; set; }

    /// <summary>Whether a pick can have anything of its own: a focal point or a crop.</summary>
    [JsonIgnore]
    public bool HasCrops => EnableLocalFocalPoint || Crops.Count > 0;
}

/// <summary>
/// A media item picked in a Media Picker with the crops it has there (Roadmap D254), as Umbraco's
/// <c>MediaWithCrops</c>: <see cref="LocalCrops"/> is an Image Cropper value of the image (the pick's focal point,
/// else the media item's own; the picker's crops with the pick's areas), so every crop helper works on it.
/// </summary>
public class MediaWithCrops(Media media, ImageCropperValue localCrops)
{
    /// <summary>The media item.</summary>
    public Media Media { get; } = media ?? throw new ArgumentNullException(nameof(media));

    /// <summary>The image's focal point and crops for this pick.</summary>
    public ImageCropperValue LocalCrops { get; } = localCrops ?? throw new ArgumentNullException(nameof(localCrops));

    /// <summary>The media item's address (the original file).</summary>
    public string? Url => Media.Url;

    /// <summary>The address of the image cut to the picker's crop <paramref name="alias"/> (see
    /// <see cref="ImageCropperValue.GetCropUrl(string, IImageUrlGenerator?, int?)"/>); null for an alias it lacks.</summary>
    public string? GetCropUrl(string alias, IImageUrlGenerator? urlGenerator = null, int? quality = null) =>
        LocalCrops.GetCropUrl(alias, urlGenerator, quality);

    /// <summary>The address of the image cut to a size round its focal point (see
    /// <see cref="ImageCropperValue.GetCropUrl(int, int, IImageUrlGenerator?, int?)"/>).</summary>
    public string? GetCropUrl(int width, int height, IImageUrlGenerator? urlGenerator = null, int? quality = null) =>
        LocalCrops.GetCropUrl(width, height, urlGenerator, quality);
}
