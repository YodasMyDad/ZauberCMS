using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Components.Editors;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Mapping;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Shared.Models;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Admin.E2E.BlockLists;

/// <summary>
/// A test's own block list types and pages (UI redesign R4.7, R4.10c), made through the services as the admin makes
/// them: element types, a page type whose block list has the given settings, and a page of it under Legal with its
/// blocks. Every name carries the test's suffix; <see cref="DeleteAsync"/> takes them away again.
/// </summary>
internal sealed class BlockListSamples(AdminSite site)
{
    private readonly List<Guid> _types = [];
    private readonly List<Guid> _pages = [];

    public string Suffix { get; } = Guid.NewGuid().ToString("N")[..6];

    /// <summary>An element type with a text box "title", and the given block lists.</summary>
    public Task<ContentType> ElementTypeAsync(string name, params (string Alias, object? Settings)[] lists) =>
        TypeAsync(name + " " + Suffix, isElementType: true, [("title", null, false, false), .. lists.Select(l => (l.Alias, l.Settings, true, false))]);

    /// <summary>
    /// An element type in <paramref name="folder"/> (an element type folder: the catalogue's group, R4.3), with an icon
    /// and a description, a text box "title" and the given block lists.
    /// </summary>
    public Task<ContentType> ElementTypeInAsync(ContentType? folder, string name, string icon, string description,
        params (string Alias, object? Settings)[] lists) =>
        TypeAsync(name + " " + Suffix, isElementType: true,
            [("title", null, false, false), .. lists.Select(l => (l.Alias, l.Settings, true, false))],
            folder?.Id, icon, description);

    /// <summary>An element type folder (the catalogue's group heading, R4.3).</summary>
    public async Task<ContentType> FolderAsync(string name)
    {
        var folder = new ContentType
        {
            Name = name + " " + Suffix, Alias = new string((name + Suffix).Where(char.IsLetterOrDigit).ToArray()),
            IsElementType = true, IsFolder = true, Icon = "folder"
        };
        var saved = await site.Data.AsAdministratorAsync(async sp =>
        {
            var result = await sp.GetRequiredService<IContentService>()
                .SaveContentTypeAsync(new SaveContentTypeParameters { ContentType = folder });
            return result.Entity ?? throw new InvalidOperationException(string.Join("; ", result.Messages.Select(m => m.Message)));
        });
        _types.Add(saved.Id);
        return saved;
    }

    /// <summary>An element type whose text box "title" is required (R4.12: a block left with a problem), and the given lists.</summary>
    public Task<ContentType> RequiredTitleTypeAsync(string name, params (string Alias, object? Settings)[] lists) =>
        TypeAsync(name + " " + Suffix, isElementType: true, [("title", null, false, true), .. lists.Select(l => (l.Alias, l.Settings, true, false))]);

    /// <summary>A page type with one block list "blocks", allowed under Legal.</summary>
    public async Task<ContentType> PageTypeAsync(string name, object? listSettings)
    {
        var type = await TypeAsync(name + " " + Suffix, isElementType: false, [("blocks", listSettings, true, false)]);
        await site.Data.AllowUnderLegalAsync(type.Id);
        return type;
    }

    /// <summary>A new block of <paramref name="type"/> (its title set), with the given lists' blocks.</summary>
    public static ContentItem Block(ContentType type, string title, params (string Alias, ContentItem[] Blocks)[] lists)
    {
        var block = new ContentItem
        {
            Name = title, ContentTypeId = type.Id, ContentTypeAlias = type.Alias, IsNestedContent = true, Published = true
        };
        Set(block, type, "title", title);
        foreach (var (alias, blocks) in lists)
        {
            Set(block, type, alias, JsonSerializer.Serialize(blocks.Select(b => b.Id).ToList()));
        }

        return block;
    }

    /// <summary>A published page of <paramref name="type"/> under Legal whose list holds <paramref name="blocks"/>, saved with
    /// every block in <paramref name="all"/>.</summary>
    public async Task<ContentItem> PageAsync(ContentType type, string name, ContentItem[] blocks, params ContentItem[] all)
    {
        var page = new ContentItem
        {
            Name = name + " " + Suffix, ContentTypeId = type.Id, ContentTypeAlias = type.Alias, ParentId = site.Data.LegalId,
            Published = true
        };
        Set(page, type, "blocks", JsonSerializer.Serialize(blocks.Select(b => b.Id).ToList()));
        var saved = await site.Data.AsAdministratorAsync(async sp =>
        {
            var result = await sp.GetRequiredService<IContentService>().SaveContentAsync(new SaveContentParameters
            {
                Content = page, Blocks = [.. all]
            });
            return result.Entity ?? throw new InvalidOperationException(string.Join("; ", result.Messages.Select(m => m.Message)));
        });
        _pages.Add(saved.Id);
        return saved;
    }

    /// <summary>The list's settings changed after its pages were made (a rule set later).</summary>
    public Task SetListSettingsAsync(ContentType type, string alias, object settings) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            var content = sp.GetRequiredService<IContentService>();
            var stored = await content.GetContentTypeAsync(new GetContentTypeParameters { Id = type.Id })
                         ?? throw new InvalidOperationException("The type is gone.");
            stored.ContentProperties.Single(p => p.Alias == alias).Settings = JsonSerializer.Serialize(settings);
            var result = await content.SaveContentTypeAsync(new SaveContentTypeParameters { ContentType = stored });
            return result.Success ? true : throw new InvalidOperationException(string.Join("; ", result.Messages.Select(m => m.Message)));
        });

    /// <summary>A value of an item as the editor shows it: its draft's when a "Save" of its page gave it one.</summary>
    public Task<string?> ValueOfAsync(Guid itemId, string alias) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            var item = await sp.GetRequiredService<IContentService>().GetContentAsync(new GetContentParameters
            {
                Id = itemId, IncludeUnpublished = true, IncludeUnpublishedContent = true, Cached = false
            });
            if (item?.UnpublishedContent != null)
            {
                item = item.IsNestedContent
                    ? item.UnpublishedContent.JsonContent.MapBlockDraftTo(item)
                    : item.UnpublishedContent.JsonContent;
            }

            return item?.PropertyData.FirstOrDefault(p => p.Alias == alias)?.Value;
        });

    /// <summary>The block ids of an item's list, as the editor shows it (its draft's first).</summary>
    public async Task<List<Guid>> BlockIdsAsync(Guid itemId, string alias) =>
        BlockListValue.TryParse(await ValueOfAsync(itemId, alias), out var list) ? [.. list.ContentIds] : [];

    /// <summary>A settings element type (UI redesign R4.10d): a text box "anchor" on its Content tab, required or not.</summary>
    public Task<ContentType> SettingsTypeAsync(string name, bool required = false) =>
        TypeAsync(name + " " + Suffix, isElementType: true, [("anchor", null, false, required)]);

    /// <summary>A block's settings row of <paramref name="settingsType"/>, its anchor set (R4.10d).</summary>
    public static ContentItem SettingsRow(ContentType settingsType, string anchor)
    {
        var row = new ContentItem
        {
            Name = settingsType.Name, ContentTypeId = settingsType.Id, ContentTypeAlias = settingsType.Alias,
            IsNestedContent = true, Published = true
        };
        Set(row, settingsType, "anchor", anchor);
        return row;
    }

    /// <summary>
    /// A published page of <paramref name="type"/> under Legal whose list holds <paramref name="blocks"/>, each with its
    /// settings row or none (the pairs, R4.10a), saved with every row in <paramref name="all"/>.
    /// </summary>
    public async Task<ContentItem> PageWithSettingsAsync(ContentType type, string name,
        (ContentItem Block, ContentItem? Settings)[] blocks, params ContentItem[] all)
    {
        var page = new ContentItem
        {
            Name = name + " " + Suffix, ContentTypeId = type.Id, ContentTypeAlias = type.Alias, ParentId = site.Data.LegalId,
            Published = true
        };
        Set(page, type, "blocks", new BlockListValue(blocks.Select(b => new BlockListEntry(b.Block.Id, b.Settings?.Id))).ToJson());
        var saved = await site.Data.AsAdministratorAsync(async sp =>
        {
            var result = await sp.GetRequiredService<IContentService>().SaveContentAsync(new SaveContentParameters
            {
                Content = page, Blocks = [.. all]
            });
            return result.Entity ?? throw new InvalidOperationException(string.Join("; ", result.Messages.Select(m => m.Message)));
        });
        _pages.Add(saved.Id);
        return saved;
    }

    /// <summary>An item's list as the editor shows it (its draft's first): its blocks, each with its settings row.</summary>
    public async Task<BlockListValue> ListAsync(Guid itemId, string alias) =>
        BlockListValue.Parse(await ValueOfAsync(itemId, alias));

    /// <summary>The test's pages, then its types.</summary>
    public async Task DeleteAsync()
    {
        foreach (var id in _pages)
        {
            await site.Data.DeletePageAsync(id);
        }

        foreach (var id in Enumerable.Reverse(_types))
        {
            await site.Data.AsAdministratorAsync(sp => sp.GetRequiredService<IContentService>()
                .DeleteContentTypeAsync(new DeleteContentTypeParameters { ContentTypeId = id }));
        }
    }

    private async Task<ContentType> TypeAsync(string name, bool isElementType,
        IEnumerable<(string Alias, object? Settings, bool IsList, bool Required)> properties, Guid? folder = null,
        string icon = "widgets", string? description = null)
    {
        var tab = new Tab { Name = "Content", SortOrder = 1 };
        var tabs = new ContentType().Tabs;
        tabs.Insert(0, tab);
        var list = new BlockListEditorProperty();
        var text = new TextProperty();
        var order = 0;
        var type = new ContentType
        {
            Name = name, Alias = new string(name.Where(char.IsLetterOrDigit).ToArray()), Icon = icon,
            Description = description, ParentId = folder, IsElementType = isElementType, Tabs = tabs,
            ContentProperties = properties.Select(p => new PropertyType
            {
                Name = p.Alias == "title" ? "Title" : char.ToUpperInvariant(p.Alias[0]) + p.Alias[1..],
                Alias = p.Alias, TabId = tab.Id, TabAlias = tab.Alias, SortOrder = order++, IsRequired = p.Required,
                Component = p.IsList ? list.GetType().FullName : text.GetType().FullName,
                ComponentAlias = p.IsList ? list.Alias : text.Alias,
                Settings = p.Settings == null ? null : JsonSerializer.Serialize(p.Settings)
            }).ToList()
        };
        var saved = await site.Data.AsAdministratorAsync(async sp =>
        {
            var result = await sp.GetRequiredService<IContentService>()
                .SaveContentTypeAsync(new SaveContentTypeParameters { ContentType = type });
            return result.Entity ?? throw new InvalidOperationException(string.Join("; ", result.Messages.Select(m => m.Message)));
        });
        _types.Add(saved.Id);
        return saved;
    }

    private static void Set(ContentItem item, ContentType type, string alias, string value) =>
        item.PropertyData.Add(new ContentPropertyValue
        {
            ContentId = item.Id, Alias = alias, Value = value,
            ContentTypePropertyId = type.ContentProperties.Single(p => p.Alias == alias).Id
        });
}
