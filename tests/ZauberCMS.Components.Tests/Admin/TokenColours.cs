using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// The colour tokens of Docs/ui-ux/tokens/tokens.json per theme, and WCAG contrast between them, for the tests that
/// check a colour pairing in the admin's CSS meets AA in both themes.
/// </summary>
internal sealed class TokenColours : IDisposable
{
    private readonly JsonDocument _json;

    public TokenColours()
    {
        Root = RepositoryRoot();
        _json = JsonDocument.Parse(File.ReadAllText(Path.Combine(Root, "Docs", "ui-ux", "tokens", "tokens.json")));
    }

    public static readonly string[] Themes = ["light", "dark"];

    /// <summary>The repository's root folder.</summary>
    public string Root { get; }

    /// <summary>A Radzen variable's value in the token map (<c>tokens.json</c> <c>radzen</c>), or null.</summary>
    public string? Radzen(string variable) =>
        _json.RootElement.GetProperty("radzen").TryGetProperty(variable, out var value) ? value.GetString() : null;

    /// <summary>The token a <c>var(--zauber-&lt;token&gt;)</c> names, or null for anything else.</summary>
    public static string? TokenOf(string? value)
    {
        var match = Regex.Match(value ?? string.Empty, @"^\s*var\(--zauber-(?<token>[\w-]+)\)\s*$");
        return match.Success ? match.Groups["token"].Value : null;
    }

    /// <summary>A colour token's hex value in a theme.</summary>
    public string Hex(string theme, string token) => _json.RootElement.GetProperty(theme).GetProperty(token).GetString()!;

    /// <summary>The contrast of two colour tokens in a theme.</summary>
    public double Contrast(string theme, string foregroundToken, string backgroundToken) =>
        Contrast(Hex(theme, foregroundToken), Hex(theme, backgroundToken));

    public static double Contrast(string foreground, string background)
    {
        var (a, b) = (Luminance(foreground), Luminance(background));
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static double Luminance(string hex)
    {
        var channels = Enumerable.Range(0, 3)
            .Select(i => int.Parse(hex.AsSpan(1 + i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255d)
            .Select(c => c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4))
            .ToArray();
        return 0.2126 * channels[0] + 0.7152 * channels[1] + 0.0722 * channels[2];
    }

    public static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "ZauberCMS.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("ZauberCMS.sln not found above the test output.");
    }

    public void Dispose() => _json.Dispose();
}
