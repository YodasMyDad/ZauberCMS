namespace ZauberCMS.Core.Content.Models;

/// <summary>
/// What a publish with descendants did (Roadmap R3.13), each list in tree order. When it ran, every page of the run
/// is in exactly one list; when the top page could not be published, only it is, in <see cref="NotPublished"/>.
/// </summary>
public class PublishWithDescendantsResult
{
    /// <summary>
    /// The pages in the run: the top page and every page under it that isn't in the recycle bin; 1 when the top page
    /// could not be published, since nothing under it was looked at.
    /// </summary>
    public int Total { get; set; }

    /// <summary>The pages this run published.</summary>
    public List<PublishWithDescendantsPage> Published { get; } = [];

    /// <summary>Published pages with nothing saved over them: already live as saved, so not saved again.</summary>
    public List<PublishWithDescendantsPage> AlreadyPublished { get; } = [];

    /// <summary>
    /// The pages that could not be published, each with its <see cref="PublishWithDescendantsPage.Reason"/>: what
    /// validation or a save hook said, or that a page above it could not be published (the pages under one that
    /// failed are left as they are, as Umbraco leaves them).
    /// </summary>
    public List<PublishWithDescendantsPage> NotPublished { get; } = [];

    /// <summary>
    /// Pages left as they are because they aren't published and unpublished pages were not included, with every page
    /// under them ("Left unpublished").
    /// </summary>
    public List<PublishWithDescendantsPage> Skipped { get; } = [];
}

/// <summary>A page in a <see cref="PublishWithDescendantsResult"/>.</summary>
public class PublishWithDescendantsPage
{
    /// <summary>The page.</summary>
    public Guid ContentId { get; init; }

    /// <summary>Its name.</summary>
    public string? Name { get; init; }

    /// <summary>Why it was not published, in the reader's language; null in the other lists.</summary>
    public string? Reason { get; init; }
}
