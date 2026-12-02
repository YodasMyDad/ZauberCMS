using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Tests.Infrastructure;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// The front end reads each block with its settings (UI redesign R4.10e): <c>GetBlockItems</c> gives the published
/// blocks of a list, in order, each with its settings row's live values; a settings row has no publish state of its
/// own. An admin preview reads the unsaved settings the editor put on its copy.
/// </summary>
public class BlockItemsTests : IAsyncLifetime
{
    /// <summary>Overridden by the PostgreSQL and SQL Server copies of this class at the end of the file.</summary>
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private TestSite _site = null!;
    private ContentBuilder _build = null!;
    private ContentType _page = null!;
    private ContentType _hero = null!;
    private ContentType _text = null!;
    private ContentType _heroSettings = null!;

    public async ValueTask InitializeAsync()
    {
        _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);
        _build = new ContentBuilder(_site);
        _hero = await _build.TypeAsync("hero", isElementType: true, properties: [ContentBuilder.TextBox("title")]);
        _text = await _build.TypeAsync("text", isElementType: true, properties: [ContentBuilder.TextBox("body")]);
        _heroSettings = await _build.TypeAsync("heroSettings", isElementType: true,
            properties: [ContentBuilder.TextBox("background")]);
        var blocks = ContentBuilder.BlockList("blocks");
        blocks.Settings = JsonSerializer.Serialize(new
        {
            Blocks = new object[]
            {
                new { ElementTypeId = _hero.Id, SettingsElementTypeId = _heroSettings.Id },
                new { ElementTypeId = _text.Id }
            }
        });
        _page = await _build.TypeAsync("itemsPage", properties: [blocks]);
    }

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task Front_end_gets_published_settings()
    {
        var hero = await _build.NewAsync(_hero, "Hero", ("title", "Welcome"));
        // A settings row's own flag does not hide it: it shows with its block
        var settings = await _build.NewAsync(_heroSettings, "Hero settings", ("background", "dark"));
        settings.Published = false;
        var text = await _build.NewAsync(_text, "Text", ("body", "Hello"));
        var hidden = await _build.NewAsync(_hero, "Hidden", ("title", "Not yet"));
        hidden.Published = false;
        var hiddenSettings = await _build.NewAsync(_heroSettings, "Hidden settings", ("background", "red"));
        var page = await _build.NewAsync(_page, "Home", ("blocks", new BlockListValue([
            new BlockListEntry(hero.Id, settings.Id), new BlockListEntry(text.Id),
            new BlockListEntry(hidden.Id, hiddenSettings.Id)
        ]).ToJson()));
        await _build.SaveTreeOkAsync(page, hero, settings, text, hidden, hiddenSettings);

        // A "Save only" of new settings: the live site keeps the published ones
        var edited = await _build.LoadAsync(settings.Id);
        ContentBuilder.SetValue(edited, "background", "light");
        Assert.True((await _build.SaveTreeAsync(await _build.LoadAsync(page.Id), [edited], draftOnly: true)).Success);

        var live = await _build.LoadAsync(page.Id);
        var items = await _build.WithContentService(s => live.GetBlockItems("blocks", s));

        Assert.Equal([hero.Id, text.Id], items.Select(i => i.Block.Id));
        Assert.Equal(settings.Id, items[0].Settings?.Id);
        Assert.Equal("dark", items[0].Settings!.GetValue<string>("background"));
        Assert.Null(items[1].Settings);
        // GetBlocks reads the same blocks, without settings
        Assert.Equal([hero.Id, text.Id], (await _build.WithContentService(s => live.GetBlocks("blocks", s)))
            .Select(b => b.Id));
    }

    [Fact]
    public async Task An_admin_preview_gets_the_unsaved_settings()
    {
        var hero = await _build.NewAsync(_hero, "Hero", ("title", "Welcome"));
        var settings = await _build.NewAsync(_heroSettings, "Hero settings", ("background", "dark"));
        var page = await _build.NewAsync(_page, "Home",
            ("blocks", new BlockListValue([new BlockListEntry(hero.Id, settings.Id)]).ToJson()));
        await _build.SaveTreeOkAsync(page, hero, settings);

        // What the editor's scope puts on a preview copy: the unsaved settings under the list's alias
        var preview = await _build.LoadAsync(page.Id);
        var unsaved = await _build.LoadAsync(settings.Id);
        ContentBuilder.SetValue(unsaved, "background", "light");
        preview.PendingBlockListChanges["blocks"] = new Dictionary<Guid, ZauberCMS.Core.Content.Models.Content>
        {
            [settings.Id] = unsaved
        };

        var items = await _build.WithContentService(s => preview.GetBlockItems("blocks", s, includePendingChanges: true));

        var item = Assert.Single(items);
        Assert.Equal(hero.Id, item.Block.Id);
        Assert.Equal("light", item.Settings!.GetValue<string>("background"));
    }

    [Fact]
    public async Task Pending_changes_keep_content_type_when_overlaying_saved_draft()
    {
        var hero = await _build.NewAsync(_hero, "Hero", ("title", "Live title"));
        var settings = await _build.NewAsync(_heroSettings, "Hero settings", ("background", "dark"));
        var page = await _build.NewAsync(_page, "Home",
            ("blocks", new BlockListValue([new BlockListEntry(hero.Id, settings.Id)]).ToJson()));
        await _build.SaveTreeOkAsync(page, hero, settings);

        // Save pending drafts ("Save only") on both the block and its settings row
        var draftedHero = await _build.LoadAsync(hero.Id);
        ContentBuilder.SetValue(draftedHero, "title", "Draft title");
        var draftedSettings = await _build.LoadAsync(settings.Id);
        ContentBuilder.SetValue(draftedSettings, "background", "light");
        Assert.True((await _build.SaveTreeAsync(await _build.LoadAsync(page.Id), [draftedHero, draftedSettings],
            draftOnly: true)).Success);

        var loaded = await _build.LoadAsync(page.Id);
        var items = await _build.WithContentService(s => loaded.GetBlockItems("blocks", s, includePendingChanges: true));
        var item = Assert.Single(items);
        Assert.Equal("Draft title", item.Block.GetValue<string>("title"));
        Assert.NotNull(item.Block.ContentType);
        Assert.Equal(_hero.Id, item.Block.ContentType!.Id);
        Assert.NotNull(item.Settings);
        Assert.Equal("light", item.Settings.GetValue<string>("background"));
        Assert.NotNull(item.Settings.ContentType);
        Assert.Equal(_heroSettings.Id, item.Settings.ContentType.Id);

        var blocks = (await _build.WithContentService(s => loaded.GetBlocks("blocks", s, includePendingChanges: true))).ToList();
        var block = Assert.Single(blocks);
        Assert.Equal("Draft title", block.GetValue<string>("title"));
        Assert.NotNull(block.ContentType);
        Assert.Equal(_hero.Id, block.ContentType!.Id);
    }

    [Fact]
    public async Task Page_draft_preview_gets_drafted_settings_and_nested_blocks_without_caching()
    {
        var nestedList = ContentBuilder.BlockList("items");
        nestedList.Settings = JsonSerializer.Serialize(new
        {
            Blocks = new[] { new { ElementTypeId = _hero.Id, SettingsElementTypeId = (Guid?)_heroSettings.Id } }
        });
        var sectionType = await _build.TypeAsync("previewSection", isElementType: true,
            properties: [ContentBuilder.TextBox("heading"), nestedList]);
        var pageBlocks = ContentBuilder.BlockList("blocks");
        pageBlocks.Settings = JsonSerializer.Serialize(new
        {
            Blocks = new[] { new { ElementTypeId = sectionType.Id } }
        });
        var previewPageType = await _build.TypeAsync("previewHostPage", properties: [pageBlocks]);

        var hero = await _build.NewAsync(_hero, "Hero", ("title", "Live title"));
        var settings = await _build.NewAsync(_heroSettings, "Hero settings", ("background", "dark"));
        var section = await _build.NewAsync(sectionType, "Section", ("heading", "Live section"),
            ("items", new BlockListValue([new BlockListEntry(hero.Id, settings.Id)]).ToJson()));
        var page = await _build.NewAsync(previewPageType, "Home",
            ("blocks", new BlockListValue([new BlockListEntry(section.Id)]).ToJson()));
        await _build.SaveTreeOkAsync(page, section, hero, settings);

        // Save first pending draft ("Save only") changing nested block and its settings row
        var draftedHero = await _build.LoadAsync(hero.Id);
        ContentBuilder.SetValue(draftedHero, "title", "Draft title 1");
        var draftedSettings = await _build.LoadAsync(settings.Id);
        ContentBuilder.SetValue(draftedSettings, "background", "light");
        Assert.True((await _build.SaveTreeAsync(await _build.LoadAsync(page.Id), [draftedHero, draftedSettings],
            draftOnly: true)).Success);

        var previewPage = await _build.LoadAsync(page.Id);
        previewPage.IsPreview = true;
        var previewSection = Assert.Single(await _build.WithContentService(s => previewPage.GetBlockItems("blocks", s))).Block;
        Assert.True(previewSection.IsPreview);
        var previewNested = Assert.Single(await _build.WithContentService(s => previewSection.GetBlockItems("items", s)));
        Assert.True(previewNested.Block.IsPreview);
        Assert.Equal("Draft title 1", previewNested.Block.GetValue<string>("title"));
        Assert.NotNull(previewNested.Settings);
        Assert.True(previewNested.Settings.IsPreview);
        Assert.Equal("light", previewNested.Settings.GetValue<string>("background"));

        // Save second pending draft: preview must not serve stale cached draft values, while live keeps live values
        var draftedSettings2 = await _build.LoadAsync(settings.Id);
        ContentBuilder.SetValue(draftedSettings2, "background", "accent");
        Assert.True((await _build.SaveTreeAsync(await _build.LoadAsync(page.Id), [draftedSettings2],
            draftOnly: true)).Success);

        var previewNested2 = Assert.Single(await _build.WithContentService(s => previewSection.GetBlockItems("items", s)));
        Assert.Equal("accent", previewNested2.Settings!.GetValue<string>("background"));

        var livePage = await _build.LoadAsync(page.Id);
        var liveSection = Assert.Single(await _build.WithContentService(s => livePage.GetBlockItems("blocks", s))).Block;
        var liveNested = Assert.Single(await _build.WithContentService(s => liveSection.GetBlockItems("items", s)));
        Assert.Equal("Live title", liveNested.Block.GetValue<string>("title"));
        Assert.Equal("dark", liveNested.Settings!.GetValue<string>("background"));
    }

    [Fact]
    public async Task Missing_or_soft_deleted_settings_row_returns_null_settings()
    {
        var heroMissing = await _build.NewAsync(_hero, "Hero missing", ("title", "A"));
        var heroDeleted = await _build.NewAsync(_hero, "Hero deleted", ("title", "B"));
        var deletedSettings = await _build.NewAsync(_heroSettings, "Deleted settings", ("background", "dark"));
        var page = await _build.NewAsync(_page, "Home", ("blocks", new BlockListValue([
            new BlockListEntry(heroMissing.Id, Guid.NewGuid()),
            new BlockListEntry(heroDeleted.Id, deletedSettings.Id)
        ]).ToJson()));
        await _build.SaveTreeOkAsync(page, heroMissing, heroDeleted, deletedSettings);

        // Soft-delete the settings row directly in storage
        using (var scope = _site.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
            var row = await db.Contents.AsTracking().SingleAsync(x => x.Id == deletedSettings.Id,
                TestContext.Current.CancellationToken);
            row.Deleted = true;
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var loaded = await _build.LoadAsync(page.Id);
        loaded.IsPreview = true; // bypass cache after direct DB update
        var items = await _build.WithContentService(s => loaded.GetBlockItems("blocks", s));

        Assert.Equal([heroMissing.Id, heroDeleted.Id], items.Select(i => i.Block.Id));
        Assert.All(items, i => Assert.Null(i.Settings));
    }
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class BlockItemsTestsOnPostgreSql : BlockItemsTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class BlockItemsTestsOnSqlServer : BlockItemsTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
