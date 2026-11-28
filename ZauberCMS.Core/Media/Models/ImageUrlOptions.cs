namespace ZauberCMS.Core.Media.Models;

/// <summary>
/// What an <see cref="Interfaces.IImageUrlGenerator"/> is asked for: an image's address and how it should be served
/// (Roadmap D243; Umbraco's <c>ImageUrlGenerationOptions</c>).
/// </summary>
public class ImageUrlOptions
{
    /// <summary>The image's address (a media item's <c>Url</c>).</summary>
    public string? ImageUrl { get; set; }

    /// <summary>The width in pixels; none keeps the image's shape from the height.</summary>
    public int? Width { get; set; }

    /// <summary>The height in pixels; none keeps the image's shape from the width.</summary>
    public int? Height { get; set; }

    /// <summary>The JPEG or WebP quality, 1 to 100; none is the site's default.</summary>
    public int? Quality { get; set; }

    /// <summary>Fit inside the size (<see cref="ImageCropMode.Max"/>, the default) or fill it (<see cref="ImageCropMode.Crop"/>).</summary>
    public ImageCropMode Mode { get; set; } = ImageCropMode.Max;

    /// <summary>With <see cref="ImageCropMode.Crop"/>: the point the crop keeps in view; none is the centre.</summary>
    public ImageCropperFocalPoint? FocalPoint { get; set; }

    /// <summary>With <see cref="ImageCropMode.Crop"/>: the area to cut out first (wins over the focal point).</summary>
    public ImageCropperCropCoordinates? Crop { get; set; }
}

/// <summary>How an image is fitted to a size.</summary>
public enum ImageCropMode
{
    /// <summary>The whole image, as big as fits inside the width and height (ZauberCMS's resizer without <c>rmode</c>).</summary>
    Max,

    /// <summary>The image cut to the shape of the width and height and filling them (<c>rmode=crop</c>).</summary>
    Crop
}
