using System.Globalization;
using Humanizer;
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

    /// <summary>
    /// A media card's meta line (the folder view's grid and the media picker, R6.1, R6.6; mock-ups
    /// screens-05-12/s07-a, editors/e05-b): a folder says "Folder"; a file its type and size, "JPG · 412 KB", and in
    /// the folder view when it was last updated as Humanize() writes it, "JPG · 412 KB · 2 hours ago".
    /// </summary>
    public static string Card(Media media, IStringLocalizer<ZauberText> text, bool withDate)
    {
        ArgumentNullException.ThrowIfNull(media);
        if (media.MediaType == MediaType.Folder)
        {
            return text["general_folder"];
        }

        List<string> parts = [];
        if (FileType(media.Url) is { } type)
        {
            parts.Add(type);
        }

        if (media.FileSize > 0)
        {
            parts.Add(Size(media.FileSize, text));
        }

        if (withDate)
        {
            parts.Add(media.DateUpdated.Humanize());
        }

        return string.Join(Separator, parts);
    }

    /// <summary>The file's type as its extension in capitals ("JPG", "PDF"); null for a folder or an address without one.</summary>
    public static string? Extension(Media media) => media.MediaType == MediaType.Folder ? null : FileType(media.Url);

    /// <summary>The media type's name in the admin's language: the folder table's Type column ("Image", "PDF", "Folder").</summary>
    public static string TypeName(MediaType type, IStringLocalizer<ZauberText> text) => type switch
    {
        MediaType.Folder => text["general_folder"],
        MediaType.Image => text["editors_mediaTypeImage"],
        MediaType.Video => text["editors_mediaTypeVideo"],
        MediaType.Audio => text["editors_mediaTypeAudio"],
        MediaType.Pdf => text["editors_mediaTypePdf"],
        MediaType.Document => text["editors_mediaTypeDocument"],
        MediaType.Spreadsheet => text["editors_mediaTypeSpreadsheet"],
        MediaType.Presentation => text["editors_mediaTypePresentation"],
        MediaType.Archive => text["editors_mediaTypeArchive"],
        MediaType.Text => text["editors_mediaTypeText"],
        _ => text["general_unknown"]
    };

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
