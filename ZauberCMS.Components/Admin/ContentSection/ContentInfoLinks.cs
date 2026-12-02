using System.Globalization;
using ZauberCMS.Core.Content;
using ZauberCMS.Core.Content.Models;

namespace ZauberCMS.Components.Admin.ContentSection;

/// <summary>One address of a page in the Info view's Links (R3.10): as shown (no scheme), as a link, and its language.</summary>
internal sealed record ContentInfoLink(string Text, string Href, string Culture);

/// <summary>
/// The addresses a published page is reached at, for the content workspace's Info view (R3.10, guide §7.4; RV-216),
/// as the front end finds a page: by its URL (<see cref="ContentUrl"/>) on each domain of the nearest page at or above it
/// that has domains, in that domain's language; with no domain, on the site itself, in the page's own language, else
/// the nearest above it, else the site's default (as the preview takes it, RV-152).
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
        var path = ContentUrl.SiteRelative(page) ?? "/";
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
                    .Select(d => Link(DomainBase(d.Url!, siteBase), path,
                        Name(d.Language?.LanguageIsoCode, d.Language?.LanguageCultureName, languageNames)))
                    .DistinctBy(l => l.Href, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }
        }

        var iso = upwards.Select(id => contentLanguages.TryGetValue(id, out var code) ? code : null)
                      .FirstOrDefault(code => !string.IsNullOrWhiteSpace(code))
                  ?? defaultLanguage;
        return [Link(siteBase, path, Name(iso, null, languageNames))];
    }

    // A domain as it is stored ("example.com", "example.com/en", "https://example.com"): an address on the admin's
    // scheme when it names none
    private static Uri DomainBase(string domain, Uri siteBase)
    {
        var value = domain.Trim();
        if (!value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
            !value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            value = siteBase.Scheme + "://" + value.TrimStart('/');
        }

        return Uri.TryCreate(value.EndsWith('/') ? value : value + "/", UriKind.Absolute, out var uri) ? uri : siteBase;
    }

    private static ContentInfoLink Link(Uri root, string path, string culture)
    {
        var href = new Uri(root, path.TrimStart('/')).ToString();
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
