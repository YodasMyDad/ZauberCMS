namespace ZauberCMS.Core.Languages.Models;

/// <summary>
/// What uses a language, as its delete reads it (<c>ILanguageService.CanDeleteLanguageAsync</c>, Roadmap D430). A
/// page in ZauberCMS has one language of its own, or none (it takes its ancestor's or its domain's); it is never a
/// variant of another page, so a delete never removes one: the language is refused while a page, or a domain, has it.
/// Its dictionary texts are deleted with it. The Languages list reads the counts of each of its languages
/// (<c>ILanguageService.GetLanguageUsagesAsync</c>, Roadmap D450), without the names.
/// </summary>
public sealed class LanguageUsage
{
    /// <summary>The language.</summary>
    public required Language Language { get; init; }

    /// <summary>
    /// It is the site's default language: Global Settings' <c>DefaultLanguage</c>, or <c>Zauber:AdminDefaultLanguage</c>
    /// when that is empty (the language of pages that have none of their own). It cannot be deleted.
    /// </summary>
    public bool IsDefaultLanguage { get; init; }

    /// <summary>How many pages and blocks have it as their own language (<c>Content.LanguageId</c>), those in the
    /// recycle bin too.</summary>
    public int PageCount { get; init; }

    /// <summary>How many of them are in the recycle bin: they keep the language until they are deleted from it.</summary>
    public int RecycleBinPageCount { get; init; }

    /// <summary>The first of them by name, those outside the recycle bin first (at most five).</summary>
    public IReadOnlyList<LanguageUsagePage> Pages { get; init; } = [];

    /// <summary>How many domains (Culture &amp; Domains) are in this language.</summary>
    public int DomainCount { get; init; }

    /// <summary>The first of their addresses, in order (at most five).</summary>
    public IReadOnlyList<string> DomainUrls { get; init; } = [];

    /// <summary>How many dictionary texts are in this language: they are deleted with it.</summary>
    public int DictionaryTextCount { get; init; }
}
