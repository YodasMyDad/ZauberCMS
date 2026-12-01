using System.Globalization;
using Microsoft.AspNetCore.Http;

namespace ZauberCMS.Core.Content;

/// <summary>
/// The preview of a page's saved draft (UI redesign R3.12, SB1): its addresses and the browser tab it opens in.
/// <list type="bullet">
/// <item><see cref="Url"/> (<c>/admin/content/preview/{id}</c>) is the preview tab: ZauberCMS's preview bar ("Preview
/// mode", Exit preview) under a frame that shows the page. Open it with <see cref="WindowName"/>, one tab per page, as
/// Umbraco's Save and preview does (<c>umbpreview-{id}</c>).</item>
/// <item><see cref="PageUrl"/> (<c>…/page</c>) is that frame: the page's saved draft rendered by its own view and
/// layout, as the site renders it, static, never cached, <c>noindex</c>.</item>
/// </list>
/// Both are for users who may open Content (the section's pages, Roadmap D66). The addresses are site paths: under a
/// path base give them to <c>NavigationManager.ToSiteUrl</c> (D101).
/// </summary>
public static class ContentPreview
{
    /// <summary>The route of the preview tab, <c>/admin/content/preview/{Id:guid}</c>.</summary>
    public const string Route = Urls.AdminContentPreview + "/{Id:guid}";

    /// <summary>The route of the frame inside it that renders the page, <c>/admin/content/preview/{Id:guid}/page</c>.</summary>
    public const string PageRoute = Route + "/" + PageSegment;

    private const string PageSegment = "page";

    /// <summary>The preview tab of the page with id <paramref name="contentId"/>: <c>/admin/content/preview/{id}</c>.</summary>
    public static string Url(Guid contentId) =>
        string.Create(CultureInfo.InvariantCulture, $"{Urls.AdminContentPreview}/{contentId:D}");

    /// <summary>The frame that renders the page's saved draft: <c>/admin/content/preview/{id}/page</c>.</summary>
    public static string PageUrl(Guid contentId) => Url(contentId) + "/" + PageSegment;

    /// <summary>
    /// The name of the browser tab a page's preview opens in (<c>window.open(url, name)</c>): one per page, so a
    /// second Save and preview of the same page reuses its tab.
    /// </summary>
    public static string WindowName(Guid contentId) =>
        string.Create(CultureInfo.InvariantCulture, $"zauberpreview-{contentId:N}");

    /// <summary>
    /// True for the preview's two addresses, <see cref="Url"/> and <see cref="PageUrl"/> (any letter case, with or
    /// without a closing slash), relative to the path base. They render static, outside the admin's interactive mode,
    /// like the site's pages; any other address under <c>/admin/content/preview</c> stays the admin's.
    /// </summary>
    public static bool IsPreviewPath(PathString path) => TryParse(path, out _, out _);

    /// <summary>True for the preview's addresses, given as a path or a full address (<see cref="IsPreviewPath(PathString)"/>).</summary>
    public static bool IsPreviewPath(string? pathOrUrl)
    {
        if (string.IsNullOrWhiteSpace(pathOrUrl))
        {
            return false;
        }

        var path = Uri.TryCreate(pathOrUrl, UriKind.Absolute, out var absolute) && !absolute.IsFile
            ? absolute.AbsolutePath
            : pathOrUrl.Split('?', '#')[0];
        return IsPreviewPath(new PathString("/" + path.TrimStart('/')));
    }

    /// <summary>
    /// The page id of a frame's address (<see cref="PageUrl"/>), relative to the path base; false for any other path.
    /// </summary>
    public static bool TryGetPageContentId(PathString path, out Guid contentId)
    {
        if (TryParse(path, out contentId, out var isPage) && isPage)
        {
            return true;
        }

        contentId = Guid.Empty;
        return false;
    }

    // "/admin/content/preview/{id}" or "/admin/content/preview/{id}/page": the id as the routes' guid constraint
    // reads it (Guid.TryParse), so a path is a preview's exactly when one of the two routes matches it
    private static bool TryParse(PathString path, out Guid contentId, out bool isPage)
    {
        contentId = Guid.Empty;
        isPage = false;
        if (!path.StartsWithSegments(Urls.AdminContentPreview, StringComparison.OrdinalIgnoreCase, out var rest) ||
            !rest.HasValue)
        {
            return false;
        }

        var segments = rest.Value!.Trim('/').Split('/');
        if (segments.Length > 2 ||
            segments.Length == 2 && !string.Equals(segments[1], PageSegment, StringComparison.OrdinalIgnoreCase) ||
            !Guid.TryParse(segments[0], CultureInfo.InvariantCulture, out contentId))
        {
            contentId = Guid.Empty;
            return false;
        }

        isPage = segments.Length == 2;
        return true;
    }
}
