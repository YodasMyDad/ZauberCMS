using System.Globalization;

namespace ZauberCMS.Components.Editors.Models;

/// <summary>The theme's tone an editor note is drawn in: its tint and the text colour on it (guide §4.1, §6.13).</summary>
internal enum EditorNoteTone
{
    /// <summary>The accent tint: the note's look when no colour is set (editors/e14-a).</summary>
    Info,

    /// <summary>A red colour.</summary>
    Danger,

    /// <summary>An orange or yellow colour.</summary>
    Warning,

    /// <summary>A green colour.</summary>
    Positive
}

/// <summary>
/// The tone of an editor note's background colour setting (<see cref="EditorNotesSettingsModel.BackgroundColor"/>), for
/// the admin's theme (UI redesign R3.17, E14). The colour was set on the note as it was stored, an inline literal that
/// failed contrast in the dark theme; now it only chooses the nearest of the theme's tones by its hue, so the note's
/// text always meets contrast in light and dark and the stored setting keeps meaning what it did. What the settings'
/// colour picker stores (RadzenColorPicker: the CSS rgb function of the three channels, or rgba with a transparency)
/// and a hex colour typed before it (<c>#RGB</c>, <c>#RGBA</c>, <c>#RRGGBB</c>, <c>#RRGGBBAA</c>) are read; no colour, one that
/// cannot be read, a nearly transparent one or one with too little colour (white, greys, black) is the default tint.
/// </summary>
internal static class EditorNoteTones
{
    // Below this the colour is grey: its chroma (max - min, 0 to 1) or its HSL saturation is too small to read a hue from
    private const double MinimumChroma = 0.06;
    private const double MinimumSaturation = 0.15;

    // Below this the colour is (nearly) transparent: the note shows the default tint behind it
    private const double MinimumAlpha = 0.1;

    /// <summary>The tone for the stored colour <paramref name="colour"/>.</summary>
    public static EditorNoteTone FromColour(string? colour)
    {
        if (!TryParse(colour, out var red, out var green, out var blue, out var alpha) || alpha < MinimumAlpha)
        {
            return EditorNoteTone.Info;
        }

        var max = Math.Max(red, Math.Max(green, blue));
        var min = Math.Min(red, Math.Min(green, blue));
        var chroma = max - min;
        var lightness = (max + min) / 2;
        var saturation = lightness is <= 0 or >= 1 ? 0 : chroma / (1 - Math.Abs(2 * lightness - 1));
        if (chroma < MinimumChroma || saturation < MinimumSaturation)
        {
            return EditorNoteTone.Info;
        }

        return Hue(red, green, blue, max, chroma) switch
        {
            < 20 or >= 335 => EditorNoteTone.Danger,
            < 70 => EditorNoteTone.Warning,
            < 165 => EditorNoteTone.Positive,
            // Cyan, blue, purple and magenta
            _ => EditorNoteTone.Info
        };
    }

    /// <summary>The note's class for <paramref name="tone"/> (EditorNotesProperty.razor.css).</summary>
    public static string CssClass(EditorNoteTone tone) => tone switch
    {
        EditorNoteTone.Danger => "zauber-note-danger",
        EditorNoteTone.Warning => "zauber-note-warning",
        EditorNoteTone.Positive => "zauber-note-positive",
        _ => "zauber-note-info"
    };

    // The hue in degrees, 0 to 360
    private static double Hue(double red, double green, double blue, double max, double chroma)
    {
        double hue;
        if (max == red)
        {
            hue = (green - blue) / chroma % 6;
        }
        else if (max == green)
        {
            hue = (blue - red) / chroma + 2;
        }
        else
        {
            hue = (red - green) / chroma + 4;
        }

        hue *= 60;
        return hue < 0 ? hue + 360 : hue;
    }

    // The channels as 0 to 1, or false when the text is not a colour this reads
    private static bool TryParse(string? colour, out double red, out double green, out double blue, out double alpha)
    {
        red = green = blue = 0;
        alpha = 1;
        if (string.IsNullOrWhiteSpace(colour))
        {
            return false;
        }

        var text = colour.Trim();
        if (text.StartsWith('#'))
        {
            return TryParseHex(text[1..], out red, out green, out blue, out alpha);
        }

        var open = text.IndexOf('(');
        if (open <= 0 || !text.EndsWith(')'))
        {
            return false;
        }

        var function = text[..open].Trim().ToLowerInvariant();
        if (function is not ("rgb" or "rgba"))
        {
            return false;
        }

        // The channels split by commas (with a fourth, the transparency) or by spaces and a slash before the transparency
        var parts = text[(open + 1)..^1]
            .Split([',', ' ', '/'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length is not (3 or 4) ||
            !TryChannel(parts[0], out red) || !TryChannel(parts[1], out green) || !TryChannel(parts[2], out blue))
        {
            return false;
        }

        return parts.Length == 3 || TryAlpha(parts[3], out alpha);
    }

    private static bool TryParseHex(string hex, out double red, out double green, out double blue, out double alpha)
    {
        red = green = blue = 0;
        alpha = 1;
        if (hex.Length is 3 or 4)
        {
            // #RGB(A): each digit doubled
            hex = string.Concat(hex.Select(digit => new string(digit, 2)));
        }

        if (hex.Length is not (6 or 8) || !uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var value))
        {
            return false;
        }

        if (hex.Length == 8)
        {
            alpha = (value & 0xFF) / 255d;
            value >>= 8;
        }

        red = ((value >> 16) & 0xFF) / 255d;
        green = ((value >> 8) & 0xFF) / 255d;
        blue = (value & 0xFF) / 255d;
        return true;
    }

    // A channel: 0 to 255, or a percentage
    private static bool TryChannel(string text, out double channel)
    {
        channel = 0;
        var percent = text.EndsWith('%');
        if (!double.TryParse(percent ? text[..^1] : text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
        {
            return false;
        }

        channel = Math.Clamp(percent ? number / 100 : number / 255, 0, 1);
        return true;
    }

    // The transparency: 0 to 1, or a percentage
    private static bool TryAlpha(string text, out double alpha)
    {
        alpha = 1;
        var percent = text.EndsWith('%');
        if (!double.TryParse(percent ? text[..^1] : text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
        {
            return false;
        }

        alpha = Math.Clamp(percent ? number / 100 : number, 0, 1);
        return true;
    }
}
