using System.Globalization;
using ZauberCMS.Core.Content;
using ZauberCMS.Core.Content.Models;

namespace ZauberCMS.Components.Admin.ContentSection;

/// <summary>One address of a page in the Info view's Links (R3.10): as shown (no scheme), as a link, and its language.</summary>
internal sealed record ContentInfoLink(string Text, string Href, string Culture);

/// <summary>
/// The addresses a published page is reached at, for the content workspace's Info view (R3.10, guide §7.4; RV-216),
/// as the front end finds a page: by its URL (<see cref="ContentUrl"/>) below the site's path base, on each domain of
/// the nearest page at or above it that has domains, in that domain's language (a top-level page at its domain's home);
/// with no domain, on the site itself, in the page's own language, else the nearest above it, else the site's default
/// (as the preview takes it, RV-152).
/// </summary>
internal static class ContentInfoLinks
{
    /// <param name="page">The page: its id, URL and path (the ids from the top level down to it).</param>
    /// <param name="domains">Every domain, with its language.</param>
    /// <param name="contentLanguages">The language (ISO code) of each page that has one, by the page's id.</param>
    /// <param name="languageNames">The site's languages' names, by ISO code.</param>
    /// <param name="defaultLanguage">The site's default language's ISO code (Global Settings, else the admin's).</param>
    /// <param name="siteBase">The site's own address with its path base (<c>NavigationManager.BaseUri</c>).</param>
    public static IReadOnlyList<ContentInfoLink> For(Content page, IReadOnlyList<Domain> domains,
        IReadOnlyDictionary<object, string> contentLanguages, IReadOnlyDictionary<string, string> languageNames,
        string? defaultLanguage, Uri siteBase)
    {
        // A page is found by its whole URL below the site's path base; a top-level page that has the domain is the
        // domain's home
        var path = (ContentUrl.SiteRelative(page) ?? "/").TrimStart('/');
        var upwards = page.Path.Count > 0 ? Enumerable.Reverse(page.Path).ToList() : [page.Id];
        if (!upwards.Contains(page.Id))
        {
            upwards.Insert(0, page.Id);
        }

        foreach (var id in upwards)
        {
            var own = domains.Where(d => d.ContentId == id && !string.IsNullOrWhiteSpace(d.Url)).ToList();
            if (own.Count > 0)
            {
                return own
                    .Select(d => DomainLink(d, page.IsRootContent && d.ContentId == page.Id ? null : path, siteBase,
                        Name(d.Language?.LanguageIsoCode, d.Language?.LanguageCultureName, languageNames)))
                    .DistinctBy(l => l.Href, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }
        }

        var iso = upwards.Select(id => contentLanguages.TryGetValue(id, out var code) ? code : null)
                      .FirstOrDefault(code => !string.IsNullOrWhiteSpace(code))
                  ?? defaultLanguage;
        return [Link(new Uri(siteBase, path), Name(iso, null, languageNames))];
    }

    // A domain as it is stored ("example.com", "example.com:8080/fr", "https://example.com/"): its host (and port) with
    // the site's path base, on the admin's scheme when it names none. Its path only chooses the domain, so a page's
    // address is its URL below the path base (FrontEnd.md, ZA-190); the domain's home (pagePath null) is its path
    private static ContentInfoLink DomainLink(Domain domain, string? pagePath, Uri siteBase, string culture)
    {
        var value = domain.Url!.Trim();
        if (!value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
            !value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            value = siteBase.Scheme + "://" + value.TrimStart('/');
        }

        if (!Uri.TryCreate(value, UriKind.Absolute, out var stored))
        {
            return Link(new Uri(siteBase, pagePath ?? string.Empty), culture);
        }

        var root = new Uri(stored.GetLeftPart(UriPartial.Authority) + siteBase.AbsolutePath);
        var path = pagePath ?? stored.AbsolutePath.Trim('/');
        return Link(new Uri(root, path), culture);
    }

    private static ContentInfoLink Link(Uri address, string culture)
    {
        var href = address.ToString();
        var text = href[(href.IndexOf("://", StringComparison.Ordinal) + 3)..].TrimEnd('/');
        return new ContentInfoLink(text, href, culture);
    }

    // The site's name for the language, else the culture's own name, else the code
    private static string Name(string? iso, string? stored, IReadOnlyDictionary<string, string> languageNames)
    {
        if (!string.IsNullOrWhiteSpace(stored))
        {
            return stored;
        }

        if (string.IsNullOrWhiteSpace(iso))
        {
            return string.Empty;
        }

        if (languageNames.TryGetValue(iso, out var name) && !string.IsNullOrWhiteSpace(name))
        {
            return name;
        }

        try
        {
            return CultureInfo.GetCultureInfo(iso).DisplayName;
        }
        catch (CultureNotFoundException)
        {
            return iso;
        }
    }
}
