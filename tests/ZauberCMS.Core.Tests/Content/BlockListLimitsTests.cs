using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Validation;
using ZauberCMS.Core.Tests.Infrastructure;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// A Block List's minimum, maximum and allowed types, enforced when a page is saved (UI redesign R4.7, Lee's B4): a
/// save that changes a list that breaks them is refused under the list (the page's own, or one inside a block); a
/// list the save leaves as it was gives a warning, so a page made before its rules can still be saved.
/// </summary>
public class BlockListLimitsTests : IAsyncLifetime
{
    /// <summary>Overridden by the PostgreSQL and SQL Server copies of this class at the end of the file.</summary>
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private TestSite _site = null!;
    private ContentBuilder _build = null!;
    private ContentType _text = null!;
    private ContentType _quote = null!;

    public async ValueTask InitializeAsync()
    {
        _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);
        _build = new ContentBuilder(_site);
        _text = await _build.TypeAsync("text", isElementType: true, properties: [ContentBuilder.TextBox("body")]);
        _quote = await _build.TypeAsync("quote", isElementType: true, properties: [ContentBuilder.TextBox("body")]);
    }

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task Over_max_refused_with_field()
    {
        var page = await PageTypeAsync(Rules(max: 2));
        var blocks = await TextsAsync(3);
        var item = await _build.NewAsync(page, "Home", ("blocks", ContentBuilder.Ids(blocks)));

        var result = await _build.SaveTreeAsync(item, blocks);

        Assert.False(result.Success);
        var message = Assert.Single(result.Messages, m => m.MessageType == ResultMessageType.Error);
        Assert.Equal(ValidationFields.PropertyValue(ListProperty(page).Id), message.Field);
        Assert.Equal("This list holds at most 2 blocks. Remove 1.", message.Message);
        Assert.False(await _build.ExistsAsync(item.Id));

        // At the maximum it saves
        var two = await TextsAsync(2);
        await _build.SaveTreeOkAsync(await _build.NewAsync(page, "Two", ("blocks", ContentBuilder.Ids(two))), two);
    }

    [Fact]
    public async Task Nested_under_min_refused_with_block_field()
    {
        var children = ContentBuilder.BlockList("children");
        children.Settings = Rules(min: 2);
        var container = await _build.TypeAsync("container", isElementType: true, properties: [children]);
        var page = await PageTypeAsync(null);
        var child = (await TextsAsync(1)).Single();
        var block = await _build.NewAsync(container, "Our services", ("children", ContentBuilder.Ids(child)));
        var item = await _build.NewAsync(page, "Home", ("blocks", ContentBuilder.Ids(block)));

        var result = await _build.SaveTreeAsync(item, [block, child]);

        Assert.False(result.Success);
        var message = Assert.Single(result.Messages, m => m.MessageType == ResultMessageType.Error);
        var childrenProperty = container.ContentProperties.Single(p => p.Alias == "children");
        Assert.Equal(ValidationFields.BlockPropertyValue(block.Id, childrenProperty.Id), message.Field);
        Assert.Equal("This list needs at least 2 blocks. Add 1 more.", message.Message);
        Assert.True(ValidationFields.TryParseBlockPropertyValue(message.Field, out var blockId, out var propertyId));
        Assert.Equal((block.Id, childrenProperty.Id), (blockId, propertyId));
        Assert.False(await _build.ExistsAsync(block.Id));
    }

    [Fact]
    public async Task Disallowed_type_refused()
    {
        var page = await PageTypeAsync(JsonSerializer.Serialize(new
        {
            Blocks = new[] { new { ElementTypeId = _text.Id } }
        }));
        var quote = await _build.NewAsync(_quote, "Quote", ("body", "Be brief"));
        var item = await _build.NewAsync(page, "Home", ("blocks", ContentBuilder.Ids(quote)));

        var result = await _build.SaveTreeAsync(item, [quote]);

        Assert.False(result.Success);
        var message = Assert.Single(result.Messages, m => m.MessageType == ResultMessageType.Error);
        Assert.Equal(ValidationFields.PropertyValue(ListProperty(page).Id), message.Field);
        Assert.Equal("quote isn't allowed in blocks. Delete this block before you change the list.", message.Message);

        // The settings saved before Blocks (AllowedElementTypeIds) are the same rule
        var legacy = await PageTypeAsync(JsonSerializer.Serialize(new { AllowedElementTypeIds = new[] { _text.Id } }),
            "legacyPage");
        var legacyQuote = await _build.NewAsync(_quote, "Quote", ("body", "Be brief"));
        var legacyItem = await _build.NewAsync(legacy, "Legacy", ("blocks", ContentBuilder.Ids(legacyQuote)));
        Assert.False((await _build.SaveTreeAsync(legacyItem, [legacyQuote])).Success);
    }

    [Fact]
    public async Task Unchanged_legacy_list_warns()
    {
        // A page saved before its list had rules: three blocks, one of them a quote
        var page = await PageTypeAsync(null);
        var blocks = (await TextsAsync(2)).Append(await _build.NewAsync(_quote, "Quote", ("body", "q"))).ToArray();
        var item = await _build.NewAsync(page, "Home", ("blocks", ContentBuilder.Ids(blocks)), ("heading", "One"));
        await _build.SaveTreeOkAsync(item, blocks);

        // Then the list is given a maximum of 2 and text blocks only
        var stored = await _build.StoredTypeAsync(page.Id);
        stored.ContentProperties.Single(p => p.Alias == "blocks").Settings = JsonSerializer.Serialize(new
        {
            Blocks = new[] { new { ElementTypeId = _text.Id } }, MaxBlocks = 2
        });
        Assert.True((await _build.SaveTypeAsync(stored)).Success);

        // A save that leaves the list as it was saves, and warns
        var reloaded = await _build.LoadAsync(item.Id);
        ContentBuilder.SetValue(reloaded, "heading", "Two");
        var saved = await _build.SaveTreeAsync(reloaded, []);

        Assert.True(saved.Success, TestSite.Describe(saved.Messages));
        var warnings = saved.Messages.Where(m => m.MessageType == ResultMessageType.Warning).Select(m => m.Message)
            .ToList();
        Assert.Contains("blocks: This list holds at most 2 blocks. Remove 1.", warnings);
        Assert.Contains("quote isn't allowed in blocks. Delete this block before you change the list.", warnings);
        Assert.Equal("Two", (await _build.LoadAsync(item.Id)).GetValue<string>("heading"));

        // A save that changes the list (the same blocks, in another order) is refused
        var reordered = await _build.LoadAsync(item.Id);
        ContentBuilder.SetValue(reordered, "blocks", ContentBuilder.Ids(Enumerable.Reverse(blocks).ToArray()));
        var refused = await _build.SaveTreeAsync(reordered, []);
        Assert.False(refused.Success);
        Assert.Equal(2, refused.Messages.Count(m => m.MessageType == ResultMessageType.Error));

        // Once the list keeps its rules it saves
        var fixedList = await _build.LoadAsync(item.Id);
        ContentBuilder.SetValue(fixedList, "blocks", ContentBuilder.Ids(blocks[0], blocks[1]));
        var fixedResult = await _build.SaveTreeAsync(fixedList, []);
        Assert.True(fixedResult.Success, TestSite.Describe(fixedResult.Messages));
        Assert.DoesNotContain(fixedResult.Messages, m => m.MessageType == ResultMessageType.Warning);
        Assert.False(await _build.ExistsAsync(blocks[2].Id));
    }

    [Fact]
    public async Task A_new_page_with_an_empty_list_under_its_minimum_is_refused()
    {
        var page = await PageTypeAsync(Rules(min: 1));
        var item = await _build.NewAsync(page, "Home", ("blocks", ""));

        var result = await _build.SaveTreeAsync(item, []);

        Assert.False(result.Success);
        Assert.Equal("This list needs at least 1 block. Add 1 more.",
            Assert.Single(result.Messages, m => m.MessageType == ResultMessageType.Error).Message);
    }

    [Fact]
    public async Task Missing_or_malformed_block_list_property_still_enforces_minimum()
    {
        var page = await PageTypeAsync(Rules(min: 1), "absentMinPage");

        // New page with NO ContentPropertyValue row at all for 'blocks'
        var absentPage = await _build.NewAsync(page, "NoRow", ("heading", "Hi"));
        var absentResult = await _build.SaveTreeAsync(absentPage, []);
        Assert.False(absentResult.Success);
        var absentMsg = Assert.Single(absentResult.Messages, m => m.MessageType == ResultMessageType.Error);
        Assert.Equal(ValidationFields.PropertyValue(ListProperty(page).Id), absentMsg.Field);
        Assert.Equal("This list needs at least 1 block. Add 1 more.", absentMsg.Message);

        // New page with a malformed non-empty string on 'blocks'
        var malformedPage = await _build.NewAsync(page, "Malformed", ("blocks", "{}"));
        var malformedResult = await _build.SaveTreeAsync(malformedPage, []);
        Assert.False(malformedResult.Success);
        var malformedMsg = Assert.Single(malformedResult.Messages, m => m.MessageType == ResultMessageType.Error);
        Assert.Equal(ValidationFields.PropertyValue(ListProperty(page).Id), malformedMsg.Field);
        Assert.Equal("This list needs at least 1 block. Add 1 more.", malformedMsg.Message);

        // New nested block whose Block List property has MinBlocks = 1 and NO ContentPropertyValue row
        var children = ContentBuilder.BlockList("children");
        children.Settings = Rules(min: 1);
        var container = await _build.TypeAsync("absentMinContainer", isElementType: true, properties: [children]);
        var hostPageType = await PageTypeAsync(null, "absentMinHost");
        var block = await _build.NewAsync(container, "Container");
        var hostPage = await _build.NewAsync(hostPageType, "Host", ("blocks", ContentBuilder.Ids(block)));
        var nestedResult = await _build.SaveTreeAsync(hostPage, [block]);
        Assert.False(nestedResult.Success);
        var nestedMsg = Assert.Single(nestedResult.Messages, m => m.MessageType == ResultMessageType.Error);
        Assert.Equal(ValidationFields.BlockPropertyValue(block.Id, container.ContentProperties.Single(p => p.Alias == "children").Id),
            nestedMsg.Field);
        Assert.Equal("This list needs at least 1 block. Add 1 more.", nestedMsg.Message);

        // Unchanged legacy page saved before the Block List property had MinBlocks (and with no PropertyData row) still warns (RV-290)
        var legacyType = await _build.TypeAsync("legacyAbsentPage", properties: [ContentBuilder.TextBox("heading")]);
        var legacyPage = await _build.NewAsync(legacyType, "Legacy", ("heading", "Before"));
        await _build.SaveTreeOkAsync(legacyPage);

        var storedLegacy = await _build.StoredTypeAsync(legacyType.Id);
        var addedList = ContentBuilder.BlockList("blocks");
        addedList.Settings = Rules(min: 1);
        storedLegacy.ContentProperties.Add(addedList);
        Assert.True((await _build.SaveTypeAsync(storedLegacy)).Success);

        var reloaded = await _build.LoadAsync(legacyPage.Id);
        ContentBuilder.SetValue(reloaded, "heading", "After");
        var legacySave = await _build.SaveTreeAsync(reloaded, []);
        Assert.True(legacySave.Success, TestSite.Describe(legacySave.Messages));
        Assert.Contains(legacySave.Messages, m => m.MessageType == ResultMessageType.Warning &&
            m.Message == "blocks: This list needs at least 1 block. Add 1 more.");
    }

    [Fact]
    public async Task A_sort_or_move_warns_only_about_types()
    {
        var page = await PageTypeAsync(null);
        var quote = await _build.NewAsync(_quote, "Quote", ("body", "q"));
        var item = await _build.NewAsync(page, "Home", ("blocks", ContentBuilder.Ids(quote)));
        await _build.SaveTreeOkAsync(item, quote);
        var stored = await _build.StoredTypeAsync(page.Id);
        stored.ContentProperties.Single(p => p.Alias == "blocks").Settings = JsonSerializer.Serialize(new
        {
            Blocks = new[] { new { ElementTypeId = _text.Id } }, MinBlocks = 3
        });
        Assert.True((await _build.SaveTypeAsync(stored)).Success);

        var reloaded = await _build.LoadAsync(item.Id);
        reloaded.SortOrder = 5;
        var moved = await _build.WithContentService(s => s.SaveContentAsync(
            new ZauberCMS.Core.Content.Parameters.SaveContentParameters
                { Content = reloaded, ExcludePropertyData = true }, Ct));

        Assert.True(moved.Success, TestSite.Describe(moved.Messages));
        var warning = Assert.Single(moved.Messages, m => m.MessageType == ResultMessageType.Warning);
        Assert.Equal("quote isn't allowed in blocks. Delete this block before you change the list.", warning.Message);
    }

    // RV-290: a version restore puts a list back as it was saved, so a rule set since only warns
    [Fact]
    public async Task A_version_restore_of_a_list_made_before_its_rules_warns()
    {
        var page = await PageTypeAsync(null);
        var blocks = await TextsAsync(3);
        var item = await _build.NewAsync(page, "Home", ("blocks", ContentBuilder.Ids(blocks)), ("heading", "One"));
        await _build.SaveTreeOkAsync(item, blocks);
        var first = (await _build.WithVersioningService(s => s.GetContentVersionsAsync(
            new ZauberCMS.Core.Content.Parameters.QueryContentVersionsParameters { ContentId = item.Id }, Ct))).Items.Single();
        var two = await _build.LoadAsync(item.Id);
        ContentBuilder.SetValue(two, "blocks", ContentBuilder.Ids(blocks[0], blocks[1]));
        await _build.SaveTreeOkAsync(two);
        var stored = await _build.StoredTypeAsync(page.Id);
        stored.ContentProperties.Single(p => p.Alias == "blocks").Settings = Rules(max: 2);
        Assert.True((await _build.SaveTypeAsync(stored)).Success);

        var restore = await _build.WithVersioningService(s => s.PublishVersionAsync(
            new ZauberCMS.Core.Content.Parameters.PublishContentVersionParameters { VersionId = first.Id }, Ct));

        Assert.True(restore.Success, TestSite.Describe(restore.Messages));
    }

    // ---- helpers ----

    private static string Rules(int? min = null, int? max = null) =>
        JsonSerializer.Serialize(new { MinBlocks = min, MaxBlocks = max });

    private async Task<ContentType> PageTypeAsync(string? listSettings, string alias = "limitsPage")
    {
        var list = ContentBuilder.BlockList("blocks");
        list.Settings = listSettings;
        return await _build.TypeAsync(alias, properties: [list, ContentBuilder.TextBox("heading")]);
    }

    private static PropertyType ListProperty(ContentType type) => type.ContentProperties.Single(p => p.Alias == "blocks");

    private async Task<ContentItem[]> TextsAsync(int count)
    {
        var blocks = new ContentItem[count];
        for (var i = 0; i < count; i++)
        {
            blocks[i] = await _build.NewAsync(_text, "Text " + (i + 1), ("body", "Text " + (i + 1)));
        }

        return blocks;
    }
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class BlockListLimitsTestsOnPostgreSql : BlockListLimitsTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class BlockListLimitsTestsOnSqlServer : BlockListLimitsTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
