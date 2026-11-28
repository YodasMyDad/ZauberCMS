using System.Text.Json;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Media;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Media.Services;

namespace ZauberCMS.Core.Extensions;

/// <summary>
/// Reading Image Cropper values in views and cropping media items (Roadmap D243; Docs/FrontEnd.md "Images and crops").
/// </summary>
public static class ImageCropperExtensions
{
    /// <summary>
    /// The Image Cropper value of the property <paramref name="alias"/>, read safely (<see cref="ImageCropperValue.Parse"/>),
    /// with the crops the property's settings define when the page's content type is loaded with it (a crop added to
    /// the settings after the value was saved follows the focal point). The image's address is the one stored with
    /// the value; <see cref="GetImageCropperAsync"/> also loads the media item. Null when there is no image.
    /// </summary>
    public static ImageCropperValue? GetImageCropper(this IHasPropertyValues content, string alias)
    {
        ArgumentNullException.ThrowIfNull(content);
        var value = ReadValue(content, alias);
        return value.HasImage ? value : null;
    }

    /// <summary>
    /// <see cref="GetImageCropper"/> with the media item loaded (cached): <see cref="ImageCropperValue.Src"/> is its
    /// address now, so a replaced file is shown, and <see cref="ImageCropperValue.Media"/> gives its name and alt text.
    /// Null when there is no image, or its media item is gone or in the recycle bin.
    /// </summary>
    public static async Task<ImageCropperValue?> GetImageCropperAsync(this IHasPropertyValues content, string alias,
        IMediaService mediaService, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(mediaService);
        var value = ReadValue(content, alias);
        if (value.MediaId is not { } mediaId)
        {
            return value.HasImage ? value : null;
        }

        var result = await mediaService.QueryMediaAsync(new QueryMediaParameters
            { Ids = [mediaId], AmountPerPage = 1, Cached = true }, cancellationToken);
        var media = result.Items.FirstOrDefault(m => m.Id == mediaId);
        if (media == null || string.IsNullOrWhiteSpace(media.Url))
        {
            return null;
        }

        value.Src = media.Url;
        value.Media = media;
        return value;
    }

    /// <summary>
    /// The address of a media item's image cut to <paramref name="width"/> × <paramref name="height"/> round its
    /// focal point (<see cref="GetFocalPoint"/>; the centre when it has none), as Umbraco crops a media item round the
    /// focal point of its file. Null when the item has no address.
    /// </summary>
    public static string? GetCropUrl(this Media.Models.Media media, int width, int height,
        IImageUrlGenerator? urlGenerator = null, int? quality = null)
    {
        ArgumentNullException.ThrowIfNull(media);
        var focalPoint = media.GetFocalPoint();
        return (urlGenerator ?? ImageUrlGeneratorScope.Current).GetImageUrl(new ImageUrlOptions
        {
            ImageUrl = media.Url,
            Width = width,
            Height = height,
            Quality = quality,
            Mode = ImageCropMode.Crop,
            FocalPoint = focalPoint is { Left: 0.5m, Top: 0.5m } ? null : focalPoint
        });
    }

    /// <summary>
    /// The address of a media item's image fitted inside <paramref name="width"/> × <paramref name="height"/> (either
    /// may be null), as ZauberCMS's resizer fits an image (<c>?width=</c>), through the site's
    /// <see cref="IImageUrlGenerator"/>, so it is signed when the site signs (Roadmap D255). Null when the item has no
    /// address.
    /// </summary>
    public static string? GetResizeUrl(this Media.Models.Media media, int? width, int? height = null,
        IImageUrlGenerator? urlGenerator = null, int? quality = null)
    {
        ArgumentNullException.ThrowIfNull(media);
        return (urlGenerator ?? ImageUrlGeneratorScope.Current).GetImageUrl(new ImageUrlOptions
        {
            ImageUrl = media.Url,
            Width = width,
            Height = height,
            Quality = quality
        });
    }

    /// <summary>
    /// The focal point of a media item's image (Roadmap D252), set on its media page, as fractions from its top left
    /// corner; null when none is set (the centre). Crops of the image follow it when a pick or a cropper has none of
    /// its own. Stored in the item's <c>ExtendedData</c> under <see cref="Constants.ExtendedDataKeys.FocalPoint"/>.
    /// </summary>
    public static ImageCropperFocalPoint? GetFocalPoint(this Media.Models.Media media)
    {
        ArgumentNullException.ThrowIfNull(media);
        if (!media.ExtendedData.TryGetValue(Constants.ExtendedDataKeys.FocalPoint, out var stored))
        {
            return null;
        }

        try
        {
            // Set in memory, or read back from the database as JSON
            var point = stored switch
            {
                ImageCropperFocalPoint value => new ImageCropperFocalPoint { Left = value.Left, Top = value.Top },
                JsonElement { ValueKind: JsonValueKind.Object } json => json.Deserialize<ImageCropperFocalPoint>(),
                JsonElement { ValueKind: JsonValueKind.String } json =>
                    JsonSerializer.Deserialize<ImageCropperFocalPoint>(json.GetString() ?? string.Empty),
                string text => JsonSerializer.Deserialize<ImageCropperFocalPoint>(text),
                _ => null
            };
            return point is { Left: >= 0 and <= 1, Top: >= 0 and <= 1 } ? point : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Sets the focal point of a media item's image (fractions 0 to 1, kept to four places); null or the centre
    /// removes it. Saved with the item (<c>IMediaService.SaveMediaAsync</c>).
    /// </summary>
    public static void SetFocalPoint(this Media.Models.Media media, ImageCropperFocalPoint? focalPoint)
    {
        ArgumentNullException.ThrowIfNull(media);
        if (focalPoint == null || (focalPoint.Left == 0.5m && focalPoint.Top == 0.5m))
        {
            media.ExtendedData.Remove(Constants.ExtendedDataKeys.FocalPoint);
            return;
        }

        media.ExtendedData[Constants.ExtendedDataKeys.FocalPoint] = new ImageCropperFocalPoint
        {
            Left = Math.Round(Math.Clamp(focalPoint.Left, 0, 1), 4, MidpointRounding.AwayFromZero),
            Top = Math.Round(Math.Clamp(focalPoint.Top, 0, 1), 4, MidpointRounding.AwayFromZero)
        };
    }

    /// <summary>
    /// The media items a Media Picker property holds, in the order the editor chose, each with its crops there
    /// (Roadmap D254, Umbraco's <c>MediaWithCrops</c>): the pick's focal point and areas, else the media item's own
    /// focal point, and the crops the property's settings define when the page's content type is loaded with it.
    /// Media items gone or in the recycle bin are left out. Reads every stored shape (D251).
    /// </summary>
    public static async Task<List<MediaWithCrops>> GetMediaWithCropsAsync(this IHasPropertyValues content,
        string alias, IMediaService mediaService, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(mediaService);
        var picks = MediaPickerValue.Parse(content.GetValue<string>(alias));
        if (picks.Count == 0)
        {
            return [];
        }

        var ids = picks.Select(p => p.MediaId).ToList();
        // Cached: every page view reads its pickers (ZA-057)
        var result = await mediaService.QueryMediaAsync(new QueryMediaParameters
            { Ids = ids, AmountPerPage = ids.Count, Cached = true }, cancellationToken);
        var byId = new Dictionary<Guid, Media.Models.Media>();
        foreach (var media in result.Items.Where(m => !m.Deleted))
        {
            byId.TryAdd(media.Id, media);
        }

        var settings = PickerSettings(content, alias);
        return picks.Where(p => byId.ContainsKey(p.MediaId))
            .Select(p => new MediaWithCrops(byId[p.MediaId], p.ToCropperValue(byId[p.MediaId], settings)))
            .ToList();
    }

    // The crop settings of a Media Picker property, when the page's content type is loaded with it
    private static MediaPickerCropSettings? PickerSettings(IHasPropertyValues content, string alias)
    {
        var propertyType = (content as Content.Models.Content)?.ContentType?.ContentProperties
            .FirstOrDefault(p => string.Equals(p.Alias, alias, StringComparison.Ordinal));
        if (propertyType == null ||
            !string.Equals(propertyType.ComponentAlias, MediaPickerValue.EditorAlias, StringComparison.Ordinal))
        {
            return null;
        }

        try
        {
            return propertyType.Settings.FromJson<MediaPickerCropSettings>();
        }
        catch (JsonException)
        {
            // Unreadable settings define no crops; the editor writes them again when they are next saved
            return new MediaPickerCropSettings();
        }
    }

    private static ImageCropperValue ReadValue(IHasPropertyValues content, string alias)
    {
        var value = ImageCropperValue.Parse(content.GetValue<string>(alias));
        var propertyType = (content as Content.Models.Content)?.ContentType?.ContentProperties
            .FirstOrDefault(p => string.Equals(p.Alias, alias, StringComparison.Ordinal));
        if (propertyType != null &&
            string.Equals(propertyType.ComponentAlias, ImageCropperValue.EditorAlias, StringComparison.Ordinal))
        {
            value.ApplySettings(ReadSettings(propertyType.Settings));
        }

        return value;
    }

    private static ImageCropperSettings ReadSettings(string? settings)
    {
        try
        {
            return settings.FromJson<ImageCropperSettings>();
        }
        catch (System.Text.Json.JsonException)
        {
            // Unreadable settings define no crops; the editor writes them again when they are next saved
            return new ImageCropperSettings();
        }
    }
}
