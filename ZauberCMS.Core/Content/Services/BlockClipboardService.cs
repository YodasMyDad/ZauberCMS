using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Core.Content.Services;

/// <summary>
/// The default <see cref="IBlockClipboardService"/> (UI redesign R4.9; RV-465, RV-468; Docs/BlockListEditor.md "Copy
/// and paste"). A copy walks the block's tree through the properties' <see cref="INestedContentReferenceProvider"/>s
/// (<see cref="NestedContentTree"/>), the editor's unsaved blocks first; a paste walks the copy the same way with the
/// types as they are now, checks it whole against the Block List editor's rules and the limits, and gives every row a
/// new id, each value rewritten by its provider (<see cref="INestedContentReferenceProvider.RemapIds"/>).
/// </summary>
public class BlockClipboardService(
    IServiceScopeFactory serviceScopeFactory,
    ExtensionManager extensionManager,
    IStringLocalizer<ZauberText> text,
    ILogger<BlockClipboardService> logger) : IBlockClipboardService
{
    /// <inheritdoc />
    public virtual async Task<HandlerResult<BlockClipboardEntry>> CopyBlockAsync(CopyBlockParameters parameters,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var result = new HandlerResult<BlockClipboardEntry>();
        var block = parameters.Block;
        using var scope = serviceScopeFactory.CreateScope();
        var tree = new NestedContentTree(scope.ServiceProvider.GetRequiredService<IZauberDbContext>(), extensionManager, logger);
        var drafts = DraftsById(parameters.Drafts);

        // The block, then its settings row (its list's pair names it), as the editor shows them
        var rows = new List<Models.Content> { block };
        if (parameters.SettingsId is { } settingsId && settingsId != block.Id &&
            await ReadBlockAsync(tree, drafts, settingsId, cancellationToken) is { } settings)
        {
            rows.Add(settings);
        }

        // Then every block inside either of them, at any depth, through the providers (their settings rows too)
        var seen = rows.Select(r => r.Id).ToHashSet();
        foreach (var owner in rows.ToList())
        {
            var walk = await tree.WalkAsync(owner, drafts, useStoredDrafts: true, cancellationToken);
            if (walk.Truncated)
            {
                return Refused(result, walk.TooDeep
                    ? text["content_blocksTooDeep", BlockLimits.MaxDepth]
                    : text.Plural("content_tooManyBlocks", BlockLimits.MaxBlocks));
            }

            rows.AddRange(walk.Nodes.Where(n => seen.Add(n.Id)).Select(n => n.Values));
        }

        if (rows.Count > BlockLimits.MaxBlocks)
        {
            return Refused(result, text.Plural("content_tooManyBlocks", BlockLimits.MaxBlocks));
        }

        result.Entity = new BlockClipboardEntry
        {
            BlockId = block.Id,
            SettingsId = rows.Count > 1 && rows[1].Id == parameters.SettingsId ? parameters.SettingsId : null,
            ContentTypeId = block.ContentTypeId,
            Label = !string.IsNullOrWhiteSpace(parameters.Label) ? parameters.Label! : block.Name ?? string.Empty,
            SourceName = parameters.SourceName,
            DateCopied = DateTime.UtcNow,
            Blocks = rows.Select(ToRow).ToList()
        };
        result.Success = true;
        return result;
    }

    /// <inheritdoc />
    public virtual async Task<HandlerResult<PastedBlock>> PasteBlockAsync(PasteBlockParameters parameters,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var result = new HandlerResult<PastedBlock>();
        var entry = parameters.Entry;
        if (entry == null)
        {
            return Refused(result, text["content_pasteUnreadable", string.Empty]);
        }

        var label = entry.Label ?? string.Empty;
        if (entry.BlockId == Guid.Empty || entry.Blocks is not { Count: > 0 })
        {
            return Refused(result, text["content_pasteUnreadable", label]);
        }

        if (parameters.Level > BlockLimits.MaxDepth)
        {
            return Refused(result, text["content_blocksTooDeep", BlockLimits.MaxDepth]);
        }

        if (entry.Blocks.Count > BlockLimits.MaxBlocks)
        {
            return Refused(result, text.Plural("content_tooManyBlocks", BlockLimits.MaxBlocks));
        }

        var rowsById = new Dictionary<Guid, BlockClipboardBlock>(entry.Blocks.Count);
        foreach (var row in entry.Blocks)
        {
            if (row == null || row.Id == Guid.Empty)
            {
                return Refused(result, text["content_pasteUnreadable", label]);
            }

            rowsById.TryAdd(row.Id, row);
        }

        if (!rowsById.TryGetValue(entry.BlockId, out var rootRow))
        {
            return Refused(result, text["content_pasteUnreadable", label]);
        }

        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
        var tree = new NestedContentTree(dbContext, extensionManager, logger);

        BlockClipboardBlock? settingsRow = null;
        if (entry.SettingsId is { } settingsId && settingsId != Guid.Empty && settingsId != entry.BlockId)
        {
            rowsById.TryGetValue(settingsId, out settingsRow);
        }

        // Element types loaded lazily per BFS level, excluding pages, compositions and folders (ZA-1353, ZA-1355)
        var types = new Dictionary<Guid, ContentType?>();
        var initialTypeIds = settingsRow != null && settingsRow.ContentTypeId != rootRow.ContentTypeId
            ? new[] { rootRow.ContentTypeId, settingsRow.ContentTypeId }
            : [rootRow.ContentTypeId];
        await LoadElementTypesAsync(dbContext, types, initialTypeIds, cancellationToken);
        if (!types.TryGetValue(rootRow.ContentTypeId, out var rootType) || rootType == null)
        {
            return Refused(result, text["content_pasteTypeDeleted", label]);
        }

        // The list's own rules for the block itself (R4.7, R4.10b)
        var config = BlockListConfiguration.Read(parameters.ListSettings);
        var listName = parameters.ListName ?? string.Empty;
        var typeName = rootType.Name ?? rootType.Alias ?? string.Empty;
        if (!config.Allows(rootType.Id))
        {
            return Refused(result, text["content_pasteNotAllowed", typeName, listName]);
        }

        // A settings row of another type than the list gives the block's type (or none, or deleted/non-element) is left
        // out, as the block's panel leaves out a stale one (RV-420): the block's panel makes one when it is opened
        ContentType? settingsType = null;
        if (settingsRow != null && (settingsRow.ContentTypeId != config.SettingsTypeOf(rootType.Id) ||
                                    !types.TryGetValue(settingsRow.ContentTypeId, out settingsType) ||
                                    settingsType == null))
        {
            settingsRow = null;
            settingsType = null;
        }

        if (config.MaxBlocks is { } max && parameters.ListCount + 1 > max)
        {
            return Refused(result, text.Plural("content_pasteListFull", max, listName));
        }

        // Rows are converted lazily as reached: a value of a property the type no longer has is left out
        var contents = new Dictionary<Guid, Models.Content>();
        var propertiesByType = new Dictionary<Guid, Dictionary<Guid, PropertyType>>();
        var rootContent = await ToContentAsync(dbContext, rootRow, rootType, propertiesByType, cancellationToken);
        contents[rootRow.Id] = rootContent;

        // The copy's tree, as its values reach it now: the block and its settings row, then level by level
        var reached = new List<(Models.Content Content, Guid? ParentId, int Depth)> { (rootContent, null, 0) };
        var currentLevel = new List<Models.Content> { rootContent };
        Models.Content? settingsContent = null;
        if (settingsRow != null && settingsType != null)
        {
            settingsContent = await ToContentAsync(dbContext, settingsRow, settingsType, propertiesByType, cancellationToken);
            contents[settingsRow.Id] = settingsContent;
            reached.Add((settingsContent, null, 0));
            currentLevel.Add(settingsContent);
        }

        var reachedIds = reached.Select(r => r.Content.Id).ToHashSet();
        var currentDepth = 0;
        while (currentLevel.Count > 0)
        {
            if (parameters.Level + currentDepth + 1 > BlockLimits.MaxDepth)
            {
                var hasAnyRef = false;
                foreach (var owner in currentLevel)
                {
                    foreach (var (_, _, ids) in await tree.GetReferencesAsync(owner, cancellationToken))
                    {
                        foreach (var id in ids)
                        {
                            hasAnyRef = true;
                            if (rowsById.ContainsKey(id) && !reachedIds.Contains(id))
                            {
                                return Refused(result, text["content_blocksTooDeep", BlockLimits.MaxDepth]);
                            }
                        }
                    }
                }

                if (hasAnyRef)
                {
                    return Refused(result, text["content_pasteUnreadable", label]);
                }

                break;
            }

            // Batch-load element types for all rows referenced by this level in one query
            var levelTypeIds = new HashSet<Guid>();
            foreach (var owner in currentLevel)
            {
                foreach (var (_, _, ids) in await tree.GetReferencesAsync(owner, cancellationToken))
                {
                    foreach (var id in ids)
                    {
                        if (rowsById.TryGetValue(id, out var referenced) && !types.ContainsKey(referenced.ContentTypeId))
                        {
                            levelTypeIds.Add(referenced.ContentTypeId);
                        }
                    }
                }
            }

            if (levelTypeIds.Count > 0)
            {
                await LoadElementTypesAsync(dbContext, types, levelTypeIds, cancellationToken);
            }

            var nextLevel = new List<Models.Content>();
            foreach (var owner in currentLevel)
            {
                await LeaveOutStaleSettingsAsync(tree, owner, rowsById, types, cancellationToken);
                foreach (var (_, _, ids) in await tree.GetReferencesAsync(owner, cancellationToken))
                {
                    foreach (var id in ids)
                    {
                        // Refuse dangling/foreign IDs, cycles, and duplicate/shared references across lists/settings (ZA-1354)
                        if (!rowsById.TryGetValue(id, out var childRow) || !reachedIds.Add(id))
                        {
                            return Refused(result, text["content_pasteUnreadable", label]);
                        }

                        if (reached.Count >= BlockLimits.MaxBlocks)
                        {
                            return Refused(result, text.Plural("content_tooManyBlocks", BlockLimits.MaxBlocks));
                        }

                        if (!types.TryGetValue(childRow.ContentTypeId, out var childType) || childType == null)
                        {
                            return Refused(result, text["content_pasteNestedTypeDeleted", label]);
                        }

                        var child = await ToContentAsync(dbContext, childRow, childType, propertiesByType, cancellationToken);
                        contents[id] = child;
                        reached.Add((child, owner.Id, currentDepth + 1));
                        nextLevel.Add(child);
                    }
                }
            }

            currentLevel = nextLevel;
            currentDepth++;
        }

        // Every list inside the copy is new, so its rules hold now, as the page's save would hold them (RV-290)
        if (await NestedListProblemAsync(tree, reached.Select(r => r.Content), contents, reachedIds, types,
                cancellationToken) is { } problem)
        {
            return Refused(result, problem);
        }

        // The page stays within its blocks: as stored, with the edit's unsaved blocks, and the copy
        if (reached.Count > BlockLimits.MaxBlocks)
        {
            return Refused(result, text.Plural("content_tooManyBlocks", BlockLimits.MaxBlocks));
        }

        if ((parameters.RootContent != null || parameters.OwnerId != null) &&
            await CountPageBlocksAsync(tree, parameters.RootContent, parameters.OwnerId, DraftsById(parameters.Drafts),
                cancellationToken) is { } count &&
            count + reached.Count > BlockLimits.MaxBlocks)
        {
            return Refused(result, text.Plural("content_tooManyBlocks", BlockLimits.MaxBlocks));
        }

        // New ids, and every value that points at a block of the copy pointed at its new one (the rows were built for
        // this paste, so they are changed in place)
        var map = reached.ToDictionary(r => r.Content.Id, _ => Guid.NewGuid().NewSequentialGuid());
        var now = DateTime.UtcNow;
        var pasted = new List<Models.Content>();
        foreach (var (content, parentId, _) in reached)
        {
            var copy = content;
            copy.Id = map[content.Id];
            copy.RelatedContentId = parentId is { } parent ? map[parent] : parameters.OwnerId;
            copy.DateCreated = now;
            copy.DateUpdated = now;
            foreach (var value in copy.PropertyData)
            {
                value.ContentId = copy.Id;
            }

            foreach (var (value, property, _) in await tree.GetReferencesAsync(copy, cancellationToken))
            {
                value.Value = property.Provider.RemapIds(value.Value, map) ?? value.Value;
            }

            pasted.Add(copy);
        }

        result.Entity = new PastedBlock(rootContent, settingsContent, pasted);
        result.Success = true;
        return result;
    }

    /// <summary>
    /// The first problem of a Block List inside the copy (its minimum, maximum, block types or settings types as its
    /// property is set now), said as "{block} › {list}: {problem}"; null when there is none.
    /// </summary>
    private async Task<string?> NestedListProblemAsync(NestedContentTree tree, IEnumerable<Models.Content> owners,
        Dictionary<Guid, Models.Content> contents, HashSet<Guid> reachedIds,
        IReadOnlyDictionary<Guid, ContentType?> types, CancellationToken cancellationToken)
    {
        foreach (var owner in owners)
        {
            foreach (var property in (await tree.GetNestedPropertiesAsync(owner.ContentTypeId, cancellationToken)).Values)
            {
                if (!ContentService.IsBlockListEditor(property.Property))
                {
                    continue;
                }

                var rawValue = owner.PropertyData
                    .FirstOrDefault(p => p.ContentTypePropertyId == property.Property.Id)?.Value;
                var list = BlockListValue.Parse(rawValue);

                var problems = ContentService.FindBlockListProblems(BlockListConfiguration.Read(property.Property.Settings),
                    list,
                    id => reachedIds.Contains(id) && contents.TryGetValue(id, out var block) ? block.ContentTypeId : null);
                if (problems.Count == 0) continue;

                var names = types.Where(t => t.Value != null)
                    .ToDictionary(t => t.Key, t => t.Value!.Name ?? t.Value.Alias ?? string.Empty);
                var listName = property.Property.Name ?? property.Property.Alias ?? string.Empty;
                var ownerName = !string.IsNullOrWhiteSpace(owner.Name) ? owner.Name!
                    : names.GetValueOrDefault(owner.ContentTypeId) ?? string.Empty;
                // A type the list does not allow, said without the save's "Delete this block…", which is about a page
                var first = problems[0];
                var said = first.Kind == ContentService.BlockListProblemKind.DisallowedType
                    ? text["content_pasteNotAllowed", names.GetValueOrDefault(first.TypeId) ?? string.Empty, listName].Value
                    : ContentService.BlockListProblemText(text, first, listName, names, warning: false);
                return text["content_pasteNestedList", ownerName, listName, said];
            }
        }

        return null;
    }

    /// <summary>
    /// Takes out of <paramref name="owner"/>'s Block Lists each settings row that is not of the settings type the list
    /// gives its block's type now (none included), as a block's panel leaves out a stale row (RV-420): the row is then
    /// not pasted, and the block's panel makes one of the list's type when it is opened.
    /// </summary>
    private static async Task LeaveOutStaleSettingsAsync(NestedContentTree tree, Models.Content owner,
        Dictionary<Guid, BlockClipboardBlock> rowsById, Dictionary<Guid, ContentType?> types,
        CancellationToken cancellationToken)
    {
        foreach (var (value, property, _) in await tree.GetReferencesAsync(owner, cancellationToken))
        {
            if (!ContentService.IsBlockListEditor(property.Property) || !BlockListValue.TryParse(value.Value, out var list) ||
                list == null)
            {
                continue;
            }

            var config = BlockListConfiguration.Read(property.Property.Settings);
            var stale = false;
            var entries = list.Entries.Select(entry =>
            {
                if (entry.SettingsId is not { } settingsId ||
                    !rowsById.TryGetValue(entry.ContentId, out var block) ||
                    !types.TryGetValue(block.ContentTypeId, out var blockType) || blockType == null ||
                    (rowsById.TryGetValue(settingsId, out var settings) &&
                     types.TryGetValue(settings.ContentTypeId, out var settingsType) && settingsType != null &&
                     settings.ContentTypeId == config.SettingsTypeOf(block.ContentTypeId)))
                {
                    return entry;
                }

                stale = true;
                return new BlockListEntry(entry.ContentId, null);
            }).ToList();
            if (stale)
            {
                value.Value = new BlockListValue(entries).ToJson();
            }
        }
    }

    private static async Task LoadElementTypesAsync(IZauberDbContext dbContext, Dictionary<Guid, ContentType?> types,
        IEnumerable<Guid> typeIds, CancellationToken cancellationToken)
    {
        var missing = typeIds.Where(id => !types.ContainsKey(id)).Distinct().ToList();
        if (missing.Count == 0) return;

        var found = await dbContext.ContentTypes.AsNoTracking()
            .Where(t => missing.Contains(t.Id) && t.IsElementType && !t.IsComposition && !t.IsFolder)
            .ToDictionaryAsync(t => t.Id, cancellationToken);
        foreach (var id in missing)
        {
            types[id] = found.GetValueOrDefault(id);
        }
    }

    private static async Task<Models.Content> ToContentAsync(IZauberDbContext dbContext, BlockClipboardBlock row,
        ContentType type, Dictionary<Guid, Dictionary<Guid, PropertyType>> propertiesByType,
        CancellationToken cancellationToken)
    {
        if (!propertiesByType.TryGetValue(type.Id, out var properties))
        {
            properties = (await ContentTypeCompositions.LoadPropertiesAsync(dbContext, type.Id, cancellationToken))
                .GroupBy(p => p.Id).ToDictionary(g => g.Key, g => g.First());
            propertiesByType[type.Id] = properties;
        }

        return ToContent(row, type, properties);
    }

    /// <summary>
    /// How many blocks the page holds, as stored with its drafts and the edit's unsaved blocks (ZA-1357): walks
    /// <paramref name="rootContent"/> directly when supplied, else climbs from <paramref name="ownerId"/> and walks a
    /// page draft in <paramref name="drafts"/> (even for an unsaved new page) before falling back to the stored page.
    /// </summary>
    private static async Task<int?> CountPageBlocksAsync(NestedContentTree tree, Models.Content? rootContent,
        Guid? ownerId, Dictionary<Guid, Models.Content> drafts, CancellationToken cancellationToken)
    {
        if (rootContent != null)
        {
            var walk = await tree.WalkAsync(rootContent, drafts, useStoredDrafts: true, cancellationToken);
            return walk.Truncated ? BlockLimits.MaxBlocks : walk.Ids.Count;
        }

        if (ownerId is not { } id) return null;
        for (var hop = 0; hop <= BlockLimits.MaxDepth + 1; hop++)
        {
            var fromDrafts = drafts.TryGetValue(id, out var draft);
            var item = fromDrafts ? draft : (await tree.LoadAsync([id], cancellationToken)).GetValueOrDefault(id);
            if (item == null) return null;
            if (!item.IsNestedContent)
            {
                var page = fromDrafts ? item : NestedContentTree.WithStoredDraft(item);
                var walk = await tree.WalkAsync(page, drafts, useStoredDrafts: true, cancellationToken);
                return walk.Truncated ? BlockLimits.MaxBlocks : walk.Ids.Count;
            }

            if (item.RelatedContentId is not { } parent) return null;
            id = parent;
        }

        return null;
    }

    // A block as the editor shows it: its unsaved values, else as stored with its draft applied; null when it is no block
    private static async Task<Models.Content?> ReadBlockAsync(NestedContentTree tree,
        Dictionary<Guid, Models.Content> drafts, Guid id, CancellationToken cancellationToken)
    {
        if (drafts.TryGetValue(id, out var draft)) return draft;
        var stored = (await tree.LoadAsync([id], cancellationToken)).GetValueOrDefault(id);
        return stored is { IsNestedContent: true } ? NestedContentTree.WithStoredDraft(stored) : null;
    }

    // The nearest scope's draft of a block wins (the caller lists them nearest first)
    private static Dictionary<Guid, Models.Content> DraftsById(IEnumerable<Models.Content>? drafts)
    {
        var byId = new Dictionary<Guid, Models.Content>();
        if (drafts == null) return byId;
        foreach (var draft in drafts)
        {
            if (draft != null)
            {
                byId.TryAdd(draft.Id, draft);
            }
        }

        return byId;
    }

    private static BlockClipboardBlock ToRow(Models.Content content) => new()
    {
        Id = content.Id,
        ContentTypeId = content.ContentTypeId,
        Name = content.Name,
        Published = content.Published,
        // By property id; a value set by its alias only (no id) has no property to go back to
        Values = content.PropertyData.Where(p => p.ContentTypePropertyId != Guid.Empty)
            .GroupBy(p => p.ContentTypePropertyId)
            .ToDictionary(g => g.Key, g => g.Last().Value ?? string.Empty)
    };

    // A copied row as a new block of its type: only the values of properties the type (with its compositions) has now
    private static Models.Content ToContent(BlockClipboardBlock row, ContentType type,
        Dictionary<Guid, PropertyType> properties) =>
        new()
        {
            Id = row.Id,
            ContentTypeId = type.Id,
            ContentTypeAlias = type.Alias,
            Name = row.Name,
            Published = row.Published,
            IsNestedContent = true,
            PropertyData = (row.Values ?? []).Where(v => properties.ContainsKey(v.Key))
                .Select(v => new ContentPropertyValue
                {
                    Id = Guid.NewGuid().NewSequentialGuid(),
                    ContentId = row.Id,
                    ContentTypePropertyId = v.Key,
                    Alias = properties[v.Key].Alias ?? string.Empty,
                    Value = v.Value ?? string.Empty
                }).ToList()
        };

    private static HandlerResult<T> Refused<T>(HandlerResult<T> result, string message)
    {
        result.Success = false;
        result.AddMessage(message, ResultMessageType.Error);
        return result;
    }
}
