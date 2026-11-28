using ZauberCMS.Core.Media.Models;

namespace ZauberCMS.Core.Media.Interfaces;

/// <summary>
/// Writes the address of an image resized or cropped as asked (Roadmap D243), as Umbraco's <c>IImageUrlGenerator</c>
/// does. The default, <see cref="Services.ImageResizeUrlGenerator"/>, writes the query string ZauberCMS's own resizer
/// serves (signed when <c>Zauber:ImageResize:HmacSecretKey</c> is set, D255); a site whose media is served from
/// elsewhere (a blob store, a CDN that resizes) registers its own as a singleton after <c>AddZauberCms</c>. The crop
/// helpers use the registered one when they are not given one (<c>GetCropUrl(…, urlGenerator)</c>), in a request or a
/// circuit (D256).
/// </summary>
public interface IImageUrlGenerator
{
    /// <summary>The address of the image; null when <see cref="ImageUrlOptions.ImageUrl"/> is empty.</summary>
    string? GetImageUrl(ImageUrlOptions options);
}
