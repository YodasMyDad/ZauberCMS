using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ZauberCMS.Core.Content.Mapping;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tags.Services;

namespace ZauberCMS.Core.Content.Services;

// Saving a page together with its blocks (Docs/BlockListEditor.md).
public partial class ContentService
{
    /// <summary>
    /// <see cref="SaveContentAsync"/> for a save of the item's values: the item and its blocks as one change (see
    /// <see cref="SaveContentParameters.Blocks"/>).
    /// </summary>
    private async Task<HandlerResult<Models.Content>> SaveWithBlocksAsync(SaveContentParameters parameters,
        CancellationToken cancellationToken)
    {
        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
        var user = await currentUserAccessor.GetUserAsync(cancellationToken);
        var handlerResult = new HandlerResult<Models.Content>();

        var root = parameters.Content;
        if (root == null)
        {
            handlerResult.AddMessage(text["content_contentIsNull"], ResultMessageType.Error);
            return handlerResult;
        }

        var draftMode = parameters.SaveUnpublishedOnly;
        var drafts = new Dictionary<Guid, Models.Content>();
        foreach (var block in parameters.Blocks)
        {
            if (block.Id == root.Id)
            {
                handlerResult.AddMessage(text["content_blockIsItsOwnContent"], ResultMessageType.Error);
                return handlerResult;
            }

            drafts[block.Id] = block;
        }

        // Each value under its property's alias now: a copy opened before the property was renamed sends the old one,
        // and would take its values back to it (RB.2, COMP-4); one opened before it was taken off sends its value
        // (RB.5, COMP-3)
        await MatchValuesToTypeAsync(dbContext, [root, .. drafts.Values], cancellationToken);
        // And each item under its type's alias now: one opened before the alias changed sends the old one (RB.8)
        await StampTypeAliasesAsync(dbContext, [root, .. drafts.Values], cancellationToken);

        var tree = new NestedContentTree(dbContext, extensionManager, logger);
        var storedRoot = (await tree.LoadAsync([root.Id], cancellationToken)).GetValueOrDefault(root.Id);
        if (draftMode && storedRoot == null)
        {
            handlerResult.AddMessage(text["content_saveBeforeDraft"], ResultMessageType.Error);
            return handlerResult;
        }

        if (storedRoot != null && !IsCurrentCopy(root, storedRoot, draftMode))
        {
            handlerResult.AddMessage(text["content_changedSinceOpened", storedRoot.Name ?? string.Empty],
                ResultMessageType.Error);
            return handlerResult;
        }

        if (storedRoot != null)
        {
            // Which draft a save replaces is what is stored, not what the caller's copy says
            root.UnpublishedContentId = storedRoot.UnpublishedContentId;
        }

        // What the stored item reaches now: through its live values, and through drafts (its own, and those its
        // blocks still have, even when the item's own draft is gone)
        var liveBefore = storedRoot == null
            ? new NestedContentTree.Walk()
            : await tree.WalkAsync(storedRoot, null, useStoredDrafts: false, cancellationToken);
        var draftBefore = storedRoot == null
            ? liveBefore
            : await tree.WalkAsync(NestedContentTree.WithStoredDraft(storedRoot), null, useStoredDrafts: true,
                cancellationToken);
        var before = new HashSet<Guid>(liveBefore.Ids);
        before.UnionWith(draftBefore.Ids);

        // What the new values reach. Blocks the caller sent that are not reached are ignored.
        var newTree = await tree.WalkAsync(root, drafts, useStoredDrafts: true, cancellationToken);
        if (newTree.Truncated)
        {
            // Each limit says its own (R4.13): the depth as the Block List editor says it where it adds no more
            handlerResult.AddMessage(newTree.TooDeep
                    ? text["content_blocksTooDeep", BlockLimits.MaxDepth]
                    : text.Plural("content_tooManyBlocks", BlockLimits.MaxBlocks),
                ResultMessageType.Error);
            return handlerResult;
        }

        foreach (var node in newTree.Nodes.Where(n => n.Stored != null))
        {
            if (!node.Stored!.IsNestedContent)
            {
                handlerResult.AddMessage(text["content_notABlock", node.Stored.Name ?? string.Empty],
                    ResultMessageType.Error);
                return handlerResult;
            }

            if (!before.Contains(node.Id))
            {
                // A block is owned by one item; pointing a second one at it would let either delete it
                handlerResult.AddMessage(text["content_blockOwnedByOtherContent", node.Stored.Name ?? string.Empty],
                    ResultMessageType.Error);
                return handlerResult;
            }
        }

        // A draft leaves the live tree as it is, so the blocks it reaches stay too
        var after = new HashSet<Guid>(newTree.Ids);
        if (draftMode)
        {
            after.UnionWith(liveBefore.Ids);
        }

        await WarnAboutDisallowedBlockTypesAsync(tree, root, newTree, handlerResult, cancellationToken);

        // The item itself
        Models.Content rootEntity;
        var isUpdate = storedRoot != null;
        var hookEntities = new List<Models.Content>();
        if (draftMode)
        {
            await StageDraftAsync(dbContext, root, storedRoot!.UnpublishedContentId, cancellationToken);
            rootEntity = root;
        }
        else
        {
            var staged = await StageContentAsync(dbContext, user, new SaveContentParameters
            {
                Content = root, Roles = parameters.Roles, UpdateContentRoles = parameters.UpdateContentRoles
            }, handlerResult, validateBlockTypes: false, cancellationToken);
            if (staged == null)
            {
                return handlerResult;
            }

            rootEntity = staged.Content;
            isUpdate = staged.IsUpdate;
            hookEntities.Add(rootEntity);
        }

        // Its blocks, parents first
        foreach (var node in newTree.Nodes)
        {
            if (node.FromCaller)
            {
                var block = PrepareBlock(node);
                if (draftMode && node.Stored != null)
                {
                    await StageDraftAsync(dbContext, block, node.Stored.UnpublishedContentId, cancellationToken);
                    continue;
                }

                // A new block is stored as it is even in a draft: only the draft reaches it, so the live site does not
                var staged = await StageContentAsync(dbContext, user, new SaveContentParameters { Content = block },
                    handlerResult, validateBlockTypes: false, cancellationToken);
                if (staged == null)
                {
                    return handlerResult;
                }

                hookEntities.Add(staged.Content);
            }
            else if (!draftMode && node.Stored?.UnpublishedContent != null)
            {
                // A draft from an earlier "Save only" that this edit did not open: it is published with the item
                hookEntities.Add(await StagePublishBlockDraftAsync(dbContext, node.Stored, user?.Id, cancellationToken));
            }
        }

        // A publish writes the tag links from the values it publishes; a draft leaves them as the live site has
        // them, like Umbraco (ZA-099)
        if (!draftMode)
        {
            // Every block the published page reaches, the untouched ones as stored: a block added in a "Save only"
            // got no links then, and is published now without being sent again
            var changedIds = hookEntities.Select(x => x.Id).ToHashSet();
            await ContentTagLinks.StageAsync(dbContext, extensionManager,
            [
                .. hookEntities,
                .. newTree.Nodes.Where(n => n.Stored != null && !changedIds.Contains(n.Id)).Select(n => n.Stored!)
            ], cancellationToken);
        }

        // Blocks reached before and not any more, with everything below them (and their tag links)
        var removed = await tree.StageDeleteAsync(before.Where(id => !after.Contains(id)).ToList(), cancellationToken);
        if (removed.Count > 0)
        {
            logger.LogInformation("Saving content {ContentId} deleted {Count} block(s) it no longer uses",
                root.Id, removed.Count);
        }

        // Services trust their caller (Roadmap D27): a save with nobody signed in (a job, an import) records no user
        if (!draftMode && user != null)
        {
            dbContext.Audits.Add(new Audit.Models.Audit
            {
                Description = $"{user.Name} {(isUpdate ? "Updated" : "Created")} {rootEntity.Name ?? nameof(Models.Content)}"
            });
        }
        else if (draftMode && parameters.DraftAuditDescription != null)
        {
            // A draft that records itself (a version restore of a published page, R3.10), in the draft's own save
            dbContext.Audits.Add(new Audit.Models.Audit { Description = parameters.DraftAuditDescription });
        }

        HandlerResult<Models.Content> saveResult;
        await using (var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken))
        {
            try
            {
                saveResult = await dbContext.SaveChangesAndLog([.. hookEntities, .. removed], rootEntity,
                    handlerResult, cacheService, extensionManager, cancellationToken);
                if (saveResult.Success)
                {
                    await transaction.CommitAsync(cancellationToken);
                    // Again after the commit: SaveChangesAndLog cleared before it, and a read in between cached the old rows
                    cacheService.ClearCachedItemsWithPrefix(nameof(Models.Content));
                }
                else
                {
                    await transaction.RollbackAsync(cancellationToken);
                }
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }

        if (saveResult.Success)
        {
            // After the blocks are written, so the version holds the item and its blocks as saved (ZA-008)
            var published = !draftMode && rootEntity.Published;
            await CreateVersionAfterSaveAsync(scope, rootEntity,
                published ? ContentVersionStatus.Published : ContentVersionStatus.Draft,
                parameters.VersionComment ?? (draftMode
                    ? "Draft saved - unpublished changes"
                    : published
                        ? (isUpdate ? "Content updated and published" : "Content created and published")
                        : (isUpdate ? "Content updated" : "Content created")),
                user?.Id, rootEntity.Id, cancellationToken);
        }

        return saveResult;
    }

    /// <summary>
    /// Whether the caller edited the item as it is stored. A draft does not change the item's <c>DateUpdated</c>, so
    /// the stored draft is compared too: a draft saved by someone else after the caller opened the item (or one they
    /// cleared or published) would otherwise be overwritten, and the blocks only it had deleted. A "Save only" also
    /// checks <c>DateUpdated</c> itself, which the publish path checks when it saves.
    /// </summary>
    private static bool IsCurrentCopy(Models.Content root, Models.Content stored, bool draftMode)
    {
        if (root.UnpublishedContentId != stored.UnpublishedContentId) return false;
        if (stored.UnpublishedContent != null && root.UnpublishedContent != null &&
            root.UnpublishedContent.DateUpdated != stored.UnpublishedContent.DateUpdated)
        {
            return false;
        }

        return !draftMode || root.DateUpdated == default || root.DateUpdated == stored.DateUpdated;
    }

    /// <summary>
    /// Gives each value of <paramref name="items"/> the alias its property has now (by property id), and leaves out a
    /// value of a property the type no longer has (RB.5): a copy opened before the property, or its composition, was
    /// taken off would store it again, and the site would serve it (COMP-3). A value with no property id (set by code
    /// by its alias only) gets the id of the property with that alias, so a rename or a removal of the property reaches
    /// it later (ZA-676); one whose alias the type does not have is kept as it is.
    /// </summary>
    private static async Task MatchValuesToTypeAsync(IZauberDbContext dbContext, IEnumerable<Models.Content> items,
        CancellationToken cancellationToken)
    {
        var aliasesByType = new Dictionary<Guid, Dictionary<Guid, string?>>();
        var idsByType = new Dictionary<Guid, Dictionary<string, Guid>>();
        foreach (var item in items)
        {
            if (!aliasesByType.TryGetValue(item.ContentTypeId, out var aliases))
            {
                var properties = await ContentTypeCompositions.LoadPropertiesAsync(dbContext, item.ContentTypeId,
                    cancellationToken);
                aliases = properties.ToDictionary(p => p.Id, p => p.Alias);
                aliasesByType[item.ContentTypeId] = aliases;
                idsByType[item.ContentTypeId] = properties.Where(p => !string.IsNullOrWhiteSpace(p.Alias))
                    .GroupBy(p => p.Alias!, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => g.First().Id, StringComparer.OrdinalIgnoreCase);
            }

            var changed = false;
            foreach (var value in item.PropertyData.Where(v => v.ContentTypePropertyId == Guid.Empty))
            {
                if (value.Alias.Length > 0 && idsByType[item.ContentTypeId].TryGetValue(value.Alias, out var id))
                {
                    value.ContentTypePropertyId = id;
                    changed = true;
                }
            }

            changed |= aliases.Count > 0 && item.PropertyData.RemoveAll(value =>
                value.ContentTypePropertyId != Guid.Empty && !aliases.ContainsKey(value.ContentTypePropertyId)) > 0;
            foreach (var value in item.PropertyData)
            {
                if (aliases.GetValueOrDefault(value.ContentTypePropertyId) is { Length: > 0 } alias &&
                    !string.Equals(value.Alias, alias, StringComparison.Ordinal))
                {
                    value.Alias = alias;
                    changed = true;
                }
            }

            if (changed)
            {
                item.InvalidateContentValuesCache();
            }
        }
    }

    /// <summary>A copy of the caller's block, made a block of the item it sits under.</summary>
    private static Models.Content PrepareBlock(NestedContentTree.Node node)
    {
        var block = node.Values.MapToNew();
        block.IsNestedContent = true;
        block.RelatedContentId = node.ParentId;
        // The stored link, not whatever the caller's copy holds, decides which draft a save replaces
        block.UnpublishedContentId = node.Stored?.UnpublishedContentId;
        if (node.Stored != null)
        {
            // Where a block sits is decided by the values that list it, not by the block
            block.ParentId = node.Stored.ParentId;
            block.Path = node.Stored.Path.ToList();
            block.DateCreated = node.Stored.DateCreated;
        }

        block.PropertyData = node.Values.PropertyData.Select(p => new ContentPropertyValue
        {
            Id = p.Id,
            ContentId = block.Id,
            Alias = p.Alias,
            ContentTypePropertyId = p.ContentTypePropertyId,
            Value = p.Value,
            DateCreated = p.DateCreated,
            DateUpdated = p.DateUpdated
        }).ToList();
        return block;
    }

    /// <summary>Stages the publish of a block's stored draft onto its row and removes the draft.</summary>
    private static async Task<Models.Content> StagePublishBlockDraftAsync(IZauberDbContext dbContext,
        Models.Content stored, Guid? userId, CancellationToken cancellationToken)
    {
        var draft = stored.UnpublishedContent!.JsonContent;
        var row = await dbContext.Contents.AsTracking().Include(x => x.PropertyData)
            .FirstAsync(x => x.Id == stored.Id, cancellationToken);
        draft.MapDraftTo(row);
        row.Published = draft.Published;
        UpdateContentPropertyValues(dbContext, row, draft.PropertyData.Select(p => new ContentPropertyValue
        {
            Id = p.Id,
            ContentId = row.Id,
            Alias = p.Alias,
            ContentTypePropertyId = p.ContentTypePropertyId,
            Value = p.Value,
            DateCreated = p.DateCreated,
            DateUpdated = p.DateUpdated
        }).ToList());

        var storedDraft = await dbContext.UnpublishedContent.AsTracking()
            .FirstOrDefaultAsync(x => x.Id == stored.UnpublishedContentId, cancellationToken);
        if (storedDraft != null)
        {
            dbContext.UnpublishedContent.Remove(storedDraft);
        }

        row.UnpublishedContentId = null;
        row.DateUpdated = DateTime.UtcNow;
        row.LastUpdatedById = userId;
        return row;
    }

    /// <summary>
    /// Warns (does not refuse) when a block list holds a block of a type its settings do not allow. The editor only
    /// offers allowed types; this catches old data and crafted saves.
    /// </summary>
    private async Task WarnAboutDisallowedBlockTypesAsync(NestedContentTree tree, Models.Content root,
        NestedContentTree.Walk walk, HandlerResult<Models.Content> handlerResult, CancellationToken cancellationToken)
    {
        var typeById = walk.Nodes.ToDictionary(n => n.Id, n => n.Values.ContentTypeId);
        foreach (var parent in walk.Nodes.Select(n => n.Values).Prepend(root))
        {
            foreach (var (_, property, ids) in await tree.GetReferencesAsync(parent, cancellationToken))
            {
                var allowed = ParseAllowedElementTypeIds(property.Property.Settings);
                if (allowed.Count == 0) continue;
                foreach (var id in ids)
                {
                    if (!typeById.TryGetValue(id, out var typeId) || allowed.Contains(typeId)) continue;
                    logger.LogWarning(
                        "Block list property '{PropertyAlias}' on content {ContentId} holds block {BlockId} of disallowed type {ContentTypeId}",
                        property.Property.Alias, parent.Id, id, typeId);
                    handlerResult.AddMessage(
                        text["content_disallowedBlockType", property.Property.Alias ?? string.Empty],
                        ResultMessageType.Warning);
                }
            }
        }
    }

    /// <summary>The Block List editor's <c>AllowedElementTypeIds</c> setting (empty when not set).</summary>
    private static HashSet<Guid> ParseAllowedElementTypeIds(string? settings)
    {
        var allowed = new HashSet<Guid>();
        if (string.IsNullOrWhiteSpace(settings)) return allowed;
        try
        {
            using var doc = JsonDocument.Parse(settings);
            if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                doc.RootElement.TryGetProperty("AllowedElementTypeIds", out var ids) &&
                ids.ValueKind == JsonValueKind.Array)
            {
                foreach (var element in ids.EnumerateArray())
                {
                    if (element.ValueKind == JsonValueKind.String && Guid.TryParse(element.GetString(), out var id))
                    {
                        allowed.Add(id);
                    }
                }
            }
        }
        catch (JsonException)
        {
            // Settings in another shape: nothing to check against
        }

        return allowed;
    }
}
