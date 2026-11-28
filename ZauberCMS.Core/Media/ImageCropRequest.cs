using System.Globalization;
using ImageResize.Core.Configuration;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using ZauberCMS.Core.Media.Services;

namespace ZauberCMS.Core.Media;

/// <summary>
/// A request for a cropped image (Roadmap D242), read from the query string ZauberCMS's crop helpers write
/// (<see cref="ImageResizeUrlGenerator"/>). Every value is checked: a size inside ImageResize's bounds, fractions from 0
/// to 1, coordinates that leave an area.
/// </summary>
internal sealed record ImageCropRequest(int? Width, int? Height, int? Quality, double FocalLeft, double FocalTop,
    (double X1, double Y1, double X2, double Y2)? Coordinates)
{
    /// <summary>
    /// Whether the crop step serves the query: <c>rmode=crop</c>, or no <c>rmode</c> with <c>cc</c> or <c>rxy</c>.
    /// Anything else (<c>?width=300</c>, <c>rmode=max</c>, which the admin's thumbnails use) is ImageResize's, as it
    /// was before the crop step.
    /// </summary>
    public static bool IsCropRequest(IQueryCollection query)
    {
        if (query.TryGetValue(ImageCropQuery.Mode, out var mode))
        {
            return string.Equals(mode.ToString(), ImageCropQuery.CropMode, StringComparison.OrdinalIgnoreCase);
        }

        return query.ContainsKey(ImageCropQuery.Coordinates) || query.ContainsKey(ImageCropQuery.FocalPoint);
    }

    /// <summary>Reads and checks the crop; <paramref name="problem"/> says what is wrong when it returns false.</summary>
    public static bool TryParse(IQueryCollection query, ImageResizeOptions options, out ImageCropRequest? request,
        out string? problem)
    {
        request = null;
        if (!TryInt(query, ImageCropQuery.Width, options.Bounds.MinWidth, options.Bounds.MaxWidth, out var width, out problem) ||
            !TryInt(query, ImageCropQuery.Height, options.Bounds.MinHeight, options.Bounds.MaxHeight, out var height, out problem) ||
            !TryInt(query, ImageCropQuery.Quality, options.Bounds.MinQuality, options.Bounds.MaxQuality, out var quality, out problem))
        {
            return false;
        }

        var focalLeft = 0.5;
        var focalTop = 0.5;
        if (query.TryGetValue(ImageCropQuery.FocalPoint, out var focalValue))
        {
            if (!TryFractions(focalValue, 2, out var focal))
            {
                problem = "rxy must be two numbers from 0 to 1 (left,top)";
                return false;
            }

            (focalLeft, focalTop) = (focal[0], focal[1]);
        }

        (double, double, double, double)? coordinates = null;
        if (query.TryGetValue(ImageCropQuery.Coordinates, out var coordinatesValue))
        {
            if (!TryFractions(coordinatesValue, 4, out var cc) || cc[0] + cc[2] >= 1 || cc[1] + cc[3] >= 1)
            {
                problem = "cc must be four numbers from 0 to 1 (left,top,right,bottom) that leave an area";
                return false;
            }

            // All four 0 is the whole image, as Umbraco reads it
            coordinates = cc.All(c => c == 0) ? null : (cc[0], cc[1], cc[2], cc[3]);
        }

        request = new ImageCropRequest(width, height, quality, focalLeft, focalTop, coordinates);
        problem = null;
        return true;
    }

    /// <summary>
    /// What tells two crops of one image apart in the resized-image cache (the size and quality are in the key
    /// already): the coordinates, and the focal point only where it is used (no coordinates, both dimensions), so
    /// addresses that give the same picture share one copy.
    /// </summary>
    public string CacheSignature()
    {
        if (Coordinates is { } c)
        {
            return string.Create(CultureInfo.InvariantCulture, $"crop:cc={c.X1:0.####},{c.Y1:0.####},{c.X2:0.####},{c.Y2:0.####}");
        }

        return Width != null && Height != null
            ? string.Create(CultureInfo.InvariantCulture, $"crop:rxy={FocalLeft:0.####},{FocalTop:0.####}")
            : "crop";
    }

    private static bool TryInt(IQueryCollection query, string name, int min, int max, out int? value, out string? problem)
    {
        value = null;
        problem = null;
        if (!query.TryGetValue(name, out var text))
        {
            return true;
        }

        if (!int.TryParse(text.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out var number) ||
            number < min || number > max)
        {
            problem = $"{name} must be a whole number from {min} to {max}";
            return false;
        }

        value = number;
        return true;
    }

    private static bool TryFractions(StringValues text, int count, out double[] values)
    {
        values = [];
        if (text.Count != 1)
        {
            return false;
        }

        var parts = text.ToString().Split(',');
        if (parts.Length != count)
        {
            return false;
        }

        var parsed = new double[count];
        for (var i = 0; i < count; i++)
        {
            if (!double.TryParse(parts[i], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number) ||
                number is < 0 or > 1)
            {
                return false;
            }

            // Four places, as the helpers write them: more would only make more copies of the same crop
            parsed[i] = Math.Round(number, 4, MidpointRounding.AwayFromZero);
        }

        values = parsed;
        return true;
    }
}
