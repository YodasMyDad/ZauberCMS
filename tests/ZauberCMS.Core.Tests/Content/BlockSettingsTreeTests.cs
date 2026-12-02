using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Validation;
using ZauberCMS.Core.Tests.Infrastructure;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// A block's settings row (UI redesign R4.10b, Lee's B2): a nested <c>Content</c> row of the settings element type the
/// list gives the block's type, saved, drafted, versioned, copied, restored and deleted with its block, through the
/// pairs of the list's value (<see cref="BlockListValue"/>).
/// </summary>
public class BlockSettingsTreeTests : IAsyncLifetime
{
    /// <summary>Overridden by the PostgreSQL and SQL Server copies of this class at the end of the file.</summary>
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private TestSite _site = null!;
    private ContentBuilder _build = null!;
    private ContentType _page = null!;
    private ContentType _hero = null!;
    private ContentType _text = null!;
    private ContentType _heroSettings = null!;
    private ContentType _otherSettings = null!;

    public async ValueTask InitializeAsync()
    {
        _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);
        _build = new ContentBuilder(_site);
        _hero = await _build.TypeAsync("hero", isElementType: true, properties: [ContentBuilder.TextBox("title")]);
        _text = await _build.TypeAsync("text", isElementType: true, properties: [ContentBuilder.TextBox("body")]);
        _heroSettings = await _build.TypeAsync("heroSettings", isElementType: true,
            properties: [ContentBuilder.TextBox("background")]);
        _otherSettings = await _build.TypeAsync("otherSettings", isElementType: true,
            properties: [ContentBuilder.TextBox("background")]);
        var blocks = ContentBuilder.BlockList("blocks");
        blocks.Settings = JsonSerializer.Serialize(new
        {
            Blocks = new object[]
            {
                new { ElementTypeId = _hero.Id, SettingsElementTypeId = _heroSettings.Id },
                new { ElementTypeId = _text.Id, SettingsElementTypeId = (Guid?)null }
            }
        });
        _page = await _build.TypeAsync("settingsPage", properties: [blocks, ContentBuilder.TextBox("heading")]);
    }

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task Save_publish_reload()
    {
        var (page, hero, settings) = await CreatePageAsync("dark");

        var rows = await RowsAsync(hero.Id, settings.Id);
        Assert.All(rows.Values, r => Assert.True(r.IsNestedContent));
        Assert.All(rows.Values, r => Assert.Equal(page.Id, r.RelatedContentId));
        Assert.Equal(_heroSettings.Id, rows[settings.Id].ContentTypeId);
        Assert.Equal("dark", await StoredValueAsync(settings.Id, "background"));
        // The list holds the pair; a settings row is never checked against the allowed block types (heroSettings
        // is not one of them)
        Assert.Equal([new BlockListEntry(hero.Id, settings.Id)],
            BlockListValue.Parse(await StoredValueAsync(page.Id, "blocks")).Entries);

        // The front end's blocks are the blocks only, never their settings rows
        var reloaded = await _build.LoadAsync(page.Id);
        var blocks = await _build.WithContentService(s => reloaded.GetBlocks("blocks", s));
        Assert.Equal([hero.Id], blocks.Select(b => b.Id));

        // A save of the page that does not touch the block keeps both rows
        ContentBuilder.SetValue(reloaded, "heading", "Changed");
        await _build.SaveTreeOkAsync(reloaded);
        Assert.Equal(2, (await RowsAsync(hero.Id, settings.Id)).Count);
    }

    [Fact]
    public async Task Save_only_drafts_settings()
    {
        var (page, _, settings) = await CreatePageAsync("dark");

        var edited = await _build.LoadAsync(settings.Id);
        ContentBuilder.SetValue(edited, "background", "light");
        var saved = await _build.SaveTreeAsync(await _build.LoadAsync(page.Id), [edited], draftOnly: true);

        Assert.True(saved.Success, TestSite.Describe(saved.Messages));
        // The live settings stay until the page is published; the edit is the settings row's draft
        Assert.Equal("dark", await StoredValueAsync(settings.Id, "background"));
        Assert.NotNull((await RowsAsync(settings.Id))[settings.Id].UnpublishedContentId);

        await _site.PublishSavedAsync(page.Id);
        Assert.Equal("light", await StoredValueAsync(settings.Id, "background"));
        Assert.Null((await RowsAsync(settings.Id))[settings.Id].UnpublishedContentId);
    }

    [Fact]
    public async Task Remove_block_deletes_settings()
    {
        var (page, hero, settings) = await CreatePageAsync("dark");

        var reloaded = await _build.LoadAsync(page.Id);
        ContentBuilder.SetValue(reloaded, "blocks", "[]");
        await _build.SaveTreeOkAsync(reloaded);

        Assert.Empty(await RowsAsync(hero.Id, settings.Id));
        Assert.Empty(await _build.StoredValuesAsync(settings.Id));
    }

    [Fact]
    public async Task Copy_clones_settings_new_ids()
    {
        var (page, hero, settings) = await CreatePageAsync("dark");

        var copy = await _build.WithContentService(s => s.CopyContentAsync(
            new CopyContentParameters { ContentToCopy = page.Id }, Ct));

        Assert.True(copy.Success, TestSite.Describe(copy.Messages));
        var entry = Assert.Single(BlockListValue.Parse(await StoredValueAsync(copy.Entity!.Id, "blocks")).Entries);
        Assert.NotEqual(hero.Id, entry.ContentId);
        Assert.NotNull(entry.SettingsId);
        Assert.NotEqual(settings.Id, entry.SettingsId);
        var copiedSettings = (await RowsAsync(entry.SettingsId!.Value))[entry.SettingsId.Value];
        Assert.Equal(copy.Entity.Id, copiedSettings.RelatedContentId);
        Assert.Equal(_heroSettings.Id, copiedSettings.ContentTypeId);
        Assert.Equal("dark", await StoredValueAsync(copiedSettings.Id, "background"));
        // The original keeps its own
        Assert.Equal("dark", await StoredValueAsync(settings.Id, "background"));
    }

    [Fact]
    public async Task Restore_version_restores_settings()
    {
        var (page, _, settings) = await CreatePageAsync("dark");
        var first = Assert.Single(await VersionsAsync(page.Id));
        Assert.Contains(first.BlockListSnapshots, s => s.ContentId == settings.Id);

        var edited = await _build.LoadAsync(settings.Id);
        ContentBuilder.SetValue(edited, "background", "light");
        await _build.SaveTreeOkAsync(await _build.LoadAsync(page.Id), edited);
        Assert.Equal("light", await StoredValueAsync(settings.Id, "background"));

        var restore = await _build.WithVersioningService(s => s.PublishVersionAsync(
            new PublishContentVersionParameters { VersionId = first.Id }, Ct));

        Assert.True(restore.Success, TestSite.Describe(restore.Messages));
        await _site.PublishSavedAsync(page.Id);
        Assert.Equal("dark", await StoredValueAsync(settings.Id, "background"));
    }

    [Fact]
    public async Task Restore_unpublished_page_with_deleted_block_type_omits_settings_and_nested_children()
    {
        var childList = ContentBuilder.BlockList("items");
        childList.Settings = JsonSerializer.Serialize(new
        {
            Blocks = new[] { new { ElementTypeId = _text.Id, SettingsElementTypeId = (Guid?)_otherSettings.Id } }
        });
        var removableHero = await _build.TypeAsync("removableHero", isElementType: true,
            properties: [ContentBuilder.TextBox("title"), childList]);
        var pageBlocks = ContentBuilder.BlockList("blocks");
        pageBlocks.Settings = JsonSerializer.Serialize(new
        {
            Blocks = new[] { new { ElementTypeId = removableHero.Id, SettingsElementTypeId = (Guid?)_heroSettings.Id } }
        });
        var hostPageType = await _build.TypeAsync("restoreUnpubPage", properties: [pageBlocks]);

        var child = await _build.NewAsync(_text, "Child", ("body", "Nested"));
        var childSettings = await _build.NewAsync(_otherSettings, "Child settings", ("background", "blue"));
        var hero = await _build.NewAsync(removableHero, "Hero", ("title", "Welcome"),
            ("items", new BlockListValue([new BlockListEntry(child.Id, childSettings.Id)]).ToJson()));
        var heroSettings = await _build.NewAsync(_heroSettings, "Hero settings", ("background", "dark"));
        var page = await _build.NewAsync(hostPageType, "Draft page",
            ("blocks", new BlockListValue([new BlockListEntry(hero.Id, heroSettings.Id)]).ToJson()));
        page.Published = false;
        await _build.SaveTreeOkAsync(page, hero, heroSettings, child, childSettings);

        var v1 = Assert.Single(await VersionsAsync(page.Id));

        // Remove the block so removableHero is no longer in use and can be deleted
        var cleared = await _build.LoadAsync(page.Id);
        ContentBuilder.SetValue(cleared, "blocks", "[]");
        await _build.SaveTreeOkAsync(cleared);
        Assert.True((await _build.DeleteTypeAsync(removableHero.Id)).Success);

        // Restore V1 of the unpublished page: Hero is omitted because its type is gone, and its settings row plus
        // nested child (and child's settings row) must also be omitted with zero orphans left in ZauberContents
        var restore = await _build.WithVersioningService(s => s.PublishVersionAsync(
            new PublishContentVersionParameters { VersionId = v1.Id }, Ct));

        Assert.True(restore.Success, TestSite.Describe(restore.Messages));
        Assert.Empty(await RowsAsync(hero.Id, heroSettings.Id, child.Id, childSettings.Id));
        Assert.Equal("[]", await StoredValueAsync(page.Id, "blocks"));
    }

    [Fact]
    public async Task Permanent_delete_removes_settings()
    {
        var (page, hero, settings) = await CreatePageAsync("dark");

        var deleted = await _build.WithContentService(s => s.DeleteContentAsync(
            new DeleteContentParameters { ContentId = page.Id, MoveToRecycleBin = false }, Ct));

        Assert.True(deleted.Success, TestSite.Describe(deleted.Messages));
        Assert.Empty(await RowsAsync(page.Id, hero.Id, settings.Id));
    }

    [Fact]
    public async Task Wrong_settings_type_refused()
    {
        var blocksProperty = _page.ContentProperties.Single(p => p.Alias == "blocks");

        // Settings of another element type than the list gives Hero
        var hero = await _build.NewAsync(_hero, "Hero", ("title", "Welcome"));
        var wrong = await _build.NewAsync(_otherSettings, "Settings", ("background", "dark"));
        var page = await NewPageAsync(new BlockListEntry(hero.Id, wrong.Id));
        var result = await _build.SaveTreeAsync(page, [hero, wrong]);

        Assert.False(result.Success);
        var message = Assert.Single(result.Messages, m => m.MessageType == ResultMessageType.Error);
        Assert.Equal(ValidationFields.PropertyValue(blocksProperty.Id), message.Field);
        Assert.Contains("hero", message.Message);
        Assert.False(await _build.ExistsAsync(page.Id));
        Assert.False(await _build.ExistsAsync(wrong.Id));

        // Settings on a block whose type has none in this list
        var text = await _build.NewAsync(_text, "Text", ("body", "Hello"));
        var settings = await _build.NewAsync(_heroSettings, "Settings", ("background", "dark"));
        var second = await NewPageAsync(new BlockListEntry(text.Id, settings.Id));
        var refused = await _build.SaveTreeAsync(second, [text, settings]);

        Assert.False(refused.Success);
        Assert.Contains(refused.Messages, m => m.Field == ValidationFields.PropertyValue(blocksProperty.Id));
    }

    // ---- helpers ----

    /// <summary>A published page with one Hero block whose settings row has the given background.</summary>
    private async Task<(ContentItem Page, ContentItem Hero, ContentItem Settings)> CreatePageAsync(string background)
    {
        var hero = await _build.NewAsync(_hero, "Hero", ("title", "Welcome"));
        var settings = await _build.NewAsync(_heroSettings, "Hero settings", ("background", background));
        var page = await NewPageAsync(new BlockListEntry(hero.Id, settings.Id));
        await _build.SaveTreeOkAsync(page, hero, settings);
        return (page, hero, settings);
    }

    private Task<ContentItem> NewPageAsync(params BlockListEntry[] entries) =>
        _build.NewAsync(_page, "Page " + Guid.NewGuid().ToString("N")[..6],
            ("blocks", new BlockListValue(entries).ToJson()), ("heading", "Hello"));

    private Task<Dictionary<Guid, ContentItem>> RowsAsync(params Guid[] ids) =>
        _site.QueryDatabaseAsync(db => db.Contents.AsNoTracking().Where(x => ids.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, Ct));

    private Task<string?> StoredValueAsync(Guid contentId, string alias) =>
        _site.QueryDatabaseAsync(db => db.ContentPropertyValues.AsNoTracking()
            .Where(x => x.ContentId == contentId && x.Alias == alias).Select(x => x.Value).SingleOrDefaultAsync(Ct));

    private async Task<List<ContentVersion>> VersionsAsync(Guid contentId) =>
        (await _build.WithVersioningService(s => s.GetContentVersionsAsync(
            new QueryContentVersionsParameters { ContentId = contentId }, Ct))).Items.ToList();
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class BlockSettingsTreeTestsOnPostgreSql : BlockSettingsTreeTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class BlockSettingsTreeTestsOnSqlServer : BlockSettingsTreeTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
