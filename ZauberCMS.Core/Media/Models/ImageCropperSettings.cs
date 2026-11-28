namespace ZauberCMS.Core.Media.Models;

/// <summary>
/// The settings of the Image Cropper property editor (Roadmap D240): the named crops an editor sets for each image,
/// as Umbraco's Image Cropper data type defines them. Stored as the property's settings JSON.
/// </summary>
public class ImageCropperSettings
{
    /// <summary>The crops, in the order the editor shows them.</summary>
    public List<ImageCropDefinition> Crops { get; set; } = [];
}

/// <summary>A crop the Image Cropper's settings define: its alias and the size of the image it gives.</summary>
public class ImageCropDefinition
{
    /// <summary>The name a view asks for the crop by (<c>banner</c>); unique in the settings.</summary>
    public string? Alias { get; set; }

    /// <summary>The width of the image the crop gives, in pixels.</summary>
    public int Width { get; set; }

    /// <summary>The height of the image the crop gives, in pixels.</summary>
    public int Height { get; set; }
}
