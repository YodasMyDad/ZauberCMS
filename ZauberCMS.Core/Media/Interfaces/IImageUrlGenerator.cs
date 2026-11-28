using ZauberCMS.Core.Media.Models;

namespace ZauberCMS.Core.Media.Interfaces;

/// <summary>
/// Writes the address of an image resized or cropped as asked (Roadmap D243), as Umbraco's <c>IImageUrlGenerator</c>
/// does. The default, <see cref="Services.ImageResizeUrlGenerator"/>, writes the query string ZauberCMS's own resizer
/// serves; a site whose media is served from elsewhere (a blob store, a CDN that resizes) registers its own as a
/// singleton after <c>AddZauberCms</c> and passes it to the crop helpers (<c>GetCropUrl(…, urlGenerator)</c>).
/// </summary>
public interface IImageUrlGenerator
{
    /// <summary>The address of the image; null when <see cref="ImageUrlOptions.ImageUrl"/> is empty.</summary>
    string? GetImageUrl(ImageUrlOptions options);
}
