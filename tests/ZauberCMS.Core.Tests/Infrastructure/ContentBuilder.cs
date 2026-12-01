using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Content.Services;
using ZauberCMS.Core.Shared.Models;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Core.Tests.Infrastructure;

/// <summary>
/// Types, pages and blocks for the composition and element-type tests (Roadmap PB), saved through the real services
/// as the admin saves them.
/// </summary>
internal sealed class ContentBuilder(TestSite site)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static PropertyType TextBox(string alias) => new()
    {
        Alias = alias, Name = alias, ComponentAlias = "ZauberCMS.Textbox", Component = "ZauberCMS.Components.Editors.TextBox"
    };

    public static PropertyType BlockList(string alias, params Guid[] allowedElementTypeIds) => new()
    {
        Alias = alias, Name = alias,
        ComponentAlias = BlockListNestedContentReferenceProvider.BlockListEditorAlias,
        Component = "ZauberCMS.Components.Editors.BlockListEditorProperty",
        Settings = allowedElementTypeIds.Length == 0
            ? null
            : JsonSerializer.Serialize(new { AllowedElementTypeIds = allowedElementTypeIds })
    };

    public static PropertyType Tags(string alias) => new()
    {
        Alias = alias, Name = alias, ComponentAlias = "ZauberCMS.Tags", Component = "ZauberCMS.Components.Editors.Tags"
    };

    /// <summary>A page type, element type or composition, saved; fails the test if the save is refused.</summary>
    public async Task<ContentType> TypeAsync(string alias, bool isElementType = false, bool isComposition = false,
        IEnumerable<ContentType>? compositions = null, params PropertyType[] properties)
    {
        var result = await SaveTypeAsync(new ContentType
        {
            Name = alias, Alias = alias, AllowAtRoot = !isElementType && !isComposition, IsElementType = isElementType,
            IsComposition = isComposition, CompositionIds = compositions?.Select(c => c.Id).ToList() ?? [],
            ContentProperties = [.. properties]
        });
        Assert.True(result.Success, TestSite.Describe(result.Messages));
        return result.Entity!;
    }

    public Task<HandlerResult<ContentType>> SaveTypeAsync(ContentType type) =>
        SaveTypeAsync(new SaveContentTypeParameters { ContentType = type });

    public Task<HandlerResult<ContentType>> SaveTypeAsync(SaveContentTypeParameters parameters) =>
        WithContentService(s => s.SaveContentTypeAsync(parameters, Ct));

    public Task<HandlerResult<ContentType>> DeleteTypeAsync(Guid id) =>
        WithContentService(s => s.DeleteContentTypeAsync(new DeleteContentTypeParameters { ContentTypeId = id }, Ct));

    /// <summary>The type as stored, not tracked: a copy to change and save again, as the admin's page does.</summary>
    public Task<ContentType> StoredTypeAsync(Guid id) =>
        site.QueryDatabaseAsync(db => db.ContentTypes.AsNoTracking().SingleAsync(x => x.Id == id, Ct));

    /// <summary>A new page (or, for an element type, a block) of the type with values for any of its properties.</summary>
    public async Task<ContentItem> NewAsync(ContentType type, string name, params (string Alias, string Value)[] values)
    {
        var properties = await site.QueryDatabaseAsync(db => ContentTypeCompositions.LoadPropertiesAsync(db, type.Id, Ct));
        var item = new ContentItem
        {
            Name = name, ContentTypeId = type.Id, ContentTypeAlias = type.Alias, IsNestedContent = type.IsElementType,
            IsRootContent = !type.IsElementType, Published = true
        };
        foreach (var (alias, value) in values)
        {
            item.PropertyData.Add(new ContentPropertyValue
            {
                ContentId = item.Id, Alias = alias, Value = value,
                ContentTypePropertyId = properties.Single(p => p.Alias == alias).Id
            });
        }

        return item;
    }

    public Task<HandlerResult<ContentItem>> SaveTreeAsync(ContentItem root, IEnumerable<ContentItem> blocks,
        bool draftOnly = false) =>
        WithContentService(s => s.SaveContentAsync(new SaveContentParameters
        {
            Content = root, Blocks = [.. blocks], SaveUnpublishedOnly = draftOnly
        }, Ct));

    public async Task SaveTreeOkAsync(ContentItem root, params ContentItem[] blocks)
    {
        var result = await SaveTreeAsync(root, blocks);
        Assert.True(result.Success, TestSite.Describe(result.Messages));
    }

    public async Task<ContentItem> LoadAsync(Guid id) =>
        await WithContentService(s => s.GetContentAsync(
            new GetContentParameters { Id = id, IncludeUnpublished = true, IncludeDeleted = true, Cached = false }, Ct))
        ?? throw new InvalidOperationException("Content not found.");

    public static void SetValue(ContentItem content, string alias, string value)
    {
        content.PropertyData.Single(p => p.Alias == alias).Value = value;
        content.InvalidateContentValuesCache();
    }

    public static string Ids(params ContentItem[] items) =>
        JsonSerializer.Serialize(items.Select(x => x.Id).ToList());

    public Task<bool> ExistsAsync(Guid id) =>
        site.QueryDatabaseAsync(db => db.Contents.AsNoTracking().AnyAsync(x => x.Id == id, Ct));

    public Task<List<ContentPropertyValue>> StoredValuesAsync(Guid contentId) =>
        site.QueryDatabaseAsync(db => db.ContentPropertyValues.AsNoTracking().Where(x => x.ContentId == contentId)
            .ToListAsync(Ct));

    public async Task<T> WithContentService<T>(Func<IContentService, Task<T>> call)
    {
        using var scope = site.CreateScope();
        return await call(scope.ServiceProvider.GetRequiredService<IContentService>());
    }

    public async Task<T> WithVersioningService<T>(Func<IContentVersioningService, Task<T>> call)
    {
        using var scope = site.CreateScope();
        return await call(scope.ServiceProvider.GetRequiredService<IContentVersioningService>());
    }
}
