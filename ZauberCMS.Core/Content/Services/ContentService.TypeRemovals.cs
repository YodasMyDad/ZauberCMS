using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tags.Services;

namespace ZauberCMS.Core.Content.Services;

// What a content type save takes off the content already stored (Roadmap RB.5)
public partial class ContentService
{
    /// <summary>
    /// Stages what a type save deletes when the type no longer has a property it had: a property or a tab's
    /// properties taken off, or a composition taken off, and for a composition what every type using it loses (COMP-3,
    /// the Umbraco way: <c>ContentTypeRepositoryBase.DeletePropertyType</c> deletes a removed property's data). The
    /// properties are compared through <see cref="ContentTypeCompositions"/>, before (<paramref name="stored"/> and the
    /// stored compositions) and after (<paramref name="incoming"/>). On every page and block of those types, in the
    /// recycle bin too: their values and the values in their pending drafts, the blocks those values held (walked with
    /// the old definition, which is still the stored one) with everything below them, except blocks the item's other
    /// values still reach, and their tag links. Returns what that is; nothing is saved.
    /// </summary>
    private async Task<ContentTypeRemovalImpact> StageRemovalsAsync(IZauberDbContext dbContext, ContentType stored,
        ContentType incoming, Dictionary<Guid, ContentType> others, CancellationToken cancellationToken)
    {
        var impact = new ContentTypeRemovalImpact();
        var before = others.Values.Append(stored).ToList();
        var after = others.Values.Append(incoming).ToList();

        // The types whose pages and blocks lose properties: this one, and for a composition every type using it
        var removedByType = new Dictionary<Guid, (HashSet<Guid> Removed, List<PropertyType> Old)>();
        void Diff(ContentType oldType, ContentType newType)
        {
            var old = ContentTypeCompositions.PropertiesOf(oldType, before);
            var kept = ContentTypeCompositions.PropertiesOf(newType, after).Select(p => p.Id).ToHashSet();
            var removed = old.Select(p => p.Id).Where(id => !kept.Contains(id)).ToHashSet();
            if (removed.Count > 0)
            {
                removedByType[oldType.Id] = (removed, old);
            }
        }

        Diff(stored, incoming);
        if (stored.IsComposition)
        {
            foreach (var type in others.Values.Where(t =>
                         ContentTypeCompositions.CompositionIdsOf(t).Contains(stored.Id)))
            {
                Diff(type, type);
            }
        }

        if (removedByType.Count == 0)
        {
            return impact;
        }

        var tree = new NestedContentTree(dbContext, extensionManager, logger);
        var pages = new HashSet<Guid>();
        var changedBlocks = new HashSet<Guid>();
        var heldBlocks = new HashSet<Guid>();
        var changedItems = new List<Models.Content>();
        // What the items that lose a block list still have, to keep the blocks those values reach
        var remaining = new List<(Models.Content Values, bool UseStoredDrafts)>();

        foreach (var (typeId, (removed, old)) in removedByType)
        {
            var removedIds = removed.ToList();
            var nested = new Dictionary<Guid, INestedContentReferenceProvider>();
            foreach (var property in old.Where(p => removed.Contains(p.Id) && p.ComponentAlias != null))
            {
                if (tree.Providers.TryGetValue(property.ComponentAlias!, out var provider))
                {
                    nested[property.Id] = provider;
                }
            }

            // Saved values
            var items = await dbContext.Contents.AsTracking()
                .Include(c => c.PropertyData)
                .Where(c => c.ContentTypeId == typeId &&
                            c.PropertyData.Any(v => removedIds.Contains(v.ContentTypePropertyId)))
                .ToListAsync(cancellationToken);
            foreach (var item in items)
            {
                var heldBefore = heldBlocks.Count;
                foreach (var value in item.PropertyData.Where(v => removed.Contains(v.ContentTypePropertyId)).ToList())
                {
                    impact.Values++;
                    if (nested.TryGetValue(value.ContentTypePropertyId, out var provider))
                    {
                        heldBlocks.UnionWith(provider.GetReferencedIds(value.Value));
                    }

                    dbContext.ContentPropertyValues.Remove(value);
                }

                (item.IsNestedContent ? changedBlocks : pages).Add(item.Id);
                changedItems.Add(item);
                if (heldBlocks.Count > heldBefore)
                {
                    remaining.Add((Without(item, item.PropertyData, removed), false));
                }
            }

            // Pending drafts, their values as JSON
            var drafted = await dbContext.Contents.AsNoTracking()
                .Where(c => c.ContentTypeId == typeId && c.UnpublishedContentId != null)
                .Select(c => new { c.Id, c.IsNestedContent, DraftId = c.UnpublishedContentId!.Value })
                .ToListAsync(cancellationToken);
            foreach (var chunk in drafted.Chunk(500))
            {
                var draftIds = chunk.Select(d => d.DraftId).ToList();
                var drafts = await dbContext.UnpublishedContent.AsTracking()
                    .Where(d => draftIds.Contains(d.Id))
                    .ToDictionaryAsync(d => d.Id, cancellationToken);
                foreach (var owner in chunk)
                {
                    if (!drafts.TryGetValue(owner.DraftId, out var draft))
                    {
                        continue;
                    }

                    var gone = draft.JsonContent.PropertyData.Where(v => removed.Contains(v.ContentTypePropertyId))
                        .ToList();
                    if (gone.Count == 0)
                    {
                        continue;
                    }

                    var heldBefore = heldBlocks.Count;
                    foreach (var value in gone)
                    {
                        impact.Values++;
                        if (nested.TryGetValue(value.ContentTypePropertyId, out var provider))
                        {
                            heldBlocks.UnionWith(provider.GetReferencedIds(value.Value));
                        }

                        draft.JsonContent.PropertyData.Remove(value);
                    }

                    (owner.IsNestedContent ? changedBlocks : pages).Add(owner.Id);
                    if (heldBlocks.Count > heldBefore)
                    {
                        remaining.Add((Without(new Models.Content { Id = owner.Id, ContentTypeId = typeId },
                            draft.JsonContent.PropertyData, removed), true));
                    }
                }
            }
        }

        // The blocks the removed values held, with everything below them, but not what the items' other values reach
        var deleted = new HashSet<Guid>();
        if (heldBlocks.Count > 0)
        {
            foreach (var block in (await tree.LoadAsync(heldBlocks.ToList(), cancellationToken)).Values
                         .Where(b => b.IsNestedContent))
            {
                deleted.Add(block.Id);
                deleted.UnionWith((await tree.WalkAsync(block, null, useStoredDrafts: false, cancellationToken)).Ids);
                deleted.UnionWith((await tree.WalkAsync(NestedContentTree.WithStoredDraft(block), null,
                    useStoredDrafts: true, cancellationToken)).Ids);
            }

            // With the new definition: a block below a kept one that only a removed value held goes too (ZA-TBD)
            var keepTree = new NestedContentTree(dbContext, extensionManager, logger,
                removedByType.ToDictionary(r => r.Key, r => r.Value.Removed));
            foreach (var (values, useStoredDrafts) in remaining)
            {
                deleted.ExceptWith((await keepTree.WalkAsync(values, null, useStoredDrafts, cancellationToken)).Ids);
            }

            impact.DeletedBlocks = (await tree.StageDeleteAsync(deleted, cancellationToken)).Count;
        }

        // The tag links the remaining values give (a removed tag property's go); deleted blocks lose theirs above
        await ContentTagLinks.StageAsync(dbContext, extensionManager,
            changedItems.Where(i => !deleted.Contains(i.Id)).ToList(), cancellationToken);

        changedBlocks.ExceptWith(deleted);
        impact.Pages = pages.Count;
        impact.ChangedBlocks = changedBlocks.Count;
        if (impact.DeletesContent)
        {
            logger.LogInformation("Saving content type {ContentTypeId} deletes {Values} value(s) and {Blocks} block(s)",
                stored.Id, impact.Values, impact.DeletedBlocks);
        }

        return impact;
    }

    /// <summary>A copy of the item for a walk, with only the values of properties it keeps.</summary>
    private static Models.Content Without(Models.Content item, IEnumerable<ContentPropertyValue> values,
        HashSet<Guid> removed) => new()
    {
        Id = item.Id,
        ContentTypeId = item.ContentTypeId,
        PropertyData = values.Where(v => !removed.Contains(v.ContentTypePropertyId)).ToList()
    };
}
