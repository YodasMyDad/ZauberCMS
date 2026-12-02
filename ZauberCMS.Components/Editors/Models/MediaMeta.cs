using System.Globalization;
using Microsoft.Extensions.Localization;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Media.Models;

namespace ZauberCMS.Components.Editors.Models;

/// <summary>
/// A media item's meta line on its picked-item card (guide §7.3, mock-up editors/e05-a): what the media row has, with
/// no folder path (nothing loads it, M3.9): an image's width × height, the file's type and its size, joined with
/// " · ", as "1536 × 1024 · JPG · 412 KB" or "PDF · 1.2 MB". A part the row does not have is left out.
/// </summary>
internal static class MediaMeta
{
    private const string Separator = " · ";

    /// <summary>The meta line of <paramref name="media"/>, in the admin's language; null when the row has nothing to say.</summary>
    public static string? Describe(Media media, IStringLocalizer<ZauberText> text)
    {
        ArgumentNullException.ThrowIfNull(media);
        List<string> parts = [];
        if (media is { MediaType: MediaType.Image, Width: > 0, Height: > 0 })
        {
            parts.Add(text["editors_mediaDimensions", media.Width, media.Height]);
        }

        if (FileType(media.Url) is { } type)
        {
            parts.Add(type);
        }

        if (media.FileSize > 0)
        {
            parts.Add(Size(media.FileSize, text));
        }

        return parts.Count == 0 ? null : string.Join(Separator, parts);
    }

    /// <summary>
    /// A file's size as people read it, on 1024 steps as Umbraco's formatBytes: bytes, then KB with no decimals, then MB
    /// and GB with one ("412 KB", "1.2 MB"), the number in the admin's culture.
    /// </summary>
    public static string Size(long bytes, IStringLocalizer<ZauberText> text)
    {
        const double Kilo = 1024;
        var culture = CultureInfo.CurrentCulture;
        return bytes switch
        {
            < 1024 => text["editors_fileSizeBytes", bytes.ToString("0", culture)],
            < 1024 * 1024 => text["editors_fileSizeKilobytes", Math.Round(bytes / Kilo, MidpointRounding.AwayFromZero).ToString("0", culture)],
            < 1024L * 1024 * 1024 => text["editors_fileSizeMegabytes", (bytes / (Kilo * Kilo)).ToString("0.#", culture)],
            _ => text["editors_fileSizeGigabytes", (bytes / (Kilo * Kilo * Kilo)).ToString("0.#", culture)]
        };
    }

    // The extension of the stored address, as its type ("JPG", "PDF"); none for an address without one
    private static string? FileType(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        var extension = Path.GetExtension(url.Split('?', '#')[0]).TrimStart('.');
        return extension.Length == 0 ? null : extension.ToUpperInvariant();
    }
}
