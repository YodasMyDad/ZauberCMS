using Microsoft.EntityFrameworkCore;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Extensions;

namespace ZauberCMS.Core.Content.Services;

// A content type's alias on its pages and blocks (RB.8): every item stores it (Content.ContentTypeAlias), block views
// are matched on it and site code reads it, so a type save that changes it writes the new one wherever it is stored.
public partial class ContentService
{
    /// <summary>
    /// Stages a change of the type's alias from <paramref name="stored"/>'s to <paramref name="newAlias"/> on what
    /// stores it (RB.8): the type's pages and blocks (recycled ones too), their stored drafts, and the version
    /// snapshots, a page's own and a block's in its page's versions. Staged on <paramref name="dbContext"/>, saved
    /// with the type, so the save hooks see every row. The rows' <c>DateUpdated</c> stays: it is no edit of the page,
    /// and an editor with it open saves it as usual (the save takes the type's alias then). Umbraco stores no type
    /// alias on content, only the type's id (<c>ContentDto</c>, and a block's <c>BlockItemData.ContentTypeKey</c>).
    /// </summary>
    /// <param name="hasBlocks">Whether the type is, or becomes, an element type: only then are the block snapshots in
    /// pages' versions read.</param>
    private static async Task StageTypeAliasChangeAsync(IZauberDbContext dbContext, ContentType stored, string newAlias,
        bool hasBlocks, CancellationToken cancellationToken)
    {
        var typeId = stored.Id;
        // Compared here, not in the query: SQL Server's comparison ignores case, and a change of case is a change
        foreach (var item in await dbContext.Contents.AsTracking()
                     .Where(c => c.ContentTypeId == typeId)
                     .ToListAsync(cancellationToken))
        {
            if (!string.Equals(item.ContentTypeAlias, newAlias, StringComparison.Ordinal))
            {
                item.ContentTypeAlias = newAlias;
            }
        }

        // Drafts hold the item as JSON
        var draftIds = await dbContext.Contents.AsNoTracking()
            .Where(c => c.ContentTypeId == typeId && c.UnpublishedContentId != null)
            .Select(c => c.UnpublishedContentId!.Value)
            .ToListAsync(cancellationToken);
        foreach (var chunk in draftIds.Chunk(500))
        {
            foreach (var draft in await dbContext.UnpublishedContent.AsTracking()
                         .Where(d => chunk.Contains(d.Id))
                         .ToListAsync(cancellationToken))
            {
                if (!string.Equals(draft.JsonContent.ContentTypeAlias, newAlias, StringComparison.Ordinal))
                {
                    draft.JsonContent.ContentTypeAlias = newAlias;
                }
            }
        }

        // Versions hold their snapshots as JSON: found by the type's id in it, and checked member by member, as the
        // id may be there for another reason. Every version is kept, a recycled or deleted item's too
        foreach (var version in await dbContext.ContentVersions
                     .WhereJsonColumnContains(nameof(ContentVersion.Snapshot), typeId)
                     .AsTracking()
                     .ToListAsync(cancellationToken))
        {
            if (version.Snapshot.ContentTypeId == typeId &&
                !string.Equals(version.Snapshot.ContentTypeAlias, newAlias, StringComparison.Ordinal))
            {
                version.Snapshot.ContentTypeAlias = newAlias;
            }
        }

        if (!hasBlocks)
        {
            return;
        }

        foreach (var version in await dbContext.ContentVersions
                     .WhereJsonColumnContains(nameof(ContentVersion.BlockListSnapshots), typeId)
                     .AsTracking()
                     .ToListAsync(cancellationToken))
        {
            foreach (var block in version.BlockListSnapshots.Where(s => s.ContentSnapshot.ContentTypeId == typeId &&
                         !string.Equals(s.ContentSnapshot.ContentTypeAlias, newAlias, StringComparison.Ordinal)))
            {
                block.ContentSnapshot.ContentTypeAlias = newAlias;
            }
        }
    }

    /// <summary>
    /// Gives each of <paramref name="items"/> the alias its type has now (RB.8): a copy opened before the type's alias
    /// changed sends the old one, and would store it again. One query for their types; an item whose type is gone
    /// keeps the alias it has.
    /// </summary>
    private static async Task StampTypeAliasesAsync(IZauberDbContext dbContext, IReadOnlyCollection<Models.Content> items,
        CancellationToken cancellationToken)
    {
        var typeIds = items.Select(i => i.ContentTypeId).Distinct().ToList();
        // Only the aliases, untracked: a tracked type is tied to the caller's item when it is added, and an item refused
        // and saved again would then insert the type a second time (ZA-384)
        var aliases = await dbContext.ContentTypes.AsNoTracking()
            .Where(t => typeIds.Contains(t.Id))
            .Select(t => new { t.Id, t.Alias })
            .ToDictionaryAsync(t => t.Id, t => t.Alias, cancellationToken);
        foreach (var item in items)
        {
            if (aliases.TryGetValue(item.ContentTypeId, out var alias) && !alias.IsNullOrWhiteSpace())
            {
                item.ContentTypeAlias = alias;
            }
        }
    }
}
