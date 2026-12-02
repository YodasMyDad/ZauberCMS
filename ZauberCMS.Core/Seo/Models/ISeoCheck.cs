using HtmlAgilityPack;

namespace ZauberCMS.Core.Seo.Models;

/// <summary>
/// One check of the SEO checker (an extension point, found by discovery): it reads the page fetched from
/// <c>url</c> and says what it found as one or more result items (passed, warning, error or information).
/// </summary>
/// <remarks>
/// <para>The <c>content</c> it is given is the page being checked when there is one: the content tree's
/// "SEO checker" panel and the SEO property's "SEO checker" tab give the page (its stored version, with its values).
/// The SEO checker page (Settings › SEO checker) checks any address and gives none: <c>content</c> is
/// <see langword="null"/> there, so a check that reads it must allow for that (UI redesign R7.5, ZA-1181).</para>
/// </remarks>
public interface ISeoCheck
{
    string Name { get; }

    /// <summary>The check of the page at <paramref name="url"/>, whose HTML is <paramref name="document"/>.</summary>
    /// <param name="url">The page's address.</param>
    /// <param name="document">The page's HTML, as fetched.</param>
    /// <param name="content">The page being checked; <see langword="null"/> on the SEO checker page, which checks any
    /// address (see the remarks).</param>
    Task<SeoCheckResult> Check(string url, HtmlDocument document, Content.Models.Content content);

    /// <summary>
    /// The check, stopped when <paramref name="cancellationToken"/> is cancelled: the SEO checker cancels it when the
    /// editor leaves the page, runs the checks again or the run takes too long (ZA-085). A check that makes requests
    /// or waits should implement this one; the default calls <see cref="Check(string, HtmlDocument, Content.Models.Content)"/>.
    /// </summary>
    Task<SeoCheckResult> Check(string url, HtmlDocument document, Content.Models.Content content,
        CancellationToken cancellationToken) => Check(url, document, content);

    int SortOrder { get; }
}
