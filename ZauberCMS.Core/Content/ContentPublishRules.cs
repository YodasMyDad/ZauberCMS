using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using ZauberCMS.Core.Data;

namespace ZauberCMS.Core.Content;

/// <summary>
/// The rule every publish of a page keeps (Roadmap R3.6, RV-140): a page is published only when every page above it
/// is published and not in the recycle bin, as Umbraco's <c>ContentService.StrategyCanPublish</c> refuses a document
/// whose parent's path is not published (<c>IsPathPublished</c>). A root page has no parent and is never refused. The
/// front end serves a page by the same rule (ZA-960, RV-265): one under a page that is unpublished or binned since
/// keeps its own published state but is not served (<see cref="FindNotLiveAsync"/>).
/// </summary>
internal static class ContentPublishRules
{
    /// <summary>The page above that stops a publish: the highest one that is not live.</summary>
    /// <param name="Id">Its id.</param>
    /// <param name="Name">Its name.</param>
    /// <param name="IsParent">True when it is the page's own parent.</param>
    internal sealed record BlockingPage(Guid Id, string? Name, bool IsParent);

    /// <summary>
    /// The highest page above a page with parent <paramref name="parentId"/> and path <paramref name="path"/> (its
    /// ancestors' ids from the root, then its own, as <c>Content.Path</c> holds them) that is not published or is in
    /// the recycle bin; null when there is none, or when the page has no parent.
    /// </summary>
    public static async Task<BlockingPage?> FindUnpublishedAncestorAsync(IZauberDbContext dbContext, Guid contentId,
        Guid? parentId, IReadOnlyCollection<Guid> path, CancellationToken cancellationToken)
    {
        if (parentId is not { } parent)
        {
            return null;
        }

        var ancestorIds = AncestorIds(contentId, parentId, path);
        var ancestors = await dbContext.Contents.AsNoTracking()
            .Where(c => ancestorIds.Contains(c.Id))
            .Select(c => new { c.Id, c.Name, c.Published, c.Deleted })
            .ToDictionaryAsync(c => c.Id, cancellationToken);

        foreach (var id in ancestorIds)
        {
            if (ancestors.TryGetValue(id, out var ancestor) && (!ancestor.Published || ancestor.Deleted))
            {
                return new BlockingPage(ancestor.Id, ancestor.Name, ancestor.Id == parent);
            }
        }

        return null;
    }

    /// <summary>
    /// The pages above a page, as the rules read them: its <paramref name="path"/> from the root without the page
    /// itself, and its parent even when a stored path is out of date.
    /// </summary>
    public static List<Guid> AncestorIds(Guid contentId, Guid? parentId, IReadOnlyCollection<Guid> path)
    {
        var ancestorIds = path.Where(id => id != contentId).Distinct().ToList();
        if (parentId is { } parent && !ancestorIds.Contains(parent))
        {
            ancestorIds.Add(parent);
        }

        return ancestorIds;
    }

    /// <summary>
    /// Of <paramref name="ids"/>, the stored pages that are not published or are in the recycle bin: a page with one
    /// of them above it is not served (ZA-960, RV-265), as Umbraco's published cache leaves out a document whose
    /// ancestor path isn't published. One query. An id with no stored page is not among them, as the publish rule
    /// above doesn't count it, so a page that may be published is served.
    /// </summary>
    public static async Task<HashSet<Guid>> FindNotLiveAsync(IZauberDbContext dbContext, IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        var idList = ids as List<Guid> ?? ids.ToList();
        return (await dbContext.Contents.AsNoTracking()
                .Where(c => idList.Contains(c.Id) && (!c.Published || c.Deleted))
                .Select(c => c.Id)
                .ToListAsync(cancellationToken))
            .ToHashSet();
    }

    /// <summary>Why <paramref name="pageName"/> can't be published under <paramref name="blocking"/>, in the reader's language.</summary>
    public static string RefusalMessage(IStringLocalizer text, string? pageName, BlockingPage blocking) =>
        blocking.IsParent
            ? text["content_publishRefusedParentNotPublished", pageName ?? string.Empty, blocking.Name ?? string.Empty]
            : text["content_publishRefusedAncestorNotPublished", pageName ?? string.Empty, blocking.Name ?? string.Empty];
}
