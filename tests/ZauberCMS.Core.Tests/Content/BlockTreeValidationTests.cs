using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Validation;
using ZauberCMS.Core.Shared.Validation.Interfaces;
using ZauberCMS.Core.Shared.Validation.Models;
using ZauberCMS.Core.Tests.Infrastructure;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// The whole tree of a page's blocks checked on the server when it is saved (UI redesign R4.18, Lee's B5, L-13): with
/// <see cref="SaveContentParameters.ValidateBlocks"/> every block the page's values reach, opened in the editor or not,
/// and each block's settings row, is checked by the discovered validators as its panel checks it, each problem keyed to
/// the block and its field (a settings row's to its block); a block the values no longer reach is not; code that saves without asking is not checked
/// (updates are safe); <see cref="SaveContentParameters.CheckBlocksOnly"/> answers without storing anything; publish
/// with descendants checks them too. A page "Visiting" holds a Section, whose FAQ holds a Link at level 3 whose Title is
/// required.
/// </summary>
public class BlockTreeValidationTests : IAsyncLifetime
{
    /// <summary>Overridden by the PostgreSQL and SQL Server copies of this class at the end of the file.</summary>
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private TestSite _site = null!;
    private ContentBuilder _build = null!;
    private ContentType _link = null!;
    private ContentType _linkSettings = null!;
    private ContentType _faq = null!;
    private ContentType _section = null!;
    private ContentType _page = null!;

    public async ValueTask InitializeAsync()
    {
        _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);
        _build = new ContentBuilder(_site);
        var title = ContentBuilder.TextBox("title");
        title.IsRequired = true;
        _link = await _build.TypeAsync("link", isElementType: true, properties: [title]);
        var style = ContentBuilder.TextBox("style");
        style.IsRequired = true;
        _linkSettings = await _build.TypeAsync("linkSettings", isElementType: true, properties: [style]);
        var links = ContentBuilder.BlockList("links");
        links.Settings = JsonSerializer.Serialize(new
        {
            Blocks = new[] { new { ElementTypeId = _link.Id, SettingsElementTypeId = (Guid?)_linkSettings.Id } }
        });
        _faq = await _build.TypeAsync("faq", isElementType: true, properties: [ContentBuilder.TextBox("question"), links]);
        _section = await _build.TypeAsync("section", isElementType: true,
            properties: [ContentBuilder.TextBox("heading"), ContentBuilder.BlockList("questions")]);
        _page = await _build.TypeAsync("visitingPage",
            properties: [ContentBuilder.TextBox("heading"), ContentBuilder.BlockList("blocks")]);
    }

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task Invalid_level3_block_fails_page_publish()
    {
        // Saved by code, which is not checked (an import, a starter kit): the Link's required Title is empty
        var tree = await TreeAsync(linkTitle: "");
        await _build.SaveTreeOkAsync(tree.Page, tree.Blocks);
        var versions = await VersionCountAsync(tree.Page.Id);

        // Published from the admin, with the check: refused, the problem keyed to the level-3 block and its field
        var page = await _build.LoadAsync(tree.Page.Id);
        ContentBuilder.SetValue(page, "heading", "Changed");
        var result = await SaveAsync(page, [], validateBlocks: true);

        Assert.False(result.Success);
        var problem = Assert.Single(result.Messages, m => m.MessageType == ResultMessageType.Error);
        Assert.Equal(ValidationFields.BlockPropertyValue(tree.Link.Id, TitleOf(_link)), problem.Field);
        Assert.Equal("title is required", problem.Message);

        // Nothing stored: the page's value, its version and its block as they were
        Assert.Equal("Visiting", (await _build.LoadAsync(tree.Page.Id)).GetValue<string>("heading"));
        Assert.Equal(versions, await VersionCountAsync(tree.Page.Id));

        // Without the check (a site's own code) it saves as before
        var plain = await SaveAsync(await _build.LoadAsync(tree.Page.Id), [], validateBlocks: false);
        Assert.True(plain.Success, TestSite.Describe(plain.Messages));

        // The block's Title filled in a block the editor sends: it publishes
        var reloaded = await _build.LoadAsync(tree.Page.Id);
        var link = await _build.LoadAsync(tree.Link.Id);
        ContentBuilder.SetValue(link, "title", "Getting here");
        var fixedResult = await SaveAsync(reloaded, [link], validateBlocks: true);
        Assert.True(fixedResult.Success, TestSite.Describe(fixedResult.Messages));
        Assert.Equal("Getting here", (await _build.LoadAsync(tree.Link.Id)).GetValue<string>("title"));
    }

    [Fact]
    public async Task A_removed_block_and_a_drafts_values_are_what_count()
    {
        var tree = await TreeAsync(linkTitle: "");
        await _build.SaveTreeOkAsync(tree.Page, tree.Blocks);

        // The FAQ sent without its Link: the invalid block is no longer reached, so it does not refuse the save
        var faq = await _build.LoadAsync(tree.Faq.Id);
        ContentBuilder.SetValue(faq, "links", "[]");
        var page = await _build.LoadAsync(tree.Page.Id);
        var result = await SaveAsync(page, [faq], validateBlocks: true);
        Assert.True(result.Success, TestSite.Describe(result.Messages));
        Assert.False(await _build.ExistsAsync(tree.Link.Id));

        // A required value a stored draft empties counts: "Save only" checks the values it saves
        var second = await TreeAsync(linkTitle: "Getting here");
        await _build.SaveTreeOkAsync(second.Page, second.Blocks);
        var link = await _build.LoadAsync(second.Link.Id);
        ContentBuilder.SetValue(link, "title", "");
        var storedPage = await _build.LoadAsync(second.Page.Id);
        var draft = await _build.WithContentService(s => s.SaveContentAsync(new SaveContentParameters
        {
            Content = storedPage, Blocks = [link], SaveUnpublishedOnly = true
        }, Ct));
        Assert.True(draft.Success, TestSite.Describe(draft.Messages));
        var publish = await SaveAsync(await _build.LoadAsync(second.Page.Id), [], validateBlocks: true);
        Assert.False(publish.Success);
        Assert.Equal(ValidationFields.BlockPropertyValue(second.Link.Id, TitleOf(_link)),
            Assert.Single(publish.Messages, m => m.MessageType == ResultMessageType.Error).Field);
    }

    [Fact]
    public async Task A_settings_rows_problem_is_keyed_to_its_block()
    {
        var tree = await TreeAsync(linkTitle: "Getting here", settingsStyle: "");
        await _build.SaveTreeOkAsync(tree.Page, tree.Blocks);

        var result = await SaveAsync(await _build.LoadAsync(tree.Page.Id), [], validateBlocks: true);

        Assert.False(result.Success);
        var problem = Assert.Single(result.Messages, m => m.MessageType == ResultMessageType.Error);
        var stylePropertyId = _linkSettings.ContentProperties.Single(p => p.Alias == "style").Id;
        // Under its block's settings key, so shared properties between block and settings never collide (ZA-1364)
        Assert.Equal(ValidationFields.BlockSettingsPropertyValue(tree.Link.Id, stylePropertyId), problem.Field);
        Assert.Equal("style is required", problem.Message);
        Assert.True(ValidationFields.TryParseBlockPropertyValue(problem.Field, out var parsedBlockId, out var parsedPropId,
            out var inSettings));
        Assert.Equal((tree.Link.Id, stylePropertyId, true), (parsedBlockId, parsedPropId, inSettings));
        Assert.True(ValidationFields.TryParseBlockPropertyValue(problem.Field, out var compatBlockId, out var compatPropId));
        Assert.Equal((tree.Link.Id, stylePropertyId), (compatBlockId, compatPropId));
    }

    [Fact]
    public async Task Shared_composition_property_between_block_and_settings_produces_distinct_keys()
    {
        var anchor = ContentBuilder.TextBox("anchor");
        anchor.IsRequired = true;
        var sharedComp = await _build.TypeAsync("sharedAnchorComp", isComposition: true, properties: [anchor]);
        var sharedBlock = await _build.TypeAsync("sharedBlock", isElementType: true, compositions: [sharedComp]);
        var sharedSettings = await _build.TypeAsync("sharedSettings", isElementType: true, compositions: [sharedComp]);
        var blocksProp = ContentBuilder.BlockList("blocks");
        blocksProp.Settings = JsonSerializer.Serialize(new
        {
            Blocks = new[] { new { ElementTypeId = sharedBlock.Id, SettingsElementTypeId = (Guid?)sharedSettings.Id } }
        });
        var hostPageType = await _build.TypeAsync("sharedHostPage", properties: [blocksProp]);

        var block = await _build.NewAsync(sharedBlock, "Shared block", ("anchor", ""));
        var settings = await _build.NewAsync(sharedSettings, "Shared settings", ("anchor", ""));
        var page = await _build.NewAsync(hostPageType, "Host",
            ("blocks", new BlockListValue([new BlockListEntry(block.Id, settings.Id)]).ToJson()));

        var result = await SaveAsync(page, [block, settings], validateBlocks: true, checkOnly: true);

        Assert.False(result.Success);
        var anchorId = sharedComp.ContentProperties.Single(p => p.Alias == "anchor").Id;
        var errors = result.Messages.Where(m => m.MessageType == ResultMessageType.Error).ToList();
        Assert.Equal(2, errors.Count);
        Assert.Contains(errors, m => m.Field == ValidationFields.BlockPropertyValue(block.Id, anchorId));
        Assert.Contains(errors, m => m.Field == ValidationFields.BlockSettingsPropertyValue(block.Id, anchorId));
    }

    [Fact]
    public async Task Composition_required_property_on_element_type_is_validated()
    {
        var summary = ContentBuilder.TextBox("summary");
        summary.IsRequired = true;
        var comp = await _build.TypeAsync("blockSummaryComp", isComposition: true, properties: [summary]);
        var blockType = await _build.TypeAsync("blockWithComp", isElementType: true, compositions: [comp]);
        var pageType = await _build.TypeAsync("blockWithCompPage",
            properties: [ContentBuilder.BlockList("blocks", blockType.Id)]);

        var block = await _build.NewAsync(blockType, "Block", ("summary", ""));
        var page = await _build.NewAsync(pageType, "Page", ("blocks", ContentBuilder.Ids(block)));

        var result = await SaveAsync(page, [block], validateBlocks: true, checkOnly: true);

        Assert.False(result.Success);
        var problem = Assert.Single(result.Messages, m => m.MessageType == ResultMessageType.Error);
        var summaryId = comp.ContentProperties.Single(p => p.Alias == "summary").Id;
        Assert.Equal(ValidationFields.BlockPropertyValue(block.Id, summaryId), problem.Field);
        Assert.Equal("summary is required", problem.Message);
    }

    [Fact]
    public async Task Custom_validator_field_and_block_level_errors_are_keyed_to_block_and_settings()
    {
        var blockType = await _build.TypeAsync(CustomBlockTreeValidator.BlockAlias, isElementType: true,
            properties: [ContentBuilder.TextBox("code")]);
        var settingsType = await _build.TypeAsync(CustomBlockTreeValidator.SettingsAlias, isElementType: true,
            properties: [ContentBuilder.TextBox("tone")]);
        var blocksProp = ContentBuilder.BlockList("blocks");
        blocksProp.Settings = JsonSerializer.Serialize(new
        {
            Blocks = new[] { new { ElementTypeId = blockType.Id, SettingsElementTypeId = (Guid?)settingsType.Id } }
        });
        var pageType = await _build.TypeAsync("customValidatorPage", properties: [blocksProp]);

        var block = await _build.NewAsync(blockType, "Custom block", ("code", "bad"));
        var settings = await _build.NewAsync(settingsType, "Custom settings", ("tone", "bad"));
        var page = await _build.NewAsync(pageType, "Page",
            ("blocks", new BlockListValue([new BlockListEntry(block.Id, settings.Id)]).ToJson()));

        var result = await SaveAsync(page, [block, settings], validateBlocks: true, checkOnly: true);

        Assert.False(result.Success);
        var errors = result.Messages.Where(m => m.MessageType == ResultMessageType.Error).ToList();
        var codeId = blockType.ContentProperties.Single(p => p.Alias == "code").Id;
        var toneId = settingsType.ContentProperties.Single(p => p.Alias == "tone").Id;
        Assert.Contains(errors, m =>
            m.Field == ValidationFields.BlockPropertyValue(block.Id, codeId) &&
            m.Message == CustomBlockTreeValidator.FieldError);
        Assert.Contains(errors, m =>
            m.Field == ValidationFields.BlockPropertyValue(block.Id, Guid.Empty) &&
            m.Message == CustomBlockTreeValidator.WholeError);
        Assert.Contains(errors, m =>
            m.Field == ValidationFields.BlockSettingsPropertyValue(block.Id, toneId) &&
            m.Message == CustomBlockTreeValidator.FieldError);
        Assert.Contains(errors, m =>
            m.Field == ValidationFields.BlockSettingsPropertyValue(block.Id, Guid.Empty) &&
            m.Message == CustomBlockTreeValidator.WholeError);
    }

    [Fact]
    public async Task Check_only_answers_and_stores_nothing()
    {
        // A new page: checked, it answers as a save would, and nothing is written
        var invalid = await TreeAsync(linkTitle: "");
        var check = await SaveAsync(invalid.Page, invalid.Blocks, validateBlocks: true, checkOnly: true);
        Assert.False(check.Success);
        Assert.Equal(ValidationFields.BlockPropertyValue(invalid.Link.Id, TitleOf(_link)),
            Assert.Single(check.Messages, m => m.MessageType == ResultMessageType.Error).Field);

        var valid = await TreeAsync(linkTitle: "Getting here");
        var passed = await SaveAsync(valid.Page, valid.Blocks, validateBlocks: true, checkOnly: true);
        Assert.True(passed.Success, TestSite.Describe(passed.Messages));
        Assert.False(await _build.ExistsAsync(valid.Page.Id));
        Assert.False(await _build.ExistsAsync(valid.Link.Id));
        Assert.Equal(0, await VersionCountAsync(valid.Page.Id));

        // The lists' own rules answer with it (R4.7), so one answer has every problem of the blocks
        var stored = await _build.StoredTypeAsync(_section.Id);
        stored.ContentProperties.Single(p => p.Alias == "questions").Settings =
            JsonSerializer.Serialize(new { MinBlocks = 2 });
        Assert.True((await _build.SaveTypeAsync(stored)).Success);
        var both = await TreeAsync(linkTitle: "");
        var answer = await SaveAsync(both.Page, both.Blocks, validateBlocks: true, checkOnly: true);
        Assert.Equal(2, answer.Messages.Count(m => m.MessageType == ResultMessageType.Error));
        Assert.Contains(answer.Messages, m => m.Field == ValidationFields.BlockPropertyValue(both.Section.Id,
            stored.ContentProperties.Single(p => p.Alias == "questions").Id));

        // A save that leaves values and blocks alone has none to check
        var moved = await _build.WithContentService(s => s.SaveContentAsync(new SaveContentParameters
        {
            Content = both.Page, ExcludePropertyData = true, CheckBlocksOnly = true
        }, Ct));
        Assert.True(moved.Success);
        Assert.False(await _build.ExistsAsync(both.Page.Id));
    }

    [Fact]
    public async Task Publish_with_descendants_leaves_out_a_page_with_an_invalid_block()
    {
        var tree = await TreeAsync(linkTitle: "");
        tree.Page.Published = false;
        await _build.SaveTreeOkAsync(tree.Page, tree.Blocks);

        using var scope = _site.CreateScope();
        var result = await scope.ServiceProvider.GetRequiredService<IContentPublishingService>()
            .PublishContentWithDescendantsAsync(new PublishContentWithDescendantsParameters { ContentId = tree.Page.Id }, Ct);

        Assert.False(result.Success);
        var page = Assert.Single(result.Entity!.NotPublished);
        Assert.Equal("Blocks on this page have problems: open the page to fix them.", page.Reason);
        Assert.False((await _build.LoadAsync(tree.Page.Id)).Published);
    }

    // ---- helpers ----

    private sealed record Tree(ContentItem Page, ContentItem Section, ContentItem Faq, ContentItem Link,
        ContentItem? Settings, ContentItem[] Blocks);

    // Visiting › Before you visit (Section) › Is it step-free? (FAQ) › Getting here (Link, level 3), with the Link's
    // settings row when a style is given
    private async Task<Tree> TreeAsync(string linkTitle, string? settingsStyle = null)
    {
        var link = await _build.NewAsync(_link, "Getting here", ("title", linkTitle));
        var settings = settingsStyle == null ? null : await _build.NewAsync(_linkSettings, "Settings", ("style", settingsStyle));
        var links = settings == null
            ? ContentBuilder.Ids(link)
            : JsonSerializer.Serialize(new[] { new { contentId = link.Id, settingsId = settings.Id } });
        var faq = await _build.NewAsync(_faq, "Is it step-free?", ("question", "Is it step-free?"), ("links", links));
        var section = await _build.NewAsync(_section, "Before you visit", ("heading", "Before you visit"),
            ("questions", ContentBuilder.Ids(faq)));
        var page = await _build.NewAsync(_page, "Visiting", ("heading", "Visiting"), ("blocks", ContentBuilder.Ids(section)));
        ContentItem[] blocks = settings == null ? [section, faq, link] : [section, faq, link, settings];
        return new Tree(page, section, faq, link, settings, blocks);
    }

    private Task<HandlerResult<ContentItem>> SaveAsync(ContentItem page, IEnumerable<ContentItem> blocks,
        bool validateBlocks, bool checkOnly = false) =>
        _build.WithContentService(s => s.SaveContentAsync(new SaveContentParameters
        {
            Content = page, Blocks = [.. blocks], ValidateBlocks = validateBlocks, CheckBlocksOnly = checkOnly
        }, Ct));

    private static Guid TitleOf(ContentType type) => type.ContentProperties.Single(p => p.Alias == "title").Id;

    private Task<int> VersionCountAsync(Guid id) =>
        _site.QueryDatabaseAsync(db => db.ContentVersions.AsNoTracking().CountAsync(v => v.ContentId == id, Ct));
}

/// <summary>A custom <see cref="IValidate{T}"/> scoped by alias to verify field and block-level errors in <see cref="BlockTreeValidationTests"/>.</summary>
public class CustomBlockTreeValidator : IValidate<ContentItem>
{
    public const string BlockAlias = "customValidatedBlock";
    public const string SettingsAlias = "customValidatedSettings";
    public const string FieldError = "Custom field error";
    public const string WholeError = "Custom whole-item error";

    public Task<ValidateResult> Validate(ContentItem item)
    {
        var result = new ValidateResult();
        if (item.ContentTypeAlias is not (BlockAlias or SettingsAlias))
        {
            return Task.FromResult(result);
        }

        var prop = item.PropertyData.FirstOrDefault();
        if (prop is { Value: "bad" })
        {
            result.AddFieldError(ValidationFields.PropertyValue(prop.ContentTypePropertyId), FieldError);
            result.ErrorMessages.Add(WholeError);
        }

        return Task.FromResult(result);
    }
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class BlockTreeValidationTestsOnPostgreSql : BlockTreeValidationTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class BlockTreeValidationTestsOnSqlServer : BlockTreeValidationTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
