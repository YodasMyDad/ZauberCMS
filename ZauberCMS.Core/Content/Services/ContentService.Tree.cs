using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using ZauberCMS.Core.Content.Mapping;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Validation;
using ZauberCMS.Core.Shared.Validation.Interfaces;
using ZauberCMS.Core.Shared.Validation.Models;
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

        // The lists' own rules (R4.7, R4.10b). The stored values as the editor showed them (with their drafts) tell a
        // list the save changes from one it leaves as it was
        var storedValues = new Dictionary<Guid, Models.Content>();
        if (storedRoot != null)
        {
            storedValues[root.Id] = NestedContentTree.WithStoredDraft(storedRoot);
        }

        foreach (var node in draftBefore.Nodes.Concat(liveBefore.Nodes))
        {
            storedValues.TryAdd(node.Id, node.Values);
        }

        var listsKept = await CheckBlockListsAsync(dbContext, tree, root, newTree, storedValues,
            parameters.BlockListRulesWarnOnly, handlerResult, cancellationToken);

        // Every block the new values reach, opened in the editor or not, checked as its panel checks it (R4.18): with the
        // lists' refusals, so one answer says all of them
        var blocksValid = !parameters.ValidateBlocks ||
                          await ValidateBlocksAsync(dbContext, root, newTree, handlerResult, cancellationToken);
        if (!listsKept || !blocksValid)
        {
            return handlerResult;
        }

        if (parameters.CheckBlocksOnly)
        {
            // The blocks pass; nothing is stored (R4.18)
            handlerResult.Success = true;
            handlerResult.Entity = root;
            return handlerResult;
        }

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
    /// The Block List editor's rules, for every list the save reaches (UI redesign R4.7, R4.10b; Lee's B4): the
    /// minimum and maximum number of blocks, the block types the list allows, and each block's settings row of the
    /// settings element type the list gives its type (a settings row is never checked against the allowed types). A
    /// list the save changes (its blocks, their order or their settings rows differ from what is stored, a row changed
    /// type, or its item is new) is refused, each problem under the list: the page's own list keyed
    /// <see cref="ValidationFields.PropertyValue"/>, a list inside a block <see cref="ValidationFields.BlockPropertyValue"/>.
    /// A list the save leaves as it was (stored before its rules were set) only gives a warning, so the rest of the
    /// page can still be saved; so does every list with <paramref name="warnOnly"/> (a version restore). False when the
    /// save is refused.
    /// </summary>
    private async Task<bool> CheckBlockListsAsync(IZauberDbContext dbContext, NestedContentTree tree,
        Models.Content root, NestedContentTree.Walk walk, IReadOnlyDictionary<Guid, Models.Content> storedValues,
        bool warnOnly, HandlerResult<Models.Content> handlerResult, CancellationToken cancellationToken)
    {
        var nodes = walk.Nodes.ToDictionary(n => n.Id);
        Dictionary<Guid, string>? typeNames = null;
        var refused = false;
        foreach (var owner in walk.Nodes.Select(n => n.Values).Prepend(root))
        {
            foreach (var property in (await tree.GetNestedPropertiesAsync(owner.ContentTypeId, cancellationToken)).Values)
            {
                if (!IsBlockListEditor(property.Property))
                {
                    continue;
                }

                // An absent or unparseable value is a list with no blocks (ZA-1356, RV-290)
                var rawValue = owner.PropertyData
                    .FirstOrDefault(p => p.ContentTypePropertyId == property.Property.Id)?.Value;
                var list = BlockListValue.Parse(rawValue);

                var problems = FindBlockListProblems(BlockListConfiguration.Read(property.Property.Settings), list,
                    id => nodes.TryGetValue(id, out var node) ? node.Values.ContentTypeId : null);
                if (problems.Count == 0) continue;

                typeNames ??= await LoadTypeNamesAsync(dbContext,
                    walk.Nodes.Select(n => n.Values.ContentTypeId).Distinct().ToList(), cancellationToken);
                var listName = property.Property.Name ?? property.Property.Alias ?? string.Empty;
                if (!warnOnly && IsListChanged(storedValues.GetValueOrDefault(owner.Id), property.Property.Id, list, nodes))
                {
                    var field = owner.Id == root.Id
                        ? ValidationFields.PropertyValue(property.Property.Id)
                        : ValidationFields.BlockPropertyValue(owner.Id, property.Property.Id);
                    foreach (var problem in problems)
                    {
                        handlerResult.AddMessage(BlockListProblemText(text, problem, listName, typeNames, warning: false),
                            ResultMessageType.Error, field);
                    }

                    refused = true;
                    continue;
                }

                foreach (var problem in problems)
                {
                    logger.LogWarning(
                        "Block list property '{PropertyAlias}' on content {ContentId} breaks its rules ({Problem}); it is saved as it was",
                        property.Property.Alias, owner.Id, problem.Kind);
                    handlerResult.AddMessage(BlockListProblemText(text, problem, listName, typeNames, warning: true),
                        ResultMessageType.Warning);
                }
            }
        }

        return !refused;
    }

    /// <summary>
    /// Checks each block and settings row of <paramref name="walk"/> (what the new values reach, never a removed block)
    /// with the discovered <see cref="IValidate{T}"/> of <see cref="Models.Content"/>, as the admin checks a block in its
    /// panel (UI redesign R4.18, Lee's B5): each problem an error keyed
    /// <see cref="ValidationFields.BlockPropertyValue"/>(the block, its property), <see cref="Guid.Empty"/> for one about
    /// the block as a whole; a settings row's under its block, with the settings field's property (R4.10d). A block has no name to give in the editor (R4.4), so a message about its name is not one;
    /// it is left out. Nothing more is read per block: the walk has every row's values (the caller's drafts, else the
    /// stored drafts), and each type's properties are read once for the run. False when one has a problem.
    /// </summary>
    private async Task<bool> ValidateBlocksAsync(IZauberDbContext dbContext, Models.Content root,
        NestedContentTree.Walk walk, HandlerResult<Models.Content> handlerResult, CancellationToken cancellationToken)
    {
        if (walk.Nodes.Count == 0)
        {
            return true;
        }

        // The type's properties with its compositions', once per type (null: the type is gone)
        var types = new Dictionary<Guid, IReadOnlyList<PropertyType>?>();
        async Task<IReadOnlyList<PropertyType>?> PropertiesOfType(Guid typeId)
        {
            if (types.TryGetValue(typeId, out var known))
            {
                return known;
            }

            var type = await dbContext.ContentTypes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == typeId,
                cancellationToken);
            IReadOnlyList<PropertyType>? properties = type == null
                ? null
                : ContentTypeCompositions.PropertiesOf(type,
                    await ContentTypeCompositions.LoadCompositionsAsync(dbContext, type, cancellationToken));
            types[typeId] = properties;
            return properties;
        }

        // Made for this run, as the admin's ValidateService makes them; ZauberCMS's own reads the types above
        var validators = extensionManager.GetInstances<IValidate<Models.Content>>(true).Values.ToList();
        foreach (var validateContent in validators.OfType<Validation.ValidateContent>())
        {
            validateContent.PropertiesOfType = PropertiesOfType;
        }

        // A settings row's problems are its block's, with the settings field's property, as the block's panel keeps them
        // (R4.10d): the block a settings row belongs to, from the Block List values the walk read
        var blockOfSettings = new Dictionary<Guid, Guid>();
        foreach (var item in walk.Nodes.Select(n => n.Values).Prepend(root))
        {
            foreach (var value in item.PropertyData)
            {
                if (value.Value?.TrimStart().StartsWith('[') != true ||
                    !BlockListValue.TryParse(value.Value, out var list) || list == null)
                {
                    continue;
                }

                foreach (var entry in list.Entries.Where(e => e.SettingsId != null))
                {
                    blockOfSettings.TryAdd(entry.SettingsId!.Value, entry.ContentId);
                }
            }
        }

        var valid = true;
        foreach (var node in walk.Nodes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var found = new ValidateResult();
            foreach (var validator in validators)
            {
                var result = await validator.Validate(node.Values);
                found.ErrorMessages.AddRange(result.ErrorMessages);
                found.FieldErrors.AddRange(result.FieldErrors);
            }

            var problems = found.FieldErrors.Where(e => e.Field != nameof(Models.Content.Name)).ToList();
            if (problems.Count == 0 && found.ErrorMessages.Count == 0)
            {
                continue;
            }

            valid = false;
            var inSettings = blockOfSettings.TryGetValue(node.Id, out var ownerBlockId);
            var rowId = inSettings ? ownerBlockId : node.Id;
            var properties = await PropertiesOfType(node.Values.ContentTypeId) ?? [];
            foreach (var problem in problems)
            {
                var propertyId = properties.FirstOrDefault(p => ValidationFields.PropertyValue(p.Id) == problem.Field)?.Id
                                 ?? Guid.Empty;
                handlerResult.AddMessage(problem.Message, ResultMessageType.Error,
                    inSettings
                        ? ValidationFields.BlockSettingsPropertyValue(rowId, propertyId)
                        : ValidationFields.BlockPropertyValue(rowId, propertyId));
            }

            foreach (var message in found.ErrorMessages.Distinct())
            {
                handlerResult.AddMessage(message, ResultMessageType.Error,
                    inSettings
                        ? ValidationFields.BlockSettingsPropertyValue(rowId, Guid.Empty)
                        : ValidationFields.BlockPropertyValue(rowId, Guid.Empty));
            }
        }

        return valid;
    }

    /// <summary>What breaks one of a list's rules (see <see cref="FindBlockListProblems"/>).</summary>
    internal enum BlockListProblemKind
    {
        UnderMin,
        OverMax,
        DisallowedType,
        WrongSettingsType
    }

    /// <summary>One broken rule of a list.</summary>
    /// <param name="Kind">Which rule.</param>
    /// <param name="Limit">The minimum or maximum.</param>
    /// <param name="By">How many blocks short of the minimum, or over the maximum.</param>
    /// <param name="TypeId">The block type a type problem is about.</param>
    internal sealed record BlockListProblem(BlockListProblemKind Kind, int Limit = 0, int By = 0, Guid TypeId = default);

    internal static bool IsBlockListEditor(PropertyType property) =>
        string.Equals(property.ComponentAlias, BlockListEditorComponentAlias, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// How <paramref name="list"/> breaks <paramref name="config"/>. <paramref name="typeOf"/> gives a row's element
    /// type, or null for an id that is not a block here (not stored, or not reached): such entries are not counted.
    /// </summary>
    internal static List<BlockListProblem> FindBlockListProblems(BlockListConfiguration config, BlockListValue list,
        Func<Guid, Guid?> typeOf)
    {
        var problems = new List<BlockListProblem>();
        var blocks = list.Entries.Where(e => typeOf(e.ContentId) != null).ToList();
        if (config.MinBlocks is { } min && blocks.Count < min)
        {
            problems.Add(new BlockListProblem(BlockListProblemKind.UnderMin, min, min - blocks.Count));
        }

        if (config.MaxBlocks is { } max && blocks.Count > max)
        {
            problems.Add(new BlockListProblem(BlockListProblemKind.OverMax, max, blocks.Count - max));
        }

        foreach (var typeId in blocks.Select(e => typeOf(e.ContentId)!.Value).Distinct())
        {
            if (!config.Allows(typeId))
            {
                problems.Add(new BlockListProblem(BlockListProblemKind.DisallowedType, TypeId: typeId));
            }
        }

        // Each settings row is of the settings type the list gives its block's type (none: no settings row)
        foreach (var entry in blocks)
        {
            if (entry.SettingsId is not { } settingsId || typeOf(settingsId) is not { } settingsType) continue;
            var blockType = typeOf(entry.ContentId)!.Value;
            if (config.Allows(blockType) && settingsType != config.SettingsTypeOf(blockType) &&
                !problems.Any(p => p.Kind == BlockListProblemKind.WrongSettingsType && p.TypeId == blockType))
            {
                problems.Add(new BlockListProblem(BlockListProblemKind.WrongSettingsType, TypeId: blockType));
            }
        }

        return problems;
    }

    /// <summary>
    /// What a problem says: under its list (a refusal), or in a warning, where a count problem names its list first.
    /// A paste of a copied block refuses with the same words (R4.9, <see cref="BlockClipboardService"/>).
    /// </summary>
    internal static string BlockListProblemText(IStringLocalizer<ZauberText> text, BlockListProblem problem,
        string listName, IReadOnlyDictionary<Guid, string> typeNames, bool warning)
    {
        var typeName = typeNames.GetValueOrDefault(problem.TypeId) ?? string.Empty;
        string message = problem.Kind switch
        {
            BlockListProblemKind.UnderMin => text.Plural("content_blockListUnderMin", problem.Limit, problem.By),
            BlockListProblemKind.OverMax => text.Plural("content_blockListOverMax", problem.Limit, problem.By),
            BlockListProblemKind.DisallowedType => text["content_disallowedBlockType", typeName, listName],
            _ => text["content_wrongBlockSettingsType", typeName, listName]
        };
        return warning && problem.Kind is BlockListProblemKind.UnderMin or BlockListProblemKind.OverMax
            ? text["content_blockListWarning", listName, message]
            : message;
    }

    /// <summary>
    /// Whether the save changes the list: its item is new, its blocks, their order or their settings rows differ from
    /// the stored value the editor showed, or the caller changed the type of one of its rows.
    /// </summary>
    private static bool IsListChanged(Models.Content? stored, Guid propertyId, BlockListValue list,
        Dictionary<Guid, NestedContentTree.Node> nodes)
    {
        if (stored == null) return true;
        var before = BlockListValue.Parse(stored.PropertyData
            .FirstOrDefault(p => p.ContentTypePropertyId == propertyId)?.Value);
        if (!before.Entries.SequenceEqual(list.Entries)) return true;
        return list.ReferencedIds.Any(id => nodes.TryGetValue(id, out var node) &&
                                            node is { FromCaller: true, Stored: { } row } &&
                                            row.ContentTypeId != node.Values.ContentTypeId);
    }

    /// <summary>The names of the given content types, for a message.</summary>
    private static Task<Dictionary<Guid, string>> LoadTypeNamesAsync(IZauberDbContext dbContext, List<Guid> ids,
        CancellationToken cancellationToken) =>
        dbContext.ContentTypes.AsNoTracking().Where(x => ids.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.Name ?? x.Alias ?? string.Empty, cancellationToken);
}
