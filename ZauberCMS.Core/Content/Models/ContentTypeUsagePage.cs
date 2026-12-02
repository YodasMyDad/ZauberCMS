namespace ZauberCMS.Core.Content.Models;

/// <summary>
/// A page that holds blocks of an element type (<see cref="ContentTypeUsage.BlockPages"/>), and how it holds them.
/// </summary>
/// <param name="Id">The page's id.</param>
/// <param name="Name">Its name.</param>
/// <param name="Url">Its URL as stored (<c>Content.Url</c>), or null when it has none.</param>
/// <param name="ContentTypeId">Its content type's id (the admin shows the type's icon).</param>
/// <param name="State">How it holds the blocks.</param>
public sealed record ContentTypeUsagePage(Guid Id, string? Name, string? Url, Guid ContentTypeId, ContentTypeUsageState State);

/// <summary>How a page holds an element type's blocks (<see cref="ContentTypeUsagePage.State"/>).</summary>
public enum ContentTypeUsageState
{
    /// <summary>Its saved values hold them; the page is published, not in the recycle bin.</summary>
    Live,

    /// <summary>Only its pending draft (saved, not published) holds them; the page is not in the recycle bin.</summary>
    Draft,

    /// <summary>The page is in the recycle bin.</summary>
    RecycleBin,

    /// <summary>
    /// Its saved values hold them, and the page is not published (never was, or unpublished); not in the recycle bin.
    /// Listed with the live pages (UI redesign p5f, ZA-1284: such a page was given as <see cref="Live"/>).
    /// </summary>
    NotPublished
}
