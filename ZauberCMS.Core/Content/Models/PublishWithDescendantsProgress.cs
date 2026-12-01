namespace ZauberCMS.Core.Content.Models;

/// <summary>Where a publish with descendants is (Roadmap R3.13): reported before each page is handled.</summary>
public class PublishWithDescendantsProgress
{
    /// <summary>The page's place in the run, from 1 (the top page) to <see cref="Total"/>.</summary>
    public int Current { get; init; }

    /// <summary>The pages in the run: the top page and every page under it that isn't in the recycle bin.</summary>
    public int Total { get; init; }

    /// <summary>The page being handled.</summary>
    public Guid ContentId { get; init; }

    /// <summary>Its name.</summary>
    public string? Name { get; init; }
}
