using Microsoft.EntityFrameworkCore;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;

namespace ZauberCMS.Core.Content.Services;

// What uses a content type, and where an element type's blocks are (Roadmap RB.1, RB.7)
public partial class ContentService
{
    /// <summary>How a page reaches a block: its saved values, only its pending draft, or it is in the recycle bin.</summary>
    private enum BlockReach
    {
        Live,
        Draft,
        RecycleBin
    }

    /// <summary>The page that reaches a block, and how.</summary>
    private sealed record BlockOwner(Guid PageId, string? PageName, BlockReach Reach);

    /// <summary>
    /// Where the blocks of the element type <paramref name="elementTypeId"/> are, decided by reachability, as a
    /// permanent delete decides which blocks go with a page: each block's page is found up its
    /// <c>RelatedContentId</c> chain, and that page's values are walked through <see cref="NestedContentTree"/>, live
    /// and through drafts (its own and its blocks'). A block the walk does not reach is looked for once more in the
    /// stored values that name it, up to their pages (data an older editor saved with another parent). A block no
    /// page reaches is <c>Unreached</c>: a removed property's or composition's value, or a block inside one, holds it
    /// (COMP-1). Recycled pages count; a block reached by a live value of one page counts as live.
    /// </summary>
    private static async Task<(Dictionary<Guid, BlockOwner> Reached, List<Guid> Unreached)> FindBlockOwnersAsync(
        IZauberDbContext dbContext, NestedContentTree tree, Guid elementTypeId, CancellationToken cancellationToken)
    {
        var blocks = await dbContext.Contents.AsNoTracking()
            .Where(x => x.ContentTypeId == elementTypeId && x.IsNestedContent)
            .Select(x => new { x.Id, x.RelatedContentId })
            .ToListAsync(cancellationToken);
        var reached = new Dictionary<Guid, BlockOwner>();
        if (blocks.Count == 0)
        {
            return (reached, []);
        }

        var blockIds = blocks.Select(b => b.Id).ToHashSet();
        var walkedPages = new HashSet<Guid>();

        // A page whose tree is over the limits (stored before they were enforced) was not walked to the end: what it
        // holds past them can't be told apart from what nothing holds (ZA-TBD)
        var truncatedPages = new Dictionary<Guid, BlockOwner>();

        async Task WalkPagesAsync(IEnumerable<Guid> pageIds)
        {
            foreach (var chunk in pageIds.Where(id => !walkedPages.Contains(id)).Distinct().Chunk(100))
            {
                foreach (var page in (await tree.LoadAsync([.. chunk], cancellationToken)).Values
                             .Where(p => !p.IsNestedContent && walkedPages.Add(p.Id)))
                {
                    var liveWalk = await tree.WalkAsync(page, null, useStoredDrafts: false, cancellationToken);
                    var draftWalk = await tree.WalkAsync(NestedContentTree.WithStoredDraft(page), null,
                        useStoredDrafts: true, cancellationToken);
                    var live = liveWalk.Ids;
                    foreach (var id in live.Where(blockIds.Contains))
                    {
                        reached[id] = new BlockOwner(page.Id, page.Name,
                            page.Deleted ? BlockReach.RecycleBin : BlockReach.Live);
                    }

                    foreach (var id in draftWalk.Ids.Where(id => blockIds.Contains(id) && !live.Contains(id)))
                    {
                        reached.TryAdd(id, new BlockOwner(page.Id, page.Name,
                            page.Deleted ? BlockReach.RecycleBin : BlockReach.Draft));
                    }

                    if (liveWalk.Truncated || draftWalk.Truncated)
                    {
                        truncatedPages[page.Id] = new BlockOwner(page.Id, page.Name,
                            page.Deleted ? BlockReach.RecycleBin : BlockReach.Live);
                    }
                }
            }
        }

        // A block not reached whose page was not walked to the end counts as that page's
        void CountTruncated(Guid blockId, Guid? pageId)
        {
            if (!reached.ContainsKey(blockId) && pageId is { } id && truncatedPages.TryGetValue(id, out var owner))
            {
                reached[blockId] = owner;
            }
        }

        // Up each block's chain of parents to its page
        var chainPages = await ClimbToPagesAsync(dbContext,
            blocks.ToDictionary(b => b.Id, b => b.RelatedContentId), cancellationToken);
        await WalkPagesAsync(chainPages.Values);
        foreach (var id in blockIds)
        {
            CountTruncated(id, chainPages.TryGetValue(id, out var page) ? page : null);
        }

        // The rest: the items whose stored values name the block, and their pages
        var rest = blockIds.Where(id => !reached.ContainsKey(id)).ToList();
        if (rest.Count > 0)
        {
            var holdersOf = new Dictionary<Guid, List<Guid>>();
            foreach (var id in rest)
            {
                var idText = id.ToString();
                holdersOf[id] = await dbContext.ContentPropertyValues.AsNoTracking()
                    .Where(v => v.Value.Contains(idText))
                    .Select(v => v.ContentId)
                    .Distinct()
                    .ToListAsync(cancellationToken);
            }

            var holders = holdersOf.Values.SelectMany(h => h).ToHashSet();
            holders.ExceptWith(blockIds.Where(reached.ContainsKey));
            if (holders.Count > 0)
            {
                var holderPages = await ClimbToPagesAsync(dbContext,
                    holders.ToDictionary(h => h, h => (Guid?)h), cancellationToken);
                await WalkPagesAsync(holderPages.Values);
                foreach (var (id, blockHolders) in holdersOf)
                {
                    foreach (var holder in blockHolders)
                    {
                        CountTruncated(id, holderPages.TryGetValue(holder, out var page) ? page : null);
                    }
                }
            }
        }

        return (reached, blockIds.Where(id => !reached.ContainsKey(id)).ToList());
    }

    /// <summary>
    /// For each start, the page found by following <c>RelatedContentId</c> from the given item (the item itself when
    /// it is a page), however deep: stored data can nest deeper than a save allows (ZA-TBD). A start whose chain ends
    /// (no parent, a missing row) or comes back to an item it passed has none.
    /// </summary>
    private static async Task<Dictionary<Guid, Guid>> ClimbToPagesAsync(IZauberDbContext dbContext,
        Dictionary<Guid, Guid?> starts, CancellationToken cancellationToken)
    {
        var pages = new Dictionary<Guid, Guid>();
        var at = starts.Where(s => s.Value != null).ToDictionary(s => s.Key, s => s.Value!.Value);
        var passed = at.ToDictionary(s => s.Key, s => new HashSet<Guid> { s.Value });
        var rows = new Dictionary<Guid, (bool IsNestedContent, Guid? RelatedContentId)>();
        while (at.Count > 0)
        {
            var unknown = at.Values.Where(id => !rows.ContainsKey(id)).Distinct().ToList();
            foreach (var chunk in unknown.Chunk(500))
            {
                foreach (var row in await dbContext.Contents.AsNoTracking()
                             .Where(c => chunk.Contains(c.Id))
                             .Select(c => new { c.Id, c.IsNestedContent, c.RelatedContentId })
                             .ToListAsync(cancellationToken))
                {
                    rows[row.Id] = (row.IsNestedContent, row.RelatedContentId);
                }
            }

            var next = new Dictionary<Guid, Guid>();
            foreach (var (start, id) in at)
            {
                if (!rows.TryGetValue(id, out var row))
                {
                    continue;
                }

                if (!row.IsNestedContent)
                {
                    pages[start] = id;
                }
                else if (row.RelatedContentId is { } parent && passed[start].Add(parent))
                {
                    next[start] = parent;
                }
            }

            at = next;
        }

        return pages;
    }

    /// <summary>
    /// The refusal of an element type delete while pages reach its blocks: the pages by name, each with its state
    /// (live, draft, recycle bin; the first five, then how many more), as the language delete names its pages.
    /// </summary>
    private string ElementTypeInUseMessage(ContentType elementType, Dictionary<Guid, BlockOwner> reached)
    {
        var pages = reached.Values
            .GroupBy(o => o.PageId)
            .Select(g => g.OrderBy(o => o.Reach).First())
            .OrderBy(o => o.Reach == BlockReach.RecycleBin)
            .ThenBy(o => o.PageName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        var named = pages.Take(5).Select(o =>
        {
            var name = o.PageName.IsNullOrWhiteSpace() ? text["content_usageNoName"].Value : o.PageName!;
            return (o.Reach switch
            {
                BlockReach.Live => text["content_usageLive", name],
                BlockReach.Draft => text["content_usageDraft", name],
                _ => text["content_usageRecycleBin", name]
            }).Value;
        }).ToList();
        var names = string.Join(", ", named);
        if (pages.Count > named.Count)
        {
            names = text.Plural("content_usageNamesAndMore", pages.Count - named.Count, names).Value;
        }

        return text.Plural("content_elementTypeInUseOn", pages.Count, elementType.Name ?? string.Empty, names).Value;
    }

    /// <summary>
    /// Fills <see cref="ContentType.Usage"/> of <paramref name="types"/> (<see cref="Parameters.QueryContentTypesParameters.IncludeUsage"/>):
    /// one grouped count of the pages of all of them, and for each element type the walk of
    /// <see cref="FindBlockOwnersAsync"/>.
    /// </summary>
    private async Task FillUsageAsync(IZauberDbContext dbContext, List<ContentType> types,
        CancellationToken cancellationToken)
    {
        if (types.Count == 0)
        {
            return;
        }

        var ids = types.Select(t => t.Id).Distinct().ToList();
        var counts = await dbContext.Contents.AsNoTracking()
            .Where(c => !c.IsNestedContent && ids.Contains(c.ContentTypeId))
            .GroupBy(c => c.ContentTypeId)
            .Select(g => new { TypeId = g.Key, Pages = g.Count(), Recycled = g.Count(c => c.Deleted) })
            .ToListAsync(cancellationToken);
        var byType = counts.ToDictionary(c => c.TypeId);

        var tree = new NestedContentTree(dbContext, extensionManager, logger);
        foreach (var type in types)
        {
            var count = byType.GetValueOrDefault(type.Id);
            var usage = new ContentTypeUsage { Pages = count?.Pages ?? 0, RecycledPages = count?.Recycled ?? 0 };
            if (type.IsElementType)
            {
                var (reached, unreached) = await FindBlockOwnersAsync(dbContext, tree, type.Id, cancellationToken);
                usage.LiveBlocks = reached.Values.Count(o => o.Reach == BlockReach.Live);
                usage.DraftBlocks = reached.Values.Count(o => o.Reach == BlockReach.Draft);
                usage.RecycledBlocks = reached.Values.Count(o => o.Reach == BlockReach.RecycleBin);
                usage.UnreachedBlocks = unreached.Count;
            }

            type.Usage = usage;
        }
    }
}
