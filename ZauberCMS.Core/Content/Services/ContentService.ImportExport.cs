using System.Linq.Dynamic.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Settings;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tags.Services;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Models;
using System.Text.Json;

namespace ZauberCMS.Core.Content.Services;

// Exporting a content type (optionally with its content) as JSON, and importing it (its content only when asked).
public partial class ContentService
{
    public async Task<string?> ExportContentTypeAsync(string alias, bool includeContent = false,
        CancellationToken cancellationToken = default)
    {
        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();

        // Tabs and properties are columns of the type (JSON), not navigations: an Include of them threw
        var contentType = await dbContext.ContentTypes.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Alias == alias, cancellationToken);

        if (contentType == null) return null;

        var exportType = new ContentTypeExport
        {
            Name = contentType.Name ?? string.Empty,
            Description = contentType.Description ?? string.Empty,
            Alias = contentType.Alias ?? string.Empty,
            Icon = contentType.Icon ?? "description",
            IsElementType = contentType.IsElementType,
            BlockLabel = contentType.BlockLabel ?? string.Empty,
            AllowAtRoot = contentType.AllowAtRoot,
            EnableListView = contentType.EnableListView,
            IncludeChildren = contentType.IncludeChildren,
            AvailableContentViews = contentType.AvailableContentViews,
            Tabs = contentType.Tabs,
            ContentProperties = contentType.ContentProperties,
            IsFolder = contentType.IsFolder,
            IsComposition = contentType.IsComposition,
            MediaIdAsString = contentType.MediaIdAsString ?? string.Empty
        };

        // Map CompositionIds to aliases
        if (contentType.CompositionIds.Count != 0)
        {
            // In the type's order, which decides between two compositions' properties of one sort order (ZA-459)
            var compositions = await dbContext.ContentTypes
                .Where(ct => contentType.CompositionIds.Contains(ct.Id))
                .Select(ct => new { ct.Id, ct.Alias })
                .ToListAsync(cancellationToken);
            exportType.CompositionAliases = compositions
                .OrderBy(ct => contentType.CompositionIds.IndexOf(ct.Id))
                .Select(ct => ct.Alias!)
                .ToList();
        }

        // Map AllowedChildContentTypes to aliases
        if (contentType.AllowedChildContentTypes.Count != 0)
        {
            exportType.AllowedChildContentTypeAliases = await dbContext.ContentTypes
                .Where(ct => contentType.AllowedChildContentTypes.Contains(ct.Id))
                .Select(ct => ct.Alias!)
                .ToListAsync(cancellationToken);
        }

        // Map ParentId to alias
        if (contentType.ParentId.HasValue)
        {
            var parent = await dbContext.ContentTypes.FindAsync([contentType.ParentId.Value], cancellationToken);
            exportType.ParentAlias = parent?.Alias ?? string.Empty;
        }

        var package = new ContentTypePackage { Type = exportType };

        if (includeContent)
        {
            // The type's pages, not its blocks (a block belongs to its page) nor pages in the recycle bin; below them
            // the pages of the same type: a child of another type would be imported as this one (ZA-434)
            var rootContents = await dbContext.Contents.AsNoTracking()
                .Where(c => c.ContentTypeId == contentType.Id && c.ParentId == null && !c.IsNestedContent && !c.Deleted)
                .Include(c => c.PropertyData)
                .Include(c => c.Language) // its ISO code goes in the package (it was never loaded, so never there)
                .ToListAsync(cancellationToken);

            // Each value under its property's alias: the type's own and its compositions' (COMP-7)
            var properties = ContentTypeCompositions.PropertiesOf(contentType,
                await ContentTypeCompositions.LoadCompositionsAsync(dbContext, contentType, cancellationToken));
            package.RootContents = await BuildContentExportTree(rootContents, dbContext, contentType, properties,
                cancellationToken);
        }

        return JsonSerializer.Serialize(package, ExportJsonOptions);
    }

    private static readonly JsonSerializerOptions ExportJsonOptions = new() { WriteIndented = true };

    private static async Task<List<ContentExport>> BuildContentExportTree(List<Models.Content> contents,
        IZauberDbContext dbContext, ContentType contentType, IReadOnlyList<PropertyType> properties,
        CancellationToken cancellationToken)
    {
        var exports = new List<ContentExport>();

        foreach (var content in contents)
        {
            var exp = new ContentExport
            {
                Name = content.Name ?? string.Empty,
                Url = content.Url ?? string.Empty,
                ContentTypeAlias = content.ContentTypeAlias ?? string.Empty,
                Published = content.Published,
                Deleted = content.Deleted,
                HideFromNavigation = content.HideFromNavigation,
                InternalRedirectIdAsString = content.InternalRedirectIdAsString ?? string.Empty,
                SortOrder = content.SortOrder,
                ViewComponent = content.ViewComponent,
                LanguageIsoCode = content.Language?.LanguageIsoCode ?? string.Empty,
                // PropertyData
                PropertyData = new Dictionary<string, string>()
            };

            foreach (var pd in content.PropertyData)
            {
                var propType = properties.FirstOrDefault(p => p.Id == pd.ContentTypePropertyId);
                if (propType != null)
                {
                    exp.PropertyData[propType.Alias ?? propType.Name ?? string.Empty] = pd.Value;
                }
            }

            // Children recursively
            var children = await dbContext.Contents.AsNoTracking()
                .Where(c => c.ParentId == content.Id && c.ContentTypeId == contentType.Id && !c.IsNestedContent &&
                            !c.Deleted)
                .Include(c => c.PropertyData)
                .Include(c => c.Language)
                .ToListAsync(cancellationToken);
            exp.Children = await BuildContentExportTree(children, dbContext, contentType, properties,
                cancellationToken);

            exports.Add(exp);
        }

        return exports;
    }

    public Task<HandlerResult<ContentType>> ImportContentTypeAsync(string json,
        CancellationToken cancellationToken = default) =>
        ImportContentTypeAsync(new ImportContentTypeParameters { Json = json }, cancellationToken);

    public async Task<HandlerResult<ContentType>> ImportContentTypeAsync(ImportContentTypeParameters parameters,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var handlerResult = new HandlerResult<ContentType>();
        // A file that isn't a package (not JSON at all, or JSON of another shape) is refused with the same message:
        // the deserialiser threw on anything that isn't JSON, and the admin's import panel took any file (ZA-1150)
        if (ContentTypePackage.Read(parameters.Json) is not { } package)
        {
            handlerResult.AddMessage(text["content_importInvalidJson"], ResultMessageType.Error);
            return handlerResult;
        }

        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
        var user = await currentUserAccessor.GetUserAsync(cancellationToken);

        // Import ContentType
        var export = package.Type;
        // Not tracked: the type is saved through SaveContentTypeAsync, the content below on this context
        var existing = await dbContext.ContentTypes.AsNoTracking().FirstOrDefaultAsync(x => x.Alias == export.Alias, cancellationToken);

        // A type the site already has is not imported over unless the caller asks for it (R5.18, RV-370), as Umbraco's
        // import of a new type refuses one that exists (ContentTypeImportService.Import without a target id): the
        // refusal names the type and where it is
        if (existing != null && !parameters.UpdateExisting)
        {
            handlerResult.AddMessage(text["content_importAliasExists", export.Alias, existing.Name ?? string.Empty,
                (existing.IsComposition
                    ? text["content_importInCompositions"]
                    : existing.IsElementType ? text["content_importInElementTypes"] : text["content_importInContentTypes"]).Value],
                ResultMessageType.Error);
            return handlerResult;
        }

        var contentType = existing ?? new ContentType { Alias = export.Alias };

        contentType.Name = export.Name;
        contentType.Description = export.Description;
        contentType.Icon = export.Icon;
        contentType.IsElementType = export.IsElementType;
        // A package made before block labels has none (null): the type keeps its own; empty clears it
        if (export.BlockLabel != null)
        {
            contentType.BlockLabel = export.BlockLabel.IsNullOrWhiteSpace() ? null : export.BlockLabel;
        }

        contentType.AllowAtRoot = export.AllowAtRoot;
        contentType.EnableListView = export.EnableListView;
        contentType.IncludeChildren = export.IncludeChildren;
        contentType.AvailableContentViews = export.AvailableContentViews;
        contentType.IsFolder = export.IsFolder;
        contentType.IsComposition = export.IsComposition;
        contentType.MediaIdAsString = export.MediaIdAsString;

        // Tabs and properties the type already has keep their ids, matched by alias: stored values point at the
        // property id, so a new id would leave every value behind on the next save (ZA-077). Anything new gets a new
        // id, so the same package imported into two sites can't clash with ids already used there. The system tab
        // keeps its fixed id.
        var existingTabIds = (existing?.Tabs ?? [])
            .GroupBy(t => t.Alias, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().Id, StringComparer.OrdinalIgnoreCase);
        var existingPropertyIds = (existing?.ContentProperties ?? [])
            .GroupBy(p => p.Alias ?? p.Name ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().Id, StringComparer.OrdinalIgnoreCase);

        var tabMap = new Dictionary<string, Guid>();
        foreach (var tab in export.Tabs)
        {
            // Each kept id once: a second tab or property with the same alias gets a new one
            var newId = tab.IsSystemTab
                ? tab.Id
                : existingTabIds.Remove(tab.Alias, out var keptTabId) ? keptTabId : Guid.NewGuid().NewSequentialGuid();
            tabMap[tab.Alias] = newId;
            tab.Id = newId;
        }

        contentType.Tabs = export.Tabs;

        // Set PropertyType TabIds based on map, keep or make ids, create alias map
        var propMap = new Dictionary<string, Guid>();
        foreach (var prop in export.ContentProperties)
        {
            var key = prop.Alias ?? prop.Name ?? string.Empty;
            var newId = existingPropertyIds.Remove(key, out var keptId) ? keptId : Guid.NewGuid().NewSequentialGuid();
            prop.Id = newId;
            propMap[key] = newId;
            if (!string.IsNullOrEmpty(prop.TabAlias) && tabMap.TryGetValue(prop.TabAlias, out var newTabId))
            {
                prop.TabId = newTabId;
            }
        }

        contentType.ContentProperties = export.ContentProperties;

        // Map CompositionAliases to Ids
        contentType.CompositionIds = [];
        var compositions = new List<ContentType>();
        foreach (var compAlias in export.CompositionAliases)
        {
            // Only a composition: a page or element type of that alias is not one (RB.4, COMP-8)
            var comp = await dbContext.ContentTypes.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Alias == compAlias && x.IsComposition, cancellationToken);
            if (comp != null)
            {
                contentType.CompositionIds.Add(comp.Id);
                compositions.Add(comp);
            }
            else
            {
                handlerResult.AddMessage(text["content_importCompositionNotFound", compAlias, export.Name], ResultMessageType.Warning);
            }
        }

        // The package's values of its compositions' properties go to those properties, by alias, as the export wrote
        // them (COMP-7); the type's own come first
        foreach (var property in ContentTypeCompositions.CompositionsOf(contentType, compositions)
                     .SelectMany(c => c.ContentProperties))
        {
            var key = property.Alias ?? property.Name ?? string.Empty;
            propMap.TryAdd(key, property.Id);
        }

        // Map AllowedChildContentTypeAliases to Ids: a page type only, as the Structure view offers (an element type,
        // a composition or a folder of that alias is not one a page can be created as, ZA-1283)
        contentType.AllowedChildContentTypes = new List<Guid>();
        foreach (var childAlias in export.AllowedChildContentTypeAliases)
        {
            var child = await dbContext.ContentTypes.FirstOrDefaultAsync(x => x.Alias == childAlias && !x.IsElementType &&
                !x.IsComposition && !x.IsFolder, cancellationToken);
            if (child != null)
            {
                contentType.AllowedChildContentTypes.Add(child.Id);
            }
            else
            {
                handlerResult.AddMessage(text["content_importChildTypeNotFound", childAlias, export.Name], ResultMessageType.Warning);
            }
        }

        // Map ParentAlias to Id: a folder of the type's own tree only, as each Structure tree loads one kind. A folder of
        // that alias in another tree, or a type that isn't a folder, would hide the type from every tree (ZA-1283)
        if (!string.IsNullOrEmpty(export.ParentAlias))
        {
            var parent = await dbContext.ContentTypes.FirstOrDefaultAsync(x => x.Alias == export.ParentAlias && x.IsFolder &&
                x.IsElementType == export.IsElementType && x.IsComposition == export.IsComposition, cancellationToken);
            if (parent != null)
            {
                contentType.ParentId = parent.Id;
            }
            else
            {
                handlerResult.AddMessage(text["content_importParentNotFound", export.ParentAlias, export.Name], ResultMessageType.Warning);
            }
        }

        // The alias the save gives a type that has none, now: the pages built below carry it
        if (contentType.Alias.IsNullOrWhiteSpace())
        {
            contentType.Alias = contentType.Name.ToAlias();
        }

        // The content is built before anything is written; its warnings (a language or property the site lacks) go
        // back too (ZA-260). An element type's content is blocks, which belong to their page: a package made before
        // the export left them out has its blocks skipped, with a warning (they would have been pages, ZA-434)
        var contentWarnings = new HandlerResult<ContentType>();
        var importedContent = new List<Models.Content>();
        var importedUrls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!parameters.IncludeContent)
        {
            // The type alone unless the caller asks for its pages, as Umbraco's document type import brings in no
            // content: the admin's import panel never asks, so Structure can't create pages (ZA-1280, RV-450)
            if (package.PageCount() is var leftOut and > 0)
            {
                contentWarnings.AddMessage(text.Plural("content_importPagesLeftOut", leftOut), ResultMessageType.Warning);
            }
        }
        else if (contentType.IsElementType && package.RootContents.Count > 0)
        {
            contentWarnings.AddMessage(text["content_importBlocksSkipped"], ResultMessageType.Warning);
        }
        else
        {
            // The package's root pages after the site's own, in the package's order: one with a lower sort order
            // than the site's home page would have become the page "/" shows (ZA-433)
            var nextRootSortOrder = await GetNextSortOrderAsync(dbContext, null, true, cancellationToken) + 1;
            foreach (var rootExp in package.RootContents.OrderBy(x => x.SortOrder))
            {
                rootExp.SortOrder = nextRootSortOrder++;
                await ImportContentRecursive(rootExp, null, contentType, dbContext, user, propMap, contentWarnings,
                    importedContent, importedUrls, cancellationToken);
            }
        }

        // A value longer than its column refuses the whole package, naming the field and the item, before the type
        // is saved: SQL Server and PostgreSQL would fail the save with a database error, SQLite would store it, and
        // a content row refused after the type was saved would leave the type without its content (ZA-361)
        if (FindTooLong(dbContext, contentType, importedContent) is { } tooLong)
        {
            handlerResult.Success = false;
            handlerResult.AddMessage(text["content_importValueTooLong", tooLong.Problem.Field,
                Shorten(tooLong.ItemName), tooLong.Problem.Length, tooLong.Problem.MaxLength], ResultMessageType.Error);
            return handlerResult;
        }

        // Over a type the site has, the save deletes the content of the properties the package does not have (RB.5),
        // matched by alias: the import goes ahead only when the caller allows it (ZA-673). The save itself refuses it,
        // from what it staged, before anything is stored: a dry run in a scope of its own missed a value filled in
        // before the save (ZA-680). The type is read fresh above, so the save's outdated-copy check never stops an import
        var saveParams = new SaveContentTypeParameters { ContentType = contentType, RefuseRemovals = !parameters.AllowRemovals };
        var typeResult = await SaveContentTypeAsync(saveParams, cancellationToken);
        // What the file names but the site lacks (a composition, a child or parent type) goes back with the save's
        // result, so the editor sees it (ZA-260)
        typeResult.Messages.AddRange(handlerResult.Messages);
        if (!typeResult.Success)
        {
            return typeResult;
        }

        if (saveParams.RemovalImpact is { DeletesContent: true } deleted)
        {
            typeResult.Messages.Add(new ResultMessage(text["content_importDeletedContent", contentType.Name ?? string.Empty,
                deleted.Pages + deleted.ChangedBlocks, deleted.Values, deleted.DeletedBlocks], ResultMessageType.Warning));
        }

        typeResult.Messages.AddRange(contentWarnings.Messages);

        // If no content, done
        if (importedContent.Count == 0)
        {
            return typeResult;
        }

        dbContext.Contents.AddRange(importedContent);

        // One save for the imported content and its tag links, with the save hooks. It is a second save: the content
        // type was saved above on its own, so a content save that fails (a veto by an IBeforeEntitySave hook, a
        // database error) leaves the type imported without its content, and the result says it failed (ZA-184).
        // The token is not passed: once the type is saved, a caller that has gone does not stop its content.
        await ContentTagLinks.StageAsync(dbContext, extensionManager, dbContext.Contents.Local.ToList(),
            CancellationToken.None);
        var contentResult = await dbContext.SaveChangesAndLog(Array.Empty<Models.Content>(), null,
            new HandlerResult<Models.Content>(), cacheService, extensionManager, CancellationToken.None);
        if (!contentResult.Success)
        {
            typeResult.Success = false;
            typeResult.Messages.AddRange(contentResult.Messages);
        }

        return typeResult;
    }

    /// <summary>
    /// The first value of the type or of the content to import that its column cannot hold, with the name of the
    /// item it belongs to (a property value: its page).
    /// </summary>
    private static (ColumnTooLong Problem, string? ItemName)? FindTooLong(IZauberDbContext dbContext,
        ContentType contentType, List<Models.Content> content)
    {
        if (dbContext is not DbContext db)
        {
            return null;
        }

        if (ColumnLengths.Find(db, contentType) is { } typeProblem)
        {
            return (typeProblem, contentType.Name);
        }

        foreach (var item in content)
        {
            var problem = ColumnLengths.Find(db, item) ??
                          item.PropertyData.Select(value => ColumnLengths.Find(db, value)).FirstOrDefault(p => p != null);
            if (problem != null)
            {
                return (problem, item.Name);
            }
        }

        return null;
    }

    /// <summary>A name as a message quotes it: the first 60 characters of a long one.</summary>
    private static string Shorten(string? name) =>
        name == null ? string.Empty : name.Length <= 60 ? name : string.Concat(name.AsSpan(0, 60), "…");

    private async Task ImportContentRecursive(ContentExport exp, Models.Content? parent, ContentType contentType,
        IZauberDbContext dbContext, User? user, Dictionary<string, Guid> propMap,
        HandlerResult<ContentType> handlerResult, List<Models.Content> imported, HashSet<string> importedUrls,
        CancellationToken cancellationToken)
    {
        var content = new Models.Content
        {
            Name = exp.Name,
            ContentTypeId = contentType.Id,
            ContentTypeAlias = contentType.Alias,
            Published = exp.Published,
            Deleted = exp.Deleted,
            HideFromNavigation = exp.HideFromNavigation,
            InternalRedirectIdAsString = exp.InternalRedirectIdAsString,
            SortOrder = exp.SortOrder,
            ViewComponent = exp.ViewComponent,
            ParentId = parent?.Id,
            // A page the package has at its root is at the site's root, and each one's path is its ancestors' and
            // its own id, as a save makes them (ZA-431: the import left both unset, so its root pages were not in the
            // content tree and its pages not below their parents for a move, a delete or a descendants query)
            IsRootContent = parent == null,
            // Nobody signed in records no user (D27); Guid.Empty would point at no account
            LastUpdatedById = user?.Id,
            CreatedById = user?.Id,
            DateCreated = DateTime.UtcNow,
            DateUpdated = DateTime.UtcNow
        };
        content.Path = [.. parent?.Path ?? [], content.Id];

        // The URL as a save makes it: normalised as the front end looks it up, and unique (a page of the site or one
        // imported before it already has it: -1, -2, …)
        var url = ContentUrl.Normalize(exp.Url);
        content.Url = await GenerateUniqueUrlAsync(dbContext,
            url.IsNullOrWhiteSpace() ? new SlugHelper().GenerateSlug(exp.Name) : url, cancellationToken,
            content.Id, importedUrls);

        // Language
        if (!string.IsNullOrEmpty(exp.LanguageIsoCode))
        {
            var language = await dbContext.Languages.AsNoTracking()
                .FirstOrDefaultAsync(l => l.LanguageIsoCode == exp.LanguageIsoCode, cancellationToken);
            if (language != null)
            {
                content.LanguageId = language.Id;
            }
            else
            {
                handlerResult.AddMessage(text["content_importLanguageNotFound", exp.LanguageIsoCode, exp.Name],
                    ResultMessageType.Warning);
            }
        }

        // PropertyData
        content.PropertyData = new List<ContentPropertyValue>();
        foreach (var kvp in exp.PropertyData)
        {
            if (propMap.TryGetValue(kvp.Key, out var propId))
            {
                content.PropertyData.Add(new ContentPropertyValue
                {
                    ContentTypePropertyId = propId,
                    Value = kvp.Value,
                    Alias = kvp.Key // Optional
                });
            }
            else
            {
                handlerResult.AddMessage(text["content_importPropertyNotFound", kvp.Key, exp.Name],
                    ResultMessageType.Warning);
            }
        }

        imported.Add(content);

        // Build Path after save, but since we're saving at the end, might need to update later

        // Recurse children
        foreach (var childExp in exp.Children)
        {
            await ImportContentRecursive(childExp, content, contentType, dbContext, user, propMap, handlerResult,
                imported, importedUrls, cancellationToken);
        }
    }
}
