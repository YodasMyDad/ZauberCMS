using System.Linq.Dynamic.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Content.Mapping;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Settings;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Validation;
using ZauberCMS.Core.Tags.Services;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Shared;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ZauberCMS.Core.Content.Services;

// Content types: get, save, query and delete.
public partial class ContentService
{
    /// <summary>
    /// Retrieves a single content type by id.
    /// </summary>
    /// <param name="parameters">Parameters containing the content type id.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The content type or null.</returns>
    public async Task<ContentType?> GetContentTypeAsync(GetContentTypeParameters parameters,
        CancellationToken cancellationToken = default)
    {
        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
        return await dbContext.ContentTypes.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == parameters.Id, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Creates or updates a content type and logs audit entries. Ensures alias uniqueness.
    /// </summary>
    /// <param name="parameters">The content type to save.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Result including success state and messages.</returns>
    public async Task<HandlerResult<ContentType>> SaveContentTypeAsync(SaveContentTypeParameters parameters,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (!parameters.ImpactOnly || parameters.ContentType == null)
        {
            return await SaveContentTypeCoreAsync(parameters, cancellationToken);
        }

        // A dry run works on a copy: the caller's type stays as it was, though a save tidies what it is given (its
        // compositions, its properties' flags, its alias). The result's entity is the type as it would be saved
        var callerType = parameters.ContentType;
        parameters.ContentType = CopyForDryRun(callerType);
        try
        {
            var result = await SaveContentTypeCoreAsync(parameters, cancellationToken);
            if (parameters.RemovalImpact is { DeletesContent: true } impact)
            {
                logger.LogDebug("Dry run: saving content type {ContentTypeId} would delete {Values} value(s) and {Blocks} block(s)",
                    callerType.Id, impact.Values, impact.DeletedBlocks);
            }

            return result;
        }
        finally
        {
            parameters.ContentType = callerType;
        }
    }

    /// <summary>A copy of the type a dry run can change: its lists and properties are copies too.</summary>
    private static ContentType CopyForDryRun(ContentType contentType)
    {
        var copy = contentType.MapTo(new ContentType());
        copy.ContentProperties = JsonSerializer.Deserialize<List<PropertyType>>(
            JsonSerializer.Serialize(contentType.ContentProperties)) ?? [];
        copy.Tabs = JsonSerializer.Deserialize<List<Tab>>(JsonSerializer.Serialize(contentType.Tabs)) ?? [];
        copy.CompositionIds = [.. contentType.CompositionIds];
        copy.AllowedChildContentTypes = [.. contentType.AllowedChildContentTypes];
        copy.AvailableContentViews = [.. contentType.AvailableContentViews];
        return copy;
    }

    private async Task<HandlerResult<ContentType>> SaveContentTypeCoreAsync(SaveContentTypeParameters parameters,
        CancellationToken cancellationToken)
    {
        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
        var user = await currentUserAccessor.GetUserAsync(cancellationToken);
        var handlerResult = new HandlerResult<ContentType>();
        var isUpdate = false;

        if (parameters.ContentType == null)
        {
            handlerResult.AddMessage(text["content_contentTypeIsNull"], ResultMessageType.Error);
            return handlerResult;
        }

        if (parameters.ContentType.Alias.IsNullOrWhiteSpace())
        {
            parameters.ContentType.Alias = parameters.ContentType.Name.ToAlias();
        }

        // A folder can't be put in itself or in a folder below it: it and every type in it would leave the trees, which
        // start at the types with no parent (ZA-595), as a page can't be moved below itself
        if (parameters.ContentType.ParentId is { } parentId &&
            await IsBelowItselfAsync(dbContext, parameters.ContentType.Id, parentId, cancellationToken))
        {
            handlerResult.AddMessage(text["content_contentTypeCannotMoveBelowItself"], ResultMessageType.Error);
            return handlerResult;
        }

        // Content types are few and their properties are a JSON column: the checks below compare in memory
        var others = await dbContext.ContentTypes.AsNoTracking()
            .Where(x => x.Id != parameters.ContentType.Id)
            .ToDictionaryAsync(x => x.Id, cancellationToken);

        // Which compositions it may list, and which properties are its own (RB.3, COMP-8, COMP-10)
        var compositionError = await ApplyCompositionRulesAsync(dbContext, parameters.ContentType, others,
            cancellationToken);
        if (compositionError != null)
        {
            handlerResult.AddMessage(compositionError, ResultMessageType.Error, nameof(ContentType.CompositionIds));
            return handlerResult;
        }

        // Each page reads its values by alias: two properties with one alias (on the type, or through its
        // compositions) would make one value hide the other (ZA-028). Refused, as Umbraco does.
        var aliasClash = FindPropertyAliasClash(parameters.ContentType, others);
        if (aliasClash != null)
        {
            handlerResult.AddMessage(aliasClash.Value.Message, ResultMessageType.Error, aliasClash.Value.Field);
            return handlerResult;
        }

        // One transaction from the read of the stored type on: what the save stages (renamed and removed values, drafts,
        // blocks) is read in it, as close to the write as Read Committed allows (ZA-690). A refusal on the way disposes it
        // without a commit; the type and the values it changes commit together, with a second save an after-save hook
        // asks for
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var contentType = await dbContext.ContentTypes.FirstOrDefaultAsync(x => x.Id == parameters.ContentType.Id, cancellationToken);
        if (contentType == null)
        {
            var containsAlias = await dbContext.ContentTypes.AnyAsync(x => x.Alias == parameters.ContentType.Alias, cancellationToken);
            if (containsAlias)
            {
                handlerResult.AddMessage(text["content_contentTypeAliasExists", parameters.ContentType.Alias ?? string.Empty],
                    ResultMessageType.Error, nameof(ContentType.Alias));
                return handlerResult;
            }

            parameters.RemovalImpact = new ContentTypeRemovalImpact();
            if (parameters.ImpactOnly)
            {
                return ImpactOnlyResult(parameters, handlerResult);
            }

            contentType = parameters.ContentType;
            contentType.LastUpdatedById = user?.Id;
            dbContext.ContentTypes.Add(contentType);
        }
        else
        {
            isUpdate = true;
            // A changed alias another type has is refused, as a new type's is: two types with one alias would match
            // each other's pages and blocks to their views (ZA-790; Umbraco refuses it in
            // ContentTypeRepositoryBase.PersistUpdatedBaseContentType). An alias that stays is not checked again
            var aliasChanged = !string.Equals(contentType.Alias, parameters.ContentType.Alias, StringComparison.Ordinal);
            if (aliasChanged && await dbContext.ContentTypes.AnyAsync(
                    x => x.Id != contentType.Id && x.Alias == parameters.ContentType.Alias, cancellationToken))
            {
                handlerResult.AddMessage(text["content_contentTypeAliasExists", parameters.ContentType.Alias ?? string.Empty],
                    ResultMessageType.Error, nameof(ContentType.Alias));
                return handlerResult;
            }

            // Is element type can't change while the type has content (R5.17; Umbraco's ContentTypeEditingService): a page
            // type's pages would become blocks nothing holds, an element type's blocks pages outside the tree
            if (contentType.IsElementType != parameters.ContentType.IsElementType && !contentType.IsFolder &&
                await dbContext.Contents.AnyAsync(x => x.ContentTypeId == contentType.Id, cancellationToken))
            {
                handlerResult.AddMessage(text["content_elementTypeChangeInUse", contentType.Name ?? string.Empty],
                    ResultMessageType.Error, nameof(ContentType.IsElementType));
                return handlerResult;
            }

            // A type never becomes a folder, nor a folder a type, as Umbraco keeps them apart (an entity container is not a
            // content type): a type's pages would belong to a folder, a folder's types sit in a type (ZA-1287). Only an
            // import over an existing alias, or code, could ask for it
            if (contentType.IsFolder != parameters.ContentType.IsFolder)
            {
                handlerResult.AddMessage(text["content_folderKindCannotChange", contentType.Name ?? string.Empty],
                    ResultMessageType.Error);
                return handlerResult;
            }

            // What the change does to the values already stored is staged with it, from the type as stored: renamed
            // properties keep their values (RB.2); a property or composition taken off takes its values, the blocks
            // they held and their tag links with it (RB.5, COMP-3). A dry run stops here, nothing saved
            await StageAliasRenamesAsync(dbContext, contentType, parameters.ContentType, others, cancellationToken);
            parameters.RemovalImpact = await StageRemovalsAsync(dbContext, contentType, parameters.ContentType, others,
                cancellationToken);
            // A copy opened before someone else's save would take off what that save added (a property, its values
            // filled in since): it may not delete content (ZA-662). Types have no concurrency token; their stamp is
            // compared here, and a save gives the caller's copy the new one
            if (parameters.RemovalImpact.DeletesContent && parameters.ContentType.DateUpdated < contentType.DateUpdated)
            {
                handlerResult.AddMessage(text["content_contentTypeChangedSinceOpened", contentType.Name ?? string.Empty],
                    ResultMessageType.Error);
                return handlerResult;
            }

            // An import not allowed to delete content is refused here, from what this save staged (ZA-680)
            if (parameters.RefuseRemovals && parameters.RemovalImpact is { DeletesContent: true } refused)
            {
                handlerResult.AddMessage(text["content_importWouldDeleteContent", contentType.Name ?? string.Empty,
                    refused.Pages + refused.ChangedBlocks, refused.Values, refused.DeletedBlocks], ResultMessageType.Error);
                return handlerResult;
            }

            if (parameters.ImpactOnly)
            {
                return ImpactOnlyResult(parameters, handlerResult);
            }

            // A changed alias goes to the type's pages and blocks, their drafts and versions, in this save (RB.8)
            if (aliasChanged)
            {
                await StageTypeAliasChangeAsync(dbContext, contentType, parameters.ContentType.Alias!,
                    contentType.IsElementType || parameters.ContentType.IsElementType, cancellationToken);
            }

            var storedDateUpdated = contentType.DateUpdated;
            parameters.ContentType.MapTo(contentType);
            contentType.LastUpdatedById = user?.Id;
            // A move (only the parent changes, as the tree's Move saves it) keeps the stamp: it is no new definition,
            // and a type page open through it (which keeps the moved place, ZA-590) is not an outdated copy (ZA-678)
            contentType.DateUpdated = IsMoveOnly(dbContext, contentType) ? storedDateUpdated : DateTime.UtcNow;
        }

        var actionText = isUpdate ? "Updated" : "Created";
        AddAuditIfUser(dbContext, user, contentType.Name, actionText);

        try
        {
            var savedType = await dbContext.SaveChangesAndLog(contentType, handlerResult, cacheService,
                extensionManager, cancellationToken);
            if (savedType.Success)
            {
                await transaction.CommitAsync(cancellationToken);
                // Cached front-end pages hold their content type (IncludeChildren, the view) and their values; again
                // after the commit, as SaveChangesAndLog cleared before it
                cacheService.ClearCachedItemsWithPrefix(nameof(Models.Content));
                // The caller's copy is now the stored one: its next save is not taken for an outdated copy
                parameters.ContentType.DateUpdated = contentType.DateUpdated;
                if (parameters.RemovalImpact is { DeletesContent: true } impact)
                {
                    logger.LogInformation("Saving content type {ContentTypeId} deleted {Values} value(s) and {Blocks} block(s)",
                        contentType.Id, impact.Values, impact.DeletedBlocks);
                }
            }
            else
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            return savedType;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    /// <summary>
    /// Whether the tracked <paramref name="contentType"/>, with the caller's values mapped onto it, changes only its
    /// parent: the stamps and who saved it aside, nothing of its definition.
    /// </summary>
    private static bool IsMoveOnly(IZauberDbContext dbContext, ContentType contentType)
    {
        var entry = dbContext.Entry(contentType);
        string[] notDefinition =
        [
            nameof(ContentType.ParentId), nameof(ContentType.DateUpdated), nameof(ContentType.DateCreated),
            nameof(ContentType.LastUpdatedById)
        ];
        return entry.Property(nameof(ContentType.ParentId)).IsModified &&
               !entry.Properties.Any(p => p.IsModified && !notDefinition.Contains(p.Metadata.Name));
    }

    /// <summary>The result of a dry run (<see cref="SaveContentTypeParameters.ImpactOnly"/>): the type would be saved.</summary>
    private static HandlerResult<ContentType> ImpactOnlyResult(SaveContentTypeParameters parameters,
        HandlerResult<ContentType> handlerResult)
    {
        handlerResult.Success = true;
        handlerResult.Entity = parameters.ContentType;
        return handlerResult;
    }

    /// <summary>
    /// A renamed property keeps its values (RB.2, COMP-4; GitHub #50). Values point at their property by id and carry
    /// its alias, which pages read them by: every value of a property whose alias the save changes takes the new one,
    /// on every page and block (for a composition's property that is every type using it, in the recycle bin too),
    /// and so does every stored draft of those types. Staged on <paramref name="dbContext"/>, saved with the type.
    /// Umbraco keeps values by property id, so a rename there changes no value (<c>ContentTypeRepositoryBase</c>).
    /// </summary>
    private static async Task StageAliasRenamesAsync(IZauberDbContext dbContext, ContentType stored,
        ContentType incoming, Dictionary<Guid, ContentType> others, CancellationToken cancellationToken)
    {
        var storedAliases = stored.ContentProperties
            .GroupBy(p => p.Id)
            .ToDictionary(g => g.Key, g => g.First().Alias);
        var renamed = new Dictionary<Guid, string>();
        foreach (var property in incoming.ContentProperties)
        {
            if (!property.Alias.IsNullOrWhiteSpace() &&
                storedAliases.TryGetValue(property.Id, out var oldAlias) &&
                !string.Equals(oldAlias, property.Alias, StringComparison.Ordinal))
            {
                renamed[property.Id] = property.Alias!;
            }
        }

        if (renamed.Count == 0)
        {
            return;
        }

        // The pages and blocks of the type, or of every type using it: another type's stored copy of a property with
        // the same id (an older save's) keeps its own alias, and so do its values (ZA-663)
        var typeIds = new List<Guid> { stored.Id };
        if (stored.IsComposition || incoming.IsComposition)
        {
            typeIds.AddRange(others.Values
                .Where(t => ContentTypeCompositions.CompositionIdsOf(t).Contains(stored.Id))
                .Select(t => t.Id));
        }

        var propertyIds = renamed.Keys.ToList();
        foreach (var value in await dbContext.ContentPropertyValues.AsTracking()
                     .Where(v => propertyIds.Contains(v.ContentTypePropertyId) &&
                                 typeIds.Contains(v.Content!.ContentTypeId))
                     .ToListAsync(cancellationToken))
        {
            value.Alias = renamed[value.ContentTypePropertyId];
        }

        // Drafts hold their values as JSON
        var draftIds = await dbContext.Contents.AsNoTracking()
            .Where(c => typeIds.Contains(c.ContentTypeId) && c.UnpublishedContentId != null)
            .Select(c => c.UnpublishedContentId!.Value)
            .ToListAsync(cancellationToken);
        foreach (var chunk in draftIds.Chunk(500))
        {
            foreach (var draft in await dbContext.UnpublishedContent.AsTracking()
                         .Where(d => chunk.Contains(d.Id))
                         .ToListAsync(cancellationToken))
            {
                foreach (var value in draft.JsonContent.PropertyData)
                {
                    if (renamed.TryGetValue(value.ContentTypePropertyId, out var alias))
                    {
                        value.Alias = alias;
                    }
                }
            }
        }
    }

    /// <summary>
    /// True when <paramref name="parentId"/> is the type <paramref name="id"/> itself or a folder below it, read up the
    /// stored parents (content types are few). A loop already stored elsewhere ends the walk.
    /// </summary>
    private static async Task<bool> IsBelowItselfAsync(IZauberDbContext dbContext, Guid id, Guid parentId,
        CancellationToken cancellationToken)
    {
        var parents = await dbContext.ContentTypes.AsNoTracking()
            .Select(x => new { x.Id, x.ParentId })
            .ToDictionaryAsync(x => x.Id, x => x.ParentId, cancellationToken);
        var seen = new HashSet<Guid>();
        for (Guid? current = parentId; current is { } at && seen.Add(at); current = parents.GetValueOrDefault(at))
        {
            if (at == id)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The composition rules of a type save (RB.3, the way Umbraco's <c>ContentTypeEditingServiceBase</c> allows
    /// compositions): a composition id the save adds must be another type that is a composition, and a composition
    /// has none. Ids it already had that no longer are one (gone, or no longer a composition) gave it no properties
    /// and are dropped; repeats too. Then the properties: on a composition every one is the composition's
    /// (<see cref="PropertyType.IsFromComposition"/> set); on another type those of its compositions are theirs, so a
    /// copy of one in its own list (an older save's) is left out, and the rest are its own (COMP-10). Returns the
    /// error, or null.
    /// </summary>
    private async Task<string?> ApplyCompositionRulesAsync(IZauberDbContext dbContext, ContentType contentType,
        Dictionary<Guid, ContentType> others, CancellationToken cancellationToken)
    {
        var stored = await dbContext.ContentTypes.AsNoTracking()
            .Where(x => x.Id == contentType.Id)
            .Select(x => new { x.CompositionIds, x.IsComposition })
            .FirstOrDefaultAsync(cancellationToken);
        var storedIds = stored?.CompositionIds ?? [];

        // A composition a type uses stays one: no longer one, it would give those types nothing, and the save would
        // delete their values of its properties (RB.5)
        if (stored is { IsComposition: true } && !contentType.IsComposition &&
            others.Values.Any(t => ContentTypeCompositions.CompositionIdsOf(t).Contains(contentType.Id)))
        {
            return text["content_compositionInUseStaysOne"];
        }

        // A type becomes a composition only while nothing hangs on it: a composition takes no compositions and has no
        // pages, so the save would drop its compositions and delete their values on its pages (ZA-671)
        if (stored is { IsComposition: false } && contentType.IsComposition &&
            (storedIds.Any(id => others.GetValueOrDefault(id) is { IsComposition: true }) ||
             await dbContext.Contents.AsNoTracking().AnyAsync(c => c.ContentTypeId == contentType.Id,
                 cancellationToken)))
        {
            return text["content_typeInUseCannotBecomeComposition"];
        }

        var kept = new List<Guid>();
        foreach (var id in contentType.CompositionIds.Distinct())
        {
            var composition = others.GetValueOrDefault(id);
            if (!contentType.IsComposition && composition is { IsComposition: true })
            {
                kept.Add(id);
                continue;
            }

            if (storedIds.Contains(id))
            {
                continue;
            }

            if (contentType.IsComposition)
            {
                return text["content_compositionHasCompositions"];
            }

            return id == contentType.Id
                ? text["content_compositionOfItself"]
                : composition == null
                    ? text["content_compositionNotFound"]
                    : text["content_notAComposition", composition.Name ?? string.Empty];
        }

        contentType.CompositionIds = kept;

        if (contentType.IsComposition)
        {
            foreach (var property in contentType.ContentProperties)
            {
                property.IsFromComposition = true;
            }

            return null;
        }

        // The compositions it had or has, not only those it keeps: a page that unticked a composition stored before PB
        // without the flag sent its properties as the type's own, and they stayed as copies with their values. Not any
        // composition on the site: a type's own property sharing an id with one it never had (a copy made before
        // ZA-454) is its own, and taking it would delete its values (ZA-675)
        var hadOrHas = storedIds.Concat(contentType.CompositionIds).ToHashSet();
        var compositionPropertyIds = others.Values.Where(t => t.IsComposition && hadOrHas.Contains(t.Id))
            .SelectMany(c => c.ContentProperties).Select(p => p.Id).ToHashSet();
        contentType.ContentProperties.RemoveAll(p => compositionPropertyIds.Contains(p.Id));
        foreach (var property in contentType.ContentProperties)
        {
            property.IsFromComposition = false;
        }

        return null;
    }

    /// <summary>
    /// The error to show, and the field it is about, when <paramref name="contentType"/> as it is about to be saved
    /// would give a page two properties with one alias (ignoring case): on the type itself, between the type and its
    /// compositions, between two of its compositions (COMP-5), or, for a composition, on any type that uses it. Null
    /// when every alias is unique.
    /// </summary>
    private (string Message, string Field)? FindPropertyAliasClash(ContentType contentType,
        Dictionary<Guid, ContentType> others)
    {
        var all = others.Values.Where(x => x.Id != contentType.Id).Append(contentType).ToList();

        var typesToCheck = new List<ContentType> { contentType };
        if (contentType.IsComposition)
        {
            typesToCheck.AddRange(others.Values.Where(x =>
                ContentTypeCompositions.CompositionIdsOf(x).Contains(contentType.Id)));
        }

        foreach (var type in typesToCheck)
        {
            var sources = new List<ContentType> { type };
            sources.AddRange(ContentTypeCompositions.CompositionsOf(type, all));

            var seen = new Dictionary<string, (ContentType Source, Guid PropertyId)>(StringComparer.OrdinalIgnoreCase);
            foreach (var source in sources)
            {
                foreach (var property in source.ContentProperties.Where(p => !p.Alias.IsNullOrWhiteSpace()))
                {
                    var alias = property.Alias!;
                    if (seen.TryAdd(alias, (source, property.Id)))
                    {
                        continue;
                    }

                    var (first, firstPropertyId) = seen[alias];
                    if (firstPropertyId == property.Id)
                    {
                        // The same property reached twice (a copy of a composition's property): not a clash
                        continue;
                    }

                    if (!ReferenceEquals(type, contentType) && !ReferenceEquals(first, contentType) &&
                        !ReferenceEquals(source, contentType))
                    {
                        // On a type that uses the composition being saved, a clash between two others, already
                        // stored: not this save's to refuse, or the composition could never be saved again. On the
                        // type being saved every clash is its own, two of its compositions' included (COMP-5)
                        continue;
                    }

                    // Shown under the property of the type being saved (Roadmap D230); a clash between two of its
                    // compositions under its compositions
                    var field = ReferenceEquals(source, contentType)
                        ? ValidationFields.PropertyName(property.Id)
                        : ReferenceEquals(first, contentType)
                            ? ValidationFields.PropertyName(firstPropertyId)
                            : nameof(ContentType.CompositionIds);
                    if (ReferenceEquals(first, source))
                    {
                        return (text["content_propertyAliasUsedTwice", source.Name ?? string.Empty, alias], field);
                    }

                    // One side is the type being saved: the message names the other, the composition (or, saving a
                    // composition, the type that has the alias), under the saved type's property (R5.19, t35-b). Saving
                    // a composition whose alias another composition on a type has, the two and that type are named, as
                    // a clash between two compositions is (t35-c; ZA-1299)
                    if (ReferenceEquals(first, contentType) || ReferenceEquals(source, contentType))
                    {
                        var other = ReferenceEquals(first, contentType) ? source : first;
                        if (ReferenceEquals(type, contentType) || ReferenceEquals(other, type))
                        {
                            return (text["content_propertyAliasUsedByComposition", other.Name ?? string.Empty, alias], field);
                        }
                    }

                    return (text["content_propertyAliasUsedByTwoTypes", alias, first.Name ?? string.Empty,
                        source.Name ?? string.Empty, type.Name ?? string.Empty], field);
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Queries content types with filtering and paging.
    /// </summary>
    /// <param name="parameters">Query options including filters and paging.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Paged list of content types.</returns>
    public async Task<PaginatedList<ContentType>> QueryContentTypesAsync(QueryContentTypesParameters parameters,
        CancellationToken cancellationToken = default)
    {
        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();

        IQueryable<ContentType> query;

        // Start from external query if provided, otherwise from DbSet
        if (parameters.Query is not null)
        {
            query = parameters.Query.Invoke();
        }
        else
        {
            var usingComposition = parameters.UsingCompositionId;
            query = usingComposition is { } compositionId
                // A composition's "Used by" (RB.7): a composition takes none, so only another kind uses one
                ? dbContext.ContentTypes.WhereHasCompositionsUsing(compositionId)
                    .Where(x => !x.IsComposition && x.Id != compositionId)
                : dbContext.ContentTypes.AsQueryable();

            if (parameters.AsNoTracking)
            {
                query = query.AsNoTracking();
            }

            if (parameters.IncludeLastUpdatedBy)
            {
                query = query.Include(x => x.LastUpdatedBy);
            }

            if (parameters.Ids.Count != 0)
            {
                query = query.Where(x => parameters.Ids.Contains(x.Id));
            }

            if (!parameters.SearchTerm.IsNullOrWhiteSpace())
            {
                // LOWER() in SQL on the column, the term lowered here without the server's culture: a culture
                // such as Turkish lowers "I" to "ı" and the search then finds nothing (ZA-017)
                var searchTerm = parameters.SearchTerm.ToLowerInvariant();
#pragma warning disable CA1304, CA1311, CA1862 // EF translates ToLower() on the column to SQL LOWER(); the culture overloads are not translatable
                query = query.Where(x => x.Name != null && x.Name.ToLower().Contains(searchTerm));
#pragma warning restore CA1304, CA1311, CA1862
            }

            if (usingComposition == null)
            {
                if (parameters.OnlyElementTypes)
                {
                    query = query.Where(x => x.IsElementType == true);
                }
                else if (!parameters.IncludeElementTypes)
                {
                    query = query.Where(x => x.IsElementType == false);
                }

                if (parameters.OnlyCompositions)
                {
                    query = query.Where(x => x.IsComposition == true);
                }
                else if (!parameters.IncludeCompositions)
                {
                    query = query.Where(x => x.IsComposition == false);
                }

                if (parameters.OnlyFolders)
                {
                    query = query.Where(x => x.IsFolder == true);
                }
                else if (!parameters.IncludeFolders)
                {
                    query = query.Where(x => x.IsFolder == false);
                }
            }

            if (parameters.RootOnly)
            {
                query = query.Where(x => x.AllowAtRoot);
            }

            if (parameters.ParentId != null)
            {
                query = query.Where(x => x.ParentId == parameters.ParentId);
            }

            if (parameters.WhereClause != null)
            {
                query = query.Where(parameters.WhereClause);
            }

            query = usingComposition != null
                ? query.OrderBy(p => p.Name).ThenBy(p => p.Id)
                : parameters.OrderBy switch
                {
                    GetContentTypesOrderBy.DateUpdated => query.OrderBy(p => p.DateUpdated).ThenBy(p => p.Id),
                    GetContentTypesOrderBy.DateUpdatedDescending => query.OrderByDescending(p => p.DateUpdated).ThenBy(p => p.Id),
                    GetContentTypesOrderBy.DateCreated => query.OrderBy(p => p.DateCreated).ThenBy(p => p.Id),
                    GetContentTypesOrderBy.DateCreatedDescending => query.OrderByDescending(p => p.DateCreated).ThenBy(p => p.Id),
                    GetContentTypesOrderBy.Name => query.OrderBy(p => p.Name).ThenBy(p => p.Id),
                    GetContentTypesOrderBy.NameDescending => query.OrderByDescending(p => p.Name).ThenBy(p => p.Id),
                    _ => query.OrderByDescending(p => p.DateUpdated).ThenBy(p => p.Id)
                };
        }

        var types = await query.ToPaginatedListAsync(parameters.PageIndex, parameters.AmountPerPage,
            cancellationToken);
        if (parameters.IncludeUsage)
        {
            await FillUsageAsync(dbContext, types.Items.ToList(), cancellationToken);
        }

        return types;
    }

    /// <summary>
    /// Deletes a content type if it is unused and has no children. Logs audit entries.
    /// </summary>
    /// <param name="parameters">Parameters containing the content type id to delete.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Result including success state and messages.</returns>
    public async Task<HandlerResult<ContentType>> DeleteContentTypeAsync(DeleteContentTypeParameters parameters,
        CancellationToken cancellationToken = default)
    {
        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
        var user = await currentUserAccessor.GetUserAsync(cancellationToken);
        var handlerResult = new HandlerResult<ContentType>();

        // Check for regular content using this ContentType: drafts and recycled pages too, because deleting the
        // type cascades to every row that uses it (ZA-070)
        var contentUsingContentType = await dbContext.Contents.AsNoTracking()
            .AnyAsync(x => x.ContentTypeId == parameters.ContentTypeId && !x.IsNestedContent, cancellationToken);
        if (contentUsingContentType)
        {
            handlerResult.Success = false;
            handlerResult.AddMessage(text["content_contentTypeInUse"], ResultMessageType.Warning);
            return handlerResult;
        }

        // An element type's blocks (RB.1, COMP-1, COMP-2, COMP-11; GitHub #86), by reachability, as a permanent delete
        // decides them: a page that reaches one, live, through its draft or from the recycle bin, refuses the delete
        // and is named with its state. Blocks no page reaches are orphans (a value of a property or composition taken
        // off the page's type held them): they go with the type, with everything below them and their tag links. The
        // database cascade would take the rows without their values.
        var tree = new NestedContentTree(dbContext, extensionManager, logger);
        var (reachedBlocks, unreachedBlocks, _) =
            await FindBlockOwnersAsync(dbContext, tree, [parameters.ContentTypeId], cancellationToken);
        if (reachedBlocks.Count > 0)
        {
            var elementType = await dbContext.ContentTypes.AsNoTracking()
                .FirstAsync(x => x.Id == parameters.ContentTypeId, cancellationToken);
            handlerResult.Success = false;
            handlerResult.AddMessage(ElementTypeInUseMessage(elementType, reachedBlocks), ResultMessageType.Warning);
            return handlerResult;
        }

        var orphans = new HashSet<Guid>(unreachedBlocks);
        foreach (var block in (await tree.LoadAsync(unreachedBlocks, cancellationToken)).Values)
        {
            orphans.UnionWith((await tree.WalkAsync(block, null, useStoredDrafts: false, cancellationToken)).Ids);
            orphans.UnionWith((await tree.WalkAsync(NestedContentTree.WithStoredDraft(block), null,
                useStoredDrafts: true, cancellationToken)).Ids);
        }

        var purged = await tree.StageDeleteAsync(orphans, cancellationToken);
        if (purged.Count > 0)
        {
            logger.LogInformation("Deleting element type {ContentTypeId} deletes {Count} block(s) no page reaches",
                parameters.ContentTypeId, purged.Count);
        }

        // Any type in it: an element type, a composition or a folder too. The query's defaults left those out, so a
        // folder holding them was deleted and they went out of every Structure tree (ZA-622)
        if (await dbContext.ContentTypes.AsNoTracking()
                .AnyAsync(x => x.ParentId == parameters.ContentTypeId, cancellationToken))
        {
            handlerResult.Success = false;
            handlerResult.AddMessage(text["content_contentTypeHasChildren"], ResultMessageType.Warning);
            return handlerResult;
        }

        var contentType = await dbContext.ContentTypes.FirstOrDefaultAsync(x => x.Id == parameters.ContentTypeId, cancellationToken);
        if (contentType != null)
        {
            if (contentType.IsComposition)
            {
                // The types that use it, by name (the first five, then how many more), as the admin's refusal names
                // them before it asks (R5.13, mock-up types/t11-a): the safety net for a caller that did not look first
                // (RB.7, COMP-12). Names only, not the types
                var usedBy = await dbContext.ContentTypes.WhereHasCompositionsUsing(parameters.ContentTypeId)
                    .Where(x => !x.IsComposition && x.Id != parameters.ContentTypeId)
                    .OrderBy(x => x.Name).ThenBy(x => x.Id)
                    .Select(x => x.Name)
                    .ToListAsync(cancellationToken);
                if (usedBy.Count > 0)
                {
                    handlerResult.Success = false;
                    handlerResult.AddMessage(CompositionInUseMessage(contentType, usedBy), ResultMessageType.Warning);
                    return handlerResult;
                }
            }

            // Orphan clean-up, audit row and delete commit together: a failed delete leaves no audit row
            // claiming it happened (ZA-070)
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                AddAuditIfUser(dbContext, user, contentType.Name, "Deleted");

                // Other types stop pointing at it, in the same change (RB.6, COMP-9)
                await StageRemoveTypeReferencesAsync(dbContext, contentType.Id, cancellationToken);
                dbContext.ContentTypes.Remove(contentType);
                var deleteResult = await dbContext.SaveChangesAndLog(contentType, handlerResult, cacheService,
                    extensionManager, cancellationToken);
                if (deleteResult.Success)
                {
                    await transaction.CommitAsync(cancellationToken);
                    // Again after the commit: SaveChangesAndLog cleared before it, and a read in between cached the old rows
                    cacheService.ClearCachedItemsWithPrefix(nameof(Models.Content));
                }
                else
                {
                    await transaction.RollbackAsync(cancellationToken);
                }

                return deleteResult;
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }

        handlerResult.AddMessage(text["content_deleteContentTypeNotFound"], ResultMessageType.Warning);
        return handlerResult;
    }

    /// <summary>
    /// The refusal of a composition delete while types use it: the types by name (the first five, then how many more),
    /// as the element type's refusal names its pages (R5.13).
    /// </summary>
    private string CompositionInUseMessage(ContentType composition, List<string?> usedBy)
    {
        var named = usedBy.Take(5).Select(n => n.IsNullOrWhiteSpace() ? text["content_usageNoName"].Value : n!).ToList();
        var names = string.Join(", ", named);
        if (usedBy.Count > named.Count)
        {
            names = text.Plural("content_usageNamesAndMore", usedBy.Count - named.Count, names).Value;
        }

        return text.Plural("content_compositionInUse", usedBy.Count, composition.Name ?? string.Empty, names).Value;
    }

    /// <summary>
    /// The settings of a property editor that hold content type ids a deleted type is taken out of: the Block List
    /// editor's allowed element types and the content picker's allowed types (a site's editor with a setting of one of
    /// these names too).
    /// </summary>
    private static readonly string[] TypeIdSettings = ["AllowedElementTypeIds", "AllowedContentTypes"];

    /// <summary>
    /// Stages taking the type <paramref name="typeId"/> out of every other type: its allowed children and its
    /// properties' allowed types (<see cref="TypeIdSettings"/>), as Umbraco's delete removes the type's allowed-child
    /// rows (<c>ContentTypeRepositoryBase.GetDeleteClauses</c>). A list it was the only one of is left empty. Types are
    /// few: all are read.
    /// </summary>
    private static async Task StageRemoveTypeReferencesAsync(IZauberDbContext dbContext, Guid typeId,
        CancellationToken cancellationToken)
    {
        var idText = typeId.ToString();
        foreach (var other in await dbContext.ContentTypes.AsTracking().Where(x => x.Id != typeId)
                     .ToListAsync(cancellationToken))
        {
            var changed = false;
            if (other.AllowedChildContentTypes.Contains(typeId))
            {
                other.AllowedChildContentTypes = other.AllowedChildContentTypes.Where(id => id != typeId).ToList();
                changed = true;
            }

            foreach (var property in other.ContentProperties)
            {
                if (property.Settings != null &&
                    property.Settings.Contains(idText, StringComparison.OrdinalIgnoreCase) &&
                    WithoutTypeId(property.Settings, typeId) is { } cleaned)
                {
                    property.Settings = cleaned;
                    changed = true;
                }
            }

            if (changed)
            {
                other.DateUpdated = DateTime.UtcNow;
            }
        }
    }

    /// <summary>
    /// The editor settings (JSON) without <paramref name="typeId"/> in its <see cref="TypeIdSettings"/> lists, or null
    /// when they don't hold it there (or are not a JSON object).
    /// </summary>
    private static string? WithoutTypeId(string settings, Guid typeId)
    {
        JsonNode? root;
        try
        {
            root = JsonNode.Parse(settings);
        }
        catch (JsonException)
        {
            return null;
        }

        if (root is not JsonObject settingsObject)
        {
            return null;
        }

        var changed = false;
        foreach (var (name, node) in settingsObject.ToList())
        {
            // The Block List editor's block types (R4.10c): a deleted element type's row goes, a deleted settings type
            // leaves its rows without settings
            if (node is JsonArray blocks && string.Equals(name, "Blocks", StringComparison.OrdinalIgnoreCase))
            {
                changed |= WithoutBlockType(blocks, typeId);
                continue;
            }

            if (node is not JsonArray ids ||
                !TypeIdSettings.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            foreach (var item in ids.ToList())
            {
                if (item is JsonValue value && value.TryGetValue<string>(out var text) &&
                    Guid.TryParse(text, out var id) && id == typeId)
                {
                    ids.Remove(item);
                    changed = true;
                }
            }
        }

        return changed ? settingsObject.ToJsonString() : null;
    }

    /// <summary>
    /// Takes <paramref name="typeId"/> out of the Block List editor's <c>Blocks</c> rows (<c>ElementTypeId</c>,
    /// <c>SettingsElementTypeId</c>): the row of a deleted element type goes; a row whose settings type was deleted keeps
    /// its element type, with no settings. True when a row changed.
    /// </summary>
    private static bool WithoutBlockType(JsonArray blocks, Guid typeId)
    {
        var changed = false;
        foreach (var item in blocks.ToList())
        {
            if (item is not JsonObject block) continue;
            foreach (var (name, value) in block.ToList())
            {
                if (value is not JsonValue idValue || !idValue.TryGetValue<string>(out var text) ||
                    !Guid.TryParse(text, out var id) || id != typeId)
                {
                    continue;
                }

                if (string.Equals(name, "ElementTypeId", StringComparison.OrdinalIgnoreCase))
                {
                    blocks.Remove(item);
                    changed = true;
                    break;
                }

                if (string.Equals(name, "SettingsElementTypeId", StringComparison.OrdinalIgnoreCase))
                {
                    block[name] = null;
                    changed = true;
                }
            }
        }

        return changed;
    }

    /// <summary>
    /// Checks whether a content type has child content types.
    /// </summary>
    /// <param name="parameters">Parent id and caching flag.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True when child content types exist.</returns>
    public async Task<bool> HasChildContentTypeAsync(HasChildContentTypeParameters parameters,
        CancellationToken cancellationToken = default)
    {
        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
        if (parameters.Cached)
        {
            var cacheKey = parameters.GenerateCacheKey<ContentType>("HasContentTypeChild");
            return await cacheService.GetSetCachedItemAsync(cacheKey,
                async () => await dbContext.ContentTypes.AsNoTracking().AnyAsync(c => c.ParentId == parameters.ParentId,
                    cancellationToken: cancellationToken));
        }

        return await dbContext.ContentTypes.AsNoTracking()
            .AnyAsync(c => c.ParentId == parameters.ParentId, cancellationToken: cancellationToken);
    }
}
