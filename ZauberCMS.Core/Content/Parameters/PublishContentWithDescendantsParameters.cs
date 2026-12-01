using ZauberCMS.Core.Content.Models;

namespace ZauberCMS.Core.Content.Parameters;

/// <summary>What <c>IContentPublishingService.PublishContentWithDescendantsAsync</c> publishes (Roadmap R3.13).</summary>
public class PublishContentWithDescendantsParameters
{
    /// <summary>The page at the top: it and the pages under it are published.</summary>
    public Guid ContentId { get; set; }

    /// <summary>
    /// Also publish the pages under it that aren't published yet (drafts), and the pages under those. Off (the
    /// default), as Umbraco's <c>PublishBranchFilter.Default</c>, they are left as they are. The top page is
    /// published either way.
    /// </summary>
    public bool IncludeUnpublished { get; set; }

    /// <summary>
    /// Told before each page is handled: the page and its place in the run ("Publishing page 3 of 19…"). A
    /// <see cref="Progress{T}"/> made on the caller's thread posts to it (in Blazor, the circuit's).
    /// </summary>
    public IProgress<PublishWithDescendantsProgress>? Progress { get; set; }
}
