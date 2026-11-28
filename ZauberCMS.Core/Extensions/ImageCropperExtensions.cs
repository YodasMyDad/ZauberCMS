using ZauberCMS.Core.Content.Interfaces;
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
    /// The address of a media item's image cut to <paramref name="width"/> × <paramref name="height"/> from its
    /// centre (a media picker's image at a fixed shape). Null when the item has no address.
    /// </summary>
    public static string? GetCropUrl(this Media.Models.Media media, int width, int height,
        IImageUrlGenerator? urlGenerator = null, int? quality = null)
    {
        ArgumentNullException.ThrowIfNull(media);
        return (urlGenerator ?? ImageResizeUrlGenerator.Default).GetImageUrl(new ImageUrlOptions
        {
            ImageUrl = media.Url,
            Width = width,
            Height = height,
            Quality = quality,
            Mode = ImageCropMode.Crop
        });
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
