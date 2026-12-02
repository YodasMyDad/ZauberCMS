using ZauberCMS.Core.Extensions;

namespace ZauberCMS.Core.Content;

/// <summary>
/// One set of rules for content URLs, used by the front-end lookup, the admin link editor and the services.
/// A content URL is stored lower case without leading or trailing slashes (<c>blog/my-post</c>); a link to it on
/// the site is that value with a leading slash (<c>/blog/my-post</c>), a site path. Under a path base
/// (<c>UsePathBase("/site")</c>) a component links to it with <c>NavigationManager.ToSiteUrl(content)</c>
/// (<c>/site/blog/my-post</c>) and server code puts <c>Request.PathBase</c> in front (ZA-251, Roadmap D140).
/// </summary>
public static class ContentUrl
{
    /// <summary>
    /// A URL or request slug in the stored form: trimmed, backslashes made slashes, no leading or trailing
    /// slashes, lower case (invariant). Returns an empty string for null, blank or <c>/</c>. A full http/https
    /// address is only trimmed.
    /// </summary>
    public static string Normalize(string? url)
    {
        var value = url?.Trim() ?? string.Empty;
        if (IsHttpAddress(value))
        {
            return value;
        }

        return value.Replace('\\', '/').Trim('/').ToLowerInvariant();
    }

    /// <summary>
    /// The link to <paramref name="content"/> on this site (<c>/blog</c>), or null when it has no URL.
    /// </summary>
    public static string? SiteRelative(Models.Content content) => SiteRelative(content.Url);

    /// <summary>
    /// The URL of a navigation editor's item (ZA-941, UI redesign RV-255): an item linked to a page
    /// (<see cref="Shared.Models.NavigationItem.ContentId"/>) is the page's link, <see cref="SiteRelative(Models.Content)"/>
    /// of <paramref name="page"/> (<c>/about-us</c>), as Umbraco's multi URL picker links a page by its key and takes its
    /// URL from the page; with the page not given (not found), or without a URL, the item's stored URL as a link on this
    /// site, so a value stored before v5 without the slash (<c>about-us</c>) is <c>/about-us</c> too. A typed address
    /// (no page) is returned as it was typed (<c>https://…</c>, <c>mailto:…</c>, <c>#top</c>).
    /// </summary>
    /// <param name="item">The navigation item.</param>
    /// <param name="page">The page the item is linked to, read by its <c>ContentId</c>; null when it was not found.</param>
    public static string? NavigationItemUrl(Shared.Models.NavigationItem item, Models.Content? page)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.ContentId == null)
        {
            return item.Url;
        }

        return (page == null ? null : SiteRelative(page)) ?? SiteRelative(item.Url) ?? item.Url;
    }

    /// <summary>
    /// A stored content URL as a link on this site (<c>blog</c> becomes <c>/blog</c>), or null when empty.
    /// A full http/https address is returned as it is; anything else (also <c>javascript:…</c>) becomes a path on
    /// this site, so the result is never a script address or another host.
    /// </summary>
    public static string? SiteRelative(string? url)
    {
        var value = url?.Trim();
        if (string.IsNullOrEmpty(value))
        {
            return null;
        }

        if (IsHttpAddress(value))
        {
            return value;
        }

        var path = value.Replace('\\', '/').Trim('/');
        return path.Length == 0 ? "/" : "/" + path;
    }

    private static bool IsHttpAddress(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    /// <summary>
    /// For a link that points at content (<c>data-contentid</c>): the href it should have now that the content's
    /// URL is <paramref name="contentUrl"/>, or null when <paramref name="currentHref"/> already points there.
    /// A query string or <c>#fragment</c> on the current href is kept.
    /// </summary>
    public static string? UpdatedHref(string? currentHref, string? contentUrl)
    {
        var target = SiteRelative(contentUrl);
        if (target == null)
        {
            return null;
        }

        var href = currentHref?.Trim() ?? string.Empty;
        var suffixStart = href.IndexOfAny(['?', '#']);
        var path = suffixStart >= 0 ? href[..suffixStart] : href;
        var suffix = suffixStart >= 0 ? href[suffixStart..] : string.Empty;

        if (path.Length > 0 && string.Equals(Normalize(path), Normalize(contentUrl), StringComparison.Ordinal))
        {
            return null;
        }

        return target + suffix;
    }
}
