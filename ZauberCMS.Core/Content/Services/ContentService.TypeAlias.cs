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
    /// with the type, so the save hooks see every row (a version as its id, page, number and the snapshot written,
    /// ZA-962). The rows' <c>DateUpdated</c> stays: it is no edit of the page,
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
        // id may be there for another reason. Every version is kept, a recycled or deleted item's too. A version is
        // read as its id and the one column a pass rewrites, a batch at a time, never whole (its property snapshots
        // are the biggest column), and written back as that column alone (ZA-962)
        var versions = new Dictionary<Guid, ContentVersion>();
        foreach (var chunk in (await VersionIdsNamingAsync(dbContext, nameof(ContentVersion.Snapshot), typeId,
                     cancellationToken)).Chunk(TypeAliasVersionBatch))
        {
            foreach (var row in await dbContext.ContentVersions.AsNoTracking()
                         .Where(v => chunk.Contains(v.Id))
                         .Select(v => new { v.Id, v.ContentId, v.VersionNumber, v.Snapshot })
                         .ToListAsync(cancellationToken))
            {
                if (row.Snapshot.ContentTypeId == typeId &&
                    !string.Equals(row.Snapshot.ContentTypeAlias, newAlias, StringComparison.Ordinal))
                {
                    row.Snapshot.ContentTypeAlias = newAlias;
                    var version = VersionToWrite(dbContext, versions, row.Id, row.ContentId, row.VersionNumber);
                    version.Snapshot = row.Snapshot;
                    dbContext.Entry(version).Property(nameof(ContentVersion.Snapshot)).IsModified = true;
                }
            }
        }

        if (!hasBlocks)
        {
            return;
        }

        foreach (var chunk in (await VersionIdsNamingAsync(dbContext, nameof(ContentVersion.BlockListSnapshots),
                     typeId, cancellationToken)).Chunk(TypeAliasVersionBatch))
        {
            foreach (var row in await dbContext.ContentVersions.AsNoTracking()
                         .Where(v => chunk.Contains(v.Id))
                         .Select(v => new { v.Id, v.ContentId, v.VersionNumber, v.BlockListSnapshots })
                         .ToListAsync(cancellationToken))
            {
                var changed = false;
                foreach (var block in row.BlockListSnapshots.Where(s => s.ContentSnapshot.ContentTypeId == typeId &&
                             !string.Equals(s.ContentSnapshot.ContentTypeAlias, newAlias, StringComparison.Ordinal)))
                {
                    block.ContentSnapshot.ContentTypeAlias = newAlias;
                    changed = true;
                }

                if (changed)
                {
                    var version = VersionToWrite(dbContext, versions, row.Id, row.ContentId, row.VersionNumber);
                    version.BlockListSnapshots = row.BlockListSnapshots;
                    dbContext.Entry(version).Property(nameof(ContentVersion.BlockListSnapshots)).IsModified = true;
                }
            }
        }
    }

    /// <summary>How many versions a type alias change reads at a time (ZA-962).</summary>
    internal const int TypeAliasVersionBatch = 200;

    /// <summary>The ids of the versions whose JSON column <paramref name="column"/> has <paramref name="typeId"/> in it.</summary>
    private static Task<List<Guid>> VersionIdsNamingAsync(IZauberDbContext dbContext, string column, Guid typeId,
        CancellationToken cancellationToken) =>
        dbContext.ContentVersions.WhereJsonColumnContains(column, typeId)
            .Select(v => v.Id)
            .ToListAsync(cancellationToken);

    /// <summary>
    /// The version <paramref name="id"/> as the type save writes it: a row attached with its id, page and number and
    /// no other value read, so only the snapshot columns marked modified on it are written (<c>UPDATE … SET …</c>),
    /// through <c>SaveChangesAndLog</c> with the type, whose save hooks see that row. One per version, for both passes.
    /// </summary>
    private static ContentVersion VersionToWrite(IZauberDbContext dbContext, Dictionary<Guid, ContentVersion> versions,
        Guid id, Guid contentId, int versionNumber)
    {
        if (versions.TryGetValue(id, out var version))
        {
            return version;
        }

        // A version this context already tracks (nothing in the type save loads one now) is changed where it is
        version = dbContext.ContentVersions.Local.FindEntry(id)?.Entity;
        if (version == null)
        {
            version = new ContentVersion { Id = id, ContentId = contentId, VersionNumber = versionNumber };
            dbContext.ContentVersions.Attach(version);
        }

        versions[id] = version;
        return version;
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
