using System.Linq.Expressions;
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
    /// Where the blocks of the element types <paramref name="elementTypeIds"/> are, decided by reachability, as a
    /// permanent delete decides which blocks go with a page: each block's page is found up its
    /// <c>RelatedContentId</c> chain, and that page's values are walked through <see cref="NestedContentTree"/>, live
    /// and through drafts (its own and its blocks'). A block the walk does not reach is looked for once more in the
    /// stored values that name it, up to their pages (data an older editor saved with another parent). A block no
    /// page reaches is <c>Unreached</c>: a removed property's or composition's value, or a block inside one, holds it
    /// (COMP-1). Recycled pages count; a block reached by a live value of one page counts as live. The pages are
    /// walked a hundred at a time, a level of all of them in one load, and the values naming the rest are found a
    /// chunk of blocks at a time (ZA-674: one scan per block and one load per level per page before).
    /// </summary>
    private static async Task<(Dictionary<Guid, BlockOwner> Reached, List<Guid> Unreached, Dictionary<Guid, Guid> TypeOf)>
        FindBlockOwnersAsync(IZauberDbContext dbContext, NestedContentTree tree,
            IReadOnlyCollection<Guid> elementTypeIds, CancellationToken cancellationToken)
    {
        var typeIds = elementTypeIds.Distinct().ToList();
        var blocks = await dbContext.Contents.AsNoTracking()
            .Where(x => typeIds.Contains(x.ContentTypeId) && x.IsNestedContent)
            .Select(x => new { x.Id, x.RelatedContentId, x.ContentTypeId })
            .ToListAsync(cancellationToken);
        var reached = new Dictionary<Guid, BlockOwner>();
        var typeOf = blocks.ToDictionary(b => b.Id, b => b.ContentTypeId);
        if (blocks.Count == 0)
        {
            return (reached, [], typeOf);
        }

        var blockIds = blocks.Select(b => b.Id).ToHashSet();
        var walkedPages = new HashSet<Guid>();

        // A page whose tree is over the limits (stored before they were enforced) was not walked to the end: what it
        // holds past them can't be told apart from what nothing holds (ZA-664)
        var truncatedPages = new Dictionary<Guid, BlockOwner>();

        async Task WalkPagesAsync(IEnumerable<Guid> pageIds)
        {
            foreach (var chunk in pageIds.Where(id => !walkedPages.Contains(id)).Distinct().Chunk(100))
            {
                var pages = (await tree.LoadAsync([.. chunk], cancellationToken)).Values
                    .Where(p => !p.IsNestedContent && walkedPages.Add(p.Id)).ToList();
                if (pages.Count == 0) continue;
                var liveWalks = await tree.WalkManyAsync(pages, useStoredDrafts: false, cancellationToken);
                var draftWalks = await tree.WalkManyAsync(pages.Select(NestedContentTree.WithStoredDraft).ToList(),
                    useStoredDrafts: true, cancellationToken);
                foreach (var page in pages)
                {
                    var liveReach = page.Deleted ? BlockReach.RecycleBin : BlockReach.Live;
                    var draftReach = page.Deleted ? BlockReach.RecycleBin : BlockReach.Draft;
                    var live = liveWalks[page.Id].Ids;
                    foreach (var id in live.Where(blockIds.Contains))
                    {
                        reached[id] = new BlockOwner(page.Id, page.Name, liveReach);
                    }

                    foreach (var id in draftWalks[page.Id].Ids.Where(id => blockIds.Contains(id) && !live.Contains(id)))
                    {
                        reached.TryAdd(id, new BlockOwner(page.Id, page.Name, draftReach));
                    }

                    if (liveWalks[page.Id].Truncated || draftWalks[page.Id].Truncated)
                    {
                        truncatedPages[page.Id] = new BlockOwner(page.Id, page.Name, liveReach);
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
            var holdersOf = await FindHoldersAsync(dbContext, rest, cancellationToken);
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

        return (reached, blockIds.Where(id => !reached.ContainsKey(id)).ToList(), typeOf);
    }

    /// <summary>
    /// The items whose stored values name each of <paramref name="blockIds"/>: one query per chunk of blocks (a value
    /// holding any of them), matched to each block in memory ignoring case. An id is looked for as written lower case
    /// and upper case, so every provider finds both (SQL Server's LIKE ignores case, PostgreSQL's and SQLite's don't)
    /// with no LOWER() on the value in each of the chunk's terms (ZA-681, ZA-691); the ids go as parameters, so a chunk
    /// of one size has one plan.
    /// </summary>
    private static async Task<Dictionary<Guid, List<Guid>>> FindHoldersAsync(IZauberDbContext dbContext,
        List<Guid> blockIds, CancellationToken cancellationToken)
    {
        var holdersOf = blockIds.ToDictionary(id => id, _ => new List<Guid>());
        var value = Expression.Parameter(typeof(ContentPropertyValue), "v");
        var valueText = Expression.Property(value, nameof(ContentPropertyValue.Value));
        var contains = typeof(string).GetMethod(nameof(string.Contains), [typeof(string)])!;
        foreach (var chunk in blockIds.Chunk(50))
        {
            var texts = chunk.Select(id => id.ToString()).ToList();
            Expression? any = null;
            foreach (var text in texts.SelectMany(t => new[] { t, t.ToUpperInvariant() }))
            {
                // A member of an object, as a closure is: EF sends it as a parameter, not as a literal in the SQL
                var parameter = Expression.Property(Expression.Constant(new QueryValue(text)), nameof(QueryValue.Text));
                Expression test = Expression.Call(valueText, contains, parameter);
                any = any == null ? test : Expression.OrElse(any, test);
            }

            var rows = await dbContext.ContentPropertyValues.AsNoTracking()
                .Where(Expression.Lambda<Func<ContentPropertyValue, bool>>(any!, value))
                .Select(v => new { v.ContentId, v.Value })
                .ToListAsync(cancellationToken);
            for (var i = 0; i < chunk.Length; i++)
            {
                holdersOf[chunk[i]].AddRange(rows
                    .Where(r => r.Value.Contains(texts[i], StringComparison.OrdinalIgnoreCase))
                    .Select(r => r.ContentId).Distinct());
            }
        }

        return holdersOf;
    }

    /// <summary>A value a built query reads as a parameter.</summary>
    private sealed class QueryValue(string text)
    {
        public string Text { get; } = text;
    }

    /// <summary>
    /// For each start, the page found by following <c>RelatedContentId</c> from the given item (the item itself when
    /// it is a page), however deep: stored data can nest deeper than a save allows (ZA-672). A start whose chain ends
    /// (no parent, a missing row) or comes back to an item it passed has none. Internal for its test (ZA-689).
    /// </summary>
    internal static async Task<Dictionary<Guid, Guid>> ClimbToPagesAsync(IZauberDbContext dbContext,
        Dictionary<Guid, Guid?> starts, CancellationToken cancellationToken, Action<int>? rounds = null)
    {
        var pages = new Dictionary<Guid, Guid>();
        var at = starts.Where(s => s.Value != null).ToDictionary(s => s.Key, s => s.Value!.Value);
        // A cycle check per start (Brent's): a few values each, not the items each passed (ZA-682), and a looped start
        // ends within about twice the chain's length up to and around its loop, not after as many steps as rows read
        // (ZA-689)
        var cycle = at.ToDictionary(s => s.Key, s => (Tortoise: s.Value, Power: 1, Lam: 0));
        var rows = new Dictionary<Guid, (bool IsNestedContent, Guid? RelatedContentId)>();
        var round = 0;
        while (at.Count > 0)
        {
            round++;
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
                    continue;
                }

                if (row.RelatedContentId is not { } parent)
                {
                    continue;
                }

                var (tortoise, power, lam) = cycle[start];
                if (power == lam)
                {
                    tortoise = id;
                    power *= 2;
                    lam = 0;
                }

                cycle[start] = (tortoise, power, lam + 1);
                if (parent != tortoise)
                {
                    next[start] = parent;
                }
            }

            at = next;
        }

        rounds?.Invoke(round);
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

        // Every element type's blocks in one walk, not one per type (ZA-674)
        var elementTypeIds = types.Where(t => t.IsElementType).Select(t => t.Id).ToList();
        var (reached, unreached, typeOf) = elementTypeIds.Count == 0
            ? ([], [], [])
            : await FindBlockOwnersAsync(dbContext, new NestedContentTree(dbContext, extensionManager, logger),
                elementTypeIds, cancellationToken);
        var reachByType = reached.GroupBy(r => typeOf[r.Key])
            .ToDictionary(g => g.Key, g => g.Select(r => r.Value.Reach).ToList());
        var unreachedByType = unreached.GroupBy(id => typeOf[id]).ToDictionary(g => g.Key, g => g.Count());
        var pagesByType = await BlockPagesAsync(dbContext, reached, typeOf, cancellationToken);
        foreach (var type in types)
        {
            var count = byType.GetValueOrDefault(type.Id);
            var usage = new ContentTypeUsage { Pages = count?.Pages ?? 0, RecycledPages = count?.Recycled ?? 0 };
            if (type.IsElementType)
            {
                var reaches = reachByType.GetValueOrDefault(type.Id) ?? [];
                usage.LiveBlocks = reaches.Count(r => r == BlockReach.Live);
                usage.DraftBlocks = reaches.Count(r => r == BlockReach.Draft);
                usage.RecycledBlocks = reaches.Count(r => r == BlockReach.RecycleBin);
                usage.UnreachedBlocks = unreachedByType.GetValueOrDefault(type.Id);
                usage.BlockPages = pagesByType.GetValueOrDefault(type.Id) ?? [];
            }

            type.Usage = usage;
        }
    }

    /// <summary>
    /// Each element type's pages that hold its blocks (<see cref="ContentTypeUsage.BlockPages"/>), each page once with
    /// the strongest way it holds one (live, then draft, then the recycle bin), in that order and by name, with its URL
    /// and type (one query for every page).
    /// </summary>
    private static async Task<Dictionary<Guid, List<ContentTypeUsagePage>>> BlockPagesAsync(IZauberDbContext dbContext,
        Dictionary<Guid, BlockOwner> reached, Dictionary<Guid, Guid> typeOf, CancellationToken cancellationToken)
    {
        if (reached.Count == 0)
        {
            return [];
        }

        var pageIds = reached.Values.Select(o => o.PageId).Distinct().ToList();
        var pages = new Dictionary<Guid, (string? Url, Guid ContentTypeId, bool Published)>();
        foreach (var chunk in pageIds.Chunk(500))
        {
            foreach (var page in await dbContext.Contents.AsNoTracking()
                         .Where(c => chunk.Contains(c.Id))
                         .Select(c => new { c.Id, c.Url, c.ContentTypeId, c.Published })
                         .ToListAsync(cancellationToken))
            {
                pages[page.Id] = (page.Url, page.ContentTypeId, page.Published);
            }
        }

        return reached.GroupBy(r => typeOf[r.Key]).ToDictionary(g => g.Key, g => g
            .Select(r => r.Value)
            .GroupBy(o => o.PageId)
            .Select(p => p.OrderBy(o => o.Reach).First())
            .OrderBy(o => o.Reach)
            .ThenBy(o => o.PageName, StringComparer.CurrentCultureIgnoreCase)
            .Select(o => new ContentTypeUsagePage(o.PageId, o.PageName, pages.GetValueOrDefault(o.PageId).Url,
                pages.GetValueOrDefault(o.PageId).ContentTypeId, o.Reach switch
            {
                // A page's saved values are what the site shows only while it is published (ZA-1284)
                BlockReach.Live when !pages.GetValueOrDefault(o.PageId).Published => ContentTypeUsageState.NotPublished,
                BlockReach.Live => ContentTypeUsageState.Live,
                BlockReach.Draft => ContentTypeUsageState.Draft,
                _ => ContentTypeUsageState.RecycleBin
            }))
            .ToList());
    }
}
