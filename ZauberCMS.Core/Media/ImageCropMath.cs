namespace ZauberCMS.Core.Media;

/// <summary>
/// The area a crop without coordinates shows (Roadmap D242), in one place for the crop step that serves it and the
/// editor's preview of it (<c>ImageCropperValue.GetCropArea</c>), so the two never disagree.
/// </summary>
internal static class ImageCropMath
{
    /// <summary>
    /// The largest area of the shape <paramref name="ratio"/> (width / height) in an image of
    /// <paramref name="imageWidth"/> × <paramref name="imageHeight"/>, centred on the focal point
    /// (<paramref name="focalLeft"/>, <paramref name="focalTop"/>, fractions) as far as the image's edges allow: the
    /// crop ImageSharp's <c>ResizeMode.Crop</c> with a centre makes for Umbraco. Fractions of the image.
    /// </summary>
    public static (double Left, double Top, double Width, double Height) FocalArea(double focalLeft, double focalTop,
        double ratio, double imageWidth, double imageHeight)
    {
        if (ratio <= 0 || imageWidth <= 0 || imageHeight <= 0 || double.IsNaN(ratio) || double.IsInfinity(ratio))
        {
            return (0, 0, 1, 1);
        }

        var focalX = Math.Clamp(double.IsNaN(focalLeft) ? 0.5 : focalLeft, 0, 1);
        var focalY = Math.Clamp(double.IsNaN(focalTop) ? 0.5 : focalTop, 0, 1);

        var width = 1d;
        var height = 1d;
        if (imageWidth / imageHeight > ratio)
        {
            // The image is wider than the crop: the full height, part of the width
            width = Math.Min(1, imageHeight * ratio / imageWidth);
        }
        else
        {
            height = Math.Min(1, imageWidth / ratio / imageHeight);
        }

        var left = Math.Clamp(focalX - width / 2, 0, 1 - width);
        var top = Math.Clamp(focalY - height / 2, 0, 1 - height);
        return (left, top, width, height);
    }
}
