using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tests.Infrastructure;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// Copying a block to the clipboard and pasting it (UI redesign R4.9; RV-465, RV-468): a copy holds the block, its
/// settings row and every block inside it, as the editor shows them; a paste gives every row a new id with the values
/// pointing at the new ones, and is refused whole, with its reason, when the list it goes in would break a rule.
/// </summary>
public class BlockClipboardTests : IAsyncLifetime
{
    /// <summary>Overridden by the PostgreSQL and SQL Server copies of this class at the end of the file.</summary>
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private TestSite _site = null!;
    private ContentBuilder _build = null!;
    private ContentType _item = null!;
    private ContentType _section = null!;
    private ContentType _hero = null!;
    private ContentType _heroSettings = null!;
    private ContentType _text = null!;
    private ContentType _page = null!;
    private ContentType _textOnlyPage = null!;

    // The page's list: sections, and heroes with their settings
    private string _pageListSettings = string.Empty;

    public async ValueTask InitializeAsync()
    {
        _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);
        _build = new ContentBuilder(_site);
        _item = await _build.TypeAsync("item", isElementType: true, properties: [ContentBuilder.TextBox("question")]);
        _text = await _build.TypeAsync("text", isElementType: true, properties: [ContentBuilder.TextBox("body")]);
        _section = await _build.TypeAsync("section", isElementType: true,
            properties: [ContentBuilder.TextBox("heading"), ContentBuilder.BlockList("items", _item.Id)]);
        _hero = await _build.TypeAsync("hero", isElementType: true, properties: [ContentBuilder.TextBox("title")]);
        _heroSettings = await _build.TypeAsync("heroSettings", isElementType: true,
            properties: [ContentBuilder.TextBox("background")]);

        var blocks = ContentBuilder.BlockList("blocks");
        _pageListSettings = JsonSerializer.Serialize(new
        {
            Blocks = new object[]
            {
                new { ElementTypeId = _section.Id, SettingsElementTypeId = (Guid?)null },
                new { ElementTypeId = _hero.Id, SettingsElementTypeId = _heroSettings.Id }
            }
        });
        blocks.Settings = _pageListSettings;
        _page = await _build.TypeAsync("clipPage", properties: [blocks]);
        _textOnlyPage = await _build.TypeAsync("textOnlyPage", properties: [ContentBuilder.BlockList("blocks", _text.Id)]);
    }

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task Paste_remaps_ids_and_respects_allowed_types()
    {
        var (source, section, items) = await CreateSectionPageAsync();
        var copy = await CopyOkAsync(new CopyBlockParameters
        {
            Block = await _build.LoadAsync(section.Id), Label = "Before you visit", SourceName = source.Name
        });
        Assert.Equal(section.Id, copy.BlockId);
        Assert.Equal("Before you visit", copy.Label);
        Assert.Equal(source.Name, copy.SourceName);
        Assert.Equal([section.Id, .. items.Select(i => i.Id)], copy.Blocks.Select(b => b.Id));

        // Pasted into another page's list that allows sections
        var target = await NewPageAsync(_page);
        await _build.SaveTreeOkAsync(target);
        var pasted = await PasteAsync(copy, _pageListSettings, ownerId: target.Id);
        Assert.True(pasted.Success, TestSite.Describe(pasted.Messages));
        var result = pasted.Entity!;
        var original = new HashSet<Guid>([section.Id, .. items.Select(i => i.Id)]);
        Assert.Equal(3, result.Blocks.Count);
        Assert.All(result.Blocks, b => Assert.DoesNotContain(b.Id, original));
        Assert.All(result.Blocks, b => Assert.True(b.IsNestedContent));
        Assert.Null(result.Settings);
        Assert.Same(result.Blocks[0], result.Block);
        Assert.Equal(target.Id, result.Block.RelatedContentId);

        // The block's list points at its new items, in order; each new item at the new block
        var newItems = BlockListValue.Parse(Value(result.Block, "items")).ContentIds.ToList();
        Assert.Equal(result.Blocks.Skip(1).Select(b => b.Id), newItems);
        Assert.All(result.Blocks.Skip(1), b => Assert.Equal(result.Block.Id, b.RelatedContentId));
        Assert.Equal("Is the studio step-free?", Value(result.Blocks[1], "question"));

        // The page's save stores the pasted blocks; the copied ones stay as they were
        ContentBuilder.SetValue(target, "blocks", new BlockListValue([new BlockListEntry(result.Block.Id)]).ToJson());
        await _build.SaveTreeOkAsync(target, [.. result.Blocks]);
        Assert.True(await _build.ExistsAsync(result.Block.Id));
        foreach (var id in newItems)
        {
            Assert.True(await _build.ExistsAsync(id));
        }

        Assert.Equal(Ids(items), BlockListValue.Parse(await StoredValueAsync(section.Id, "items")).ContentIds);

        // A list that does not allow its type refuses it, with the reason
        var refused = await PasteAsync(copy, JsonSerializer.Serialize(new { AllowedElementTypeIds = new[] { _text.Id } }),
            listName: "Page sections");
        AssertRefused(refused, "section isn't allowed in Page sections.");
    }

    [Fact]
    public async Task Copy_holds_the_unsaved_values_and_the_settings_row()
    {
        var hero = await _build.NewAsync(_hero, "Hero", ("title", "Welcome"));
        var settings = await _build.NewAsync(_heroSettings, "Hero settings", ("background", "dark"));
        var page = await NewPageAsync(_page, new BlockListEntry(hero.Id, settings.Id));
        await _build.SaveTreeOkAsync(page, hero, settings);

        // The settings row edited in the editor, not saved: the copy has the edit
        var editedSettings = await _build.LoadAsync(settings.Id);
        ContentBuilder.SetValue(editedSettings, "background", "light");
        var copy = await CopyOkAsync(new CopyBlockParameters
        {
            Block = await _build.LoadAsync(hero.Id), SettingsId = settings.Id, Drafts = [editedSettings]
        });

        Assert.Equal(settings.Id, copy.SettingsId);
        Assert.Equal([hero.Id, settings.Id], copy.Blocks.Select(b => b.Id));
        var pasted = await PasteAsync(copy, _pageListSettings);
        Assert.True(pasted.Success, TestSite.Describe(pasted.Messages));
        Assert.NotNull(pasted.Entity!.Settings);
        Assert.NotEqual(settings.Id, pasted.Entity.Settings!.Id);
        Assert.Equal(_heroSettings.Id, pasted.Entity.Settings.ContentTypeId);
        Assert.Equal("light", Value(pasted.Entity.Settings, "background"));
    }

    [Fact]
    public async Task Paste_refused_when_a_type_was_deleted()
    {
        var (_, section, _) = await CreateSectionPageAsync();
        var copy = await CopyOkAsync(new CopyBlockParameters { Block = await _build.LoadAsync(section.Id), Label = "Faq" });

        // A block inside it of a type gone since
        copy.Blocks[1].ContentTypeId = Guid.NewGuid();
        AssertRefused(await PasteAsync(copy, _pageListSettings), "A block inside 'Faq' is of a type deleted after it was copied.");

        // The block's own
        copy.Blocks[0].ContentTypeId = Guid.NewGuid();
        AssertRefused(await PasteAsync(copy, _pageListSettings), "The block type of 'Faq' was deleted after it was copied.");
    }

    [Fact]
    public async Task Paste_refused_when_the_list_is_full()
    {
        var (_, section, _) = await CreateSectionPageAsync();
        var copy = await CopyOkAsync(new CopyBlockParameters { Block = await _build.LoadAsync(section.Id) });
        var full = JsonSerializer.Serialize(new { AllowedElementTypeIds = new[] { _section.Id }, MaxBlocks = 2 });

        Assert.True((await PasteAsync(copy, full, listCount: 1)).Success);
        AssertRefused(await PasteAsync(copy, full, listCount: 2, listName: "Page sections"),
            "Page sections holds at most 2 blocks.");
    }

    [Fact]
    public async Task Paste_refused_deeper_than_the_nesting_limit()
    {
        var (_, section, _) = await CreateSectionPageAsync();
        var copy = await CopyOkAsync(new CopyBlockParameters { Block = await _build.LoadAsync(section.Id) });

        // Its items sit one level below it: at level 19 they are at 20, at level 20 they would be at 21
        Assert.True((await PasteAsync(copy, _pageListSettings, level: BlockLimits.MaxDepth - 1)).Success);
        AssertRefused(await PasteAsync(copy, _pageListSettings, level: BlockLimits.MaxDepth),
            $"Blocks can't be nested deeper than {BlockLimits.MaxDepth} levels.");
    }

    [Fact]
    public async Task Paste_refused_when_a_list_inside_breaks_its_rules()
    {
        var (_, section, _) = await CreateSectionPageAsync();
        var copy = await CopyOkAsync(new CopyBlockParameters { Block = await _build.LoadAsync(section.Id) });

        // A block inside of a type its list does not allow (its list's types changed after the copy)
        copy.Blocks[2].ContentTypeId = _text.Id;
        AssertRefused(await PasteAsync(copy, _pageListSettings), "Section › items: text isn't allowed in items.");
    }

    [Fact]
    public async Task Paste_leaves_out_settings_the_list_does_not_give()
    {
        var hero = await _build.NewAsync(_hero, "Hero", ("title", "Welcome"));
        var settings = await _build.NewAsync(_heroSettings, "Hero settings", ("background", "dark"));
        var page = await NewPageAsync(_page, new BlockListEntry(hero.Id, settings.Id));
        await _build.SaveTreeOkAsync(page, hero, settings);
        var copy = await CopyOkAsync(new CopyBlockParameters
        {
            Block = await _build.LoadAsync(hero.Id), SettingsId = settings.Id
        });

        // A list that allows heroes without settings: the hero alone, as its panel leaves out a stale row (RV-420)
        var noSettings = JsonSerializer.Serialize(new { AllowedElementTypeIds = new[] { _hero.Id } });
        var pasted = await PasteAsync(copy, noSettings, listName: "Sections");
        Assert.True(pasted.Success, TestSite.Describe(pasted.Messages));
        Assert.Null(pasted.Entity!.Settings);
        Assert.Equal(_hero.Id, Assert.Single(pasted.Entity.Blocks).ContentTypeId);

        // A list that gives heroes another settings type: the same
        var otherSettings = JsonSerializer.Serialize(new
        {
            Blocks = new object[] { new { ElementTypeId = _hero.Id, SettingsElementTypeId = _text.Id } }
        });
        var other = await PasteAsync(copy, otherSettings);
        Assert.True(other.Success, TestSite.Describe(other.Messages));
        Assert.Null(other.Entity!.Settings);
    }

    [Fact]
    public async Task Paste_refused_over_the_page_block_limit()
    {
        var target = await NewPageAsync(_page);
        await _build.SaveTreeOkAsync(target);

        // A copy of a section that holds as many items as a page may hold blocks: with the section, one too many
        var itemIds = Enumerable.Range(0, BlockLimits.MaxBlocks).Select(_ => Guid.NewGuid()).ToList();
        var itemsProperty = (await _build.StoredTypeAsync(_section.Id)).ContentProperties.Single(p => p.Alias == "items");
        var questionProperty = (await _build.StoredTypeAsync(_item.Id)).ContentProperties.Single();
        var sectionRow = new BlockClipboardBlock
        {
            Id = Guid.NewGuid(), ContentTypeId = _section.Id, Name = "Big", Published = true,
            Values = { [itemsProperty.Id] = new BlockListValue(itemIds.Select(id => new BlockListEntry(id))).ToJson() }
        };
        var copy = new BlockClipboardEntry
        {
            BlockId = sectionRow.Id, ContentTypeId = _section.Id, Label = "Big",
            Blocks =
            [
                sectionRow,
                .. itemIds.Select(id => new BlockClipboardBlock
                {
                    Id = id, ContentTypeId = _item.Id, Published = true, Values = { [questionProperty.Id] = "Q" }
                })
            ]
        };

        var refused = await PasteAsync(copy, _pageListSettings, ownerId: target.Id);
        Assert.False(refused.Success);
        Assert.StartsWith("This page has more blocks than can be saved",
            Assert.Single(refused.Messages, m => m.MessageType == ResultMessageType.Error).Message);

        // A new page (not stored): the copy alone is over the limit
        Assert.False((await PasteAsync(copy, _pageListSettings)).Success);
    }

    // ---- helpers ----

    /// <summary>A published page with one section block that holds two items.</summary>
    private async Task<(ContentItem Page, ContentItem Section, ContentItem[] Items)> CreateSectionPageAsync()
    {
        var first = await _build.NewAsync(_item, "First", ("question", "Is the studio step-free?"));
        var second = await _build.NewAsync(_item, "Second", ("question", "Can I bring a brief?"));
        var section = await _build.NewAsync(_section, "Section", ("heading", "Before you visit"),
            ("items", ContentBuilder.Ids(first, second)));
        var page = await NewPageAsync(_page, new BlockListEntry(section.Id));
        await _build.SaveTreeOkAsync(page, section, first, second);
        return (page, section, [first, second]);
    }

    private Task<ContentItem> NewPageAsync(ContentType type, params BlockListEntry[] entries) =>
        _build.NewAsync(type, "Page " + Guid.NewGuid().ToString("N")[..6], ("blocks", new BlockListValue(entries).ToJson()));

    private async Task<BlockClipboardEntry> CopyOkAsync(CopyBlockParameters parameters)
    {
        using var scope = _site.CreateScope();
        var result = await scope.ServiceProvider.GetRequiredService<IBlockClipboardService>().CopyBlockAsync(parameters, Ct);
        Assert.True(result.Success, TestSite.Describe(result.Messages));
        return result.Entity!;
    }

    private async Task<HandlerResult<PastedBlock>> PasteAsync(BlockClipboardEntry entry, string listSettings,
        int listCount = 0, int level = 1, Guid? ownerId = null, string listName = "blocks")
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IBlockClipboardService>().PasteBlockAsync(
            new PasteBlockParameters
            {
                Entry = entry, ListSettings = listSettings, ListCount = listCount, Level = level, OwnerId = ownerId,
                ListName = listName
            }, Ct);
    }

    private static void AssertRefused(HandlerResult<PastedBlock> result, string message)
    {
        Assert.False(result.Success);
        Assert.Null(result.Entity);
        Assert.Equal(message, Assert.Single(result.Messages, m => m.MessageType == ResultMessageType.Error).Message);
    }

    private static string? Value(ContentItem content, string alias) =>
        content.PropertyData.SingleOrDefault(p => p.Alias == alias)?.Value;

    private static List<Guid> Ids(IEnumerable<ContentItem> items) => items.Select(i => i.Id).ToList();

    private Task<string?> StoredValueAsync(Guid contentId, string alias) =>
        _site.QueryDatabaseAsync(db => db.ContentPropertyValues.AsNoTracking()
            .Where(x => x.ContentId == contentId && x.Alias == alias).Select(x => x.Value).SingleOrDefaultAsync(Ct));
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class BlockClipboardTestsOnPostgreSql : BlockClipboardTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class BlockClipboardTestsOnSqlServer : BlockClipboardTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
