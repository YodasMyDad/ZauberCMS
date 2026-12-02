using Microsoft.EntityFrameworkCore;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tests.Infrastructure;
using static ZauberCMS.Core.Tests.Infrastructure.ContentBuilder;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// Restoring a version: Roadmap RB.4 (COMP-6), it brings back every value a block has, its compositions' too; and
/// R3.10 (RV-26), it saves and never publishes, as Umbraco's <c>ContentService.Rollback</c> saves: a published page
/// gets the version as its draft ("Published, with changes"). Runs on SQLite here and on PostgreSQL and SQL Server in
/// the classes at the end.
/// </summary>
public class ContentVersionRestoreTests : IAsyncLifetime
{
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private TestSite _site = null!;
    private ContentBuilder _build = null!;

    public async ValueTask InitializeAsync()
    {
        _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);
        _build = new ContentBuilder(_site);
    }

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    // A published page gets the version as its draft (RV-26), live once published; an unpublished one on its row
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Restoring_keeps_a_blocks_composition_values(bool published)
    {
        var seo = await _build.TypeAsync("seo", isComposition: true, properties: [TextBox("subtitle")]);
        var card = await _build.TypeAsync("card", isElementType: true, compositions: [seo], properties: [TextBox("title")]);
        var pageType = await _build.TypeAsync("page", properties: [BlockList("blocks")]);
        var block = await _build.NewAsync(card, "Card", ("title", "first title"), ("subtitle", "first subtitle"));
        var page = await _build.NewAsync(pageType, "Home", ("blocks", Ids(block)));
        page.Published = published;
        await _build.SaveTreeOkAsync(page, block);
        var firstVersion = (await VersionsAsync(page.Id)).MinBy(v => v.VersionNumber)!;

        var edited = await _build.LoadAsync(block.Id);
        SetValue(edited, "title", "second title");
        SetValue(edited, "subtitle", "second subtitle");
        await _build.SaveTreeOkAsync(await _build.LoadAsync(page.Id), edited);

        var restore = await _build.WithVersioningService(s => s.PublishVersionAsync(
            new PublishContentVersionParameters { VersionId = firstVersion.Id }, Ct));

        Assert.True(restore.Success, TestSite.Describe(restore.Messages));
        if (published)
        {
            await _site.PublishSavedAsync(page.Id);
        }

        var values = (await _build.StoredValuesAsync(block.Id)).ToDictionary(v => v.Alias, v => v.Value);
        Assert.Equal("first title", values["title"]);
        Assert.Equal("first subtitle", values["subtitle"]);
    }

    [Fact]
    public async Task Restore_does_not_publish()
    {
        var card = await _build.TypeAsync("card", isElementType: true, properties: [TextBox("title")]);
        var pageType = await _build.TypeAsync("page", properties: [TextBox("heading"), BlockList("blocks")]);
        var block = await _build.NewAsync(card, "Card", ("title", "first card"));
        var page = await _build.NewAsync(pageType, "Home", ("heading", "first"), ("blocks", Ids(block)));
        await _build.SaveTreeOkAsync(page, block);
        var firstVersion = (await VersionsAsync(page.Id)).MinBy(v => v.VersionNumber)!;

        var edited = await _build.LoadAsync(page.Id);
        edited.Name = "Home page";
        SetValue(edited, "heading", "second");
        var editedBlock = await _build.LoadAsync(block.Id);
        SetValue(editedBlock, "title", "second card");
        await _build.SaveTreeOkAsync(edited, editedBlock);
        var publishedVersion = (await VersionsAsync(page.Id)).Single(v => v.IsCurrentPublished);

        var restore = await RestoreAsync(firstVersion.Id);

        Assert.True(restore.Success, TestSite.Describe(restore.Messages));
        Assert.Equal(firstVersion.Id, restore.Entity!.Id);

        // The live page and its block are as they were
        var live = await _build.LoadAsync(page.Id);
        Assert.True(live.Published);
        Assert.Equal("Home page", live.Name);
        Assert.Equal("second", live.GetValue<string>("heading"));
        Assert.Equal("second card", (await _build.StoredValuesAsync(block.Id)).Single(v => v.Alias == "title").Value);

        // "Published, with changes": the version is the page's saved draft, and its block's
        var pageDraft = await DraftAsync(page.Id);
        Assert.Equal("Home", pageDraft.Name);
        Assert.Equal("first", pageDraft.PropertyData.Single(v => v.Alias == "heading").Value);
        Assert.Equal("first card", (await DraftAsync(block.Id)).PropertyData.Single(v => v.Alias == "title").Value);

        // The published version stays the current one; the restore made a draft version, and one audit row
        var versions = await VersionsAsync(page.Id);
        Assert.Equal(publishedVersion.Id, versions.Single(v => v.IsCurrentPublished).Id);
        var newest = versions.MaxBy(v => v.VersionNumber)!;
        Assert.Equal(ContentVersionStatus.Draft, newest.Status);
        Assert.Equal($"Restored from version {firstVersion.VersionNumber}", newest.Comments);
        var audit = $"test-admin Restored Home to version {firstVersion.VersionNumber}";
        Assert.Equal(1, await _site.QueryDatabaseAsync(db => db.Audits.CountAsync(a => a.Description == audit, Ct)));

        // Published, the version is live
        await _site.PublishSavedAsync(page.Id);
        live = await _build.LoadAsync(page.Id);
        Assert.Equal("Home", live.Name);
        Assert.Equal("first", live.GetValue<string>("heading"));
        Assert.Equal("first card", (await _build.StoredValuesAsync(block.Id)).Single(v => v.Alias == "title").Value);
    }

    [Fact]
    public async Task Restore_replaces_a_pending_draft()
    {
        var pageType = await _build.TypeAsync("page", properties: [TextBox("heading")]);
        var page = await _build.NewAsync(pageType, "Home", ("heading", "first"));
        await _build.SaveTreeOkAsync(page);
        var firstVersion = (await VersionsAsync(page.Id)).MinBy(v => v.VersionNumber)!;
        var draft = await _build.LoadAsync(page.Id);
        SetValue(draft, "heading", "pending");
        var drafted = await _build.SaveTreeAsync(draft, [], draftOnly: true);
        Assert.True(drafted.Success, TestSite.Describe(drafted.Messages));

        var restore = await RestoreAsync(firstVersion.Id);

        Assert.True(restore.Success, TestSite.Describe(restore.Messages));
        Assert.Equal("first", (await DraftAsync(page.Id)).PropertyData.Single(v => v.Alias == "heading").Value);
        Assert.Equal(1, await _site.QueryDatabaseAsync(db => db.UnpublishedContent.CountAsync(Ct)));
    }

    [Fact]
    public async Task Restoring_an_unpublished_page_saves_it_and_leaves_it_unpublished()
    {
        var pageType = await _build.TypeAsync("page", properties: [TextBox("heading")]);
        var page = await _build.NewAsync(pageType, "Home", ("heading", "first"));
        page.Published = false;
        await _build.SaveTreeOkAsync(page);
        var firstVersion = (await VersionsAsync(page.Id)).MinBy(v => v.VersionNumber)!;
        var edited = await _build.LoadAsync(page.Id);
        SetValue(edited, "heading", "second");
        await _build.SaveTreeOkAsync(edited);

        var restore = await RestoreAsync(firstVersion.Id);

        Assert.True(restore.Success, TestSite.Describe(restore.Messages));
        var stored = await _build.LoadAsync(page.Id);
        Assert.False(stored.Published);
        Assert.Null(stored.UnpublishedContentId);
        Assert.Equal("first", stored.GetValue<string>("heading"));
    }

    // ZA-920: the restore is a save, and every save writes a version (a published page's restore its draft version,
    // RV-141), so the newest version, the history's Current, is what the page holds
    [Fact]
    public async Task ZA920_restoring_an_unpublished_page_adds_a_draft_version()
    {
        var pageType = await _build.TypeAsync("page", properties: [TextBox("heading")]);
        var page = await _build.NewAsync(pageType, "Home", ("heading", "first"));
        page.Published = false;
        await _build.SaveTreeOkAsync(page);
        var firstVersion = (await VersionsAsync(page.Id)).MinBy(v => v.VersionNumber)!;
        var edited = await _build.LoadAsync(page.Id);
        SetValue(edited, "heading", "second");
        await _build.SaveTreeOkAsync(edited);
        var before = await VersionsAsync(page.Id);

        var restore = await RestoreAsync(firstVersion.Id);

        Assert.True(restore.Success, TestSite.Describe(restore.Messages));
        var versions = await VersionsAsync(page.Id);
        Assert.Equal(before.Count + 1, versions.Count);
        var newest = versions.MaxBy(v => v.VersionNumber)!;
        Assert.Equal(before.Max(v => v.VersionNumber) + 1, newest.VersionNumber);
        Assert.Equal(ContentVersionStatus.Draft, newest.Status);
        Assert.True(newest.IsLatestDraft);
        Assert.Single(versions, v => v.IsLatestDraft);
        Assert.Equal($"Restored from version {firstVersion.VersionNumber}", newest.Comments);
        Assert.Equal(_site.CurrentUser.Id, newest.CreatedById);
        // It holds the restored values, as the page does
        var stored = await _build.WithVersioningService(s => s.GetVersionAsync(
            new GetContentVersionParameters { VersionId = newest.Id }, Ct));
        Assert.Equal("first", stored!.PropertySnapshots.Single(p => p.Alias == "heading").Value);
        // One audit row, the restore's
        var audit = $"test-admin Restored Home to version {firstVersion.VersionNumber}";
        Assert.Equal(1, await _site.QueryDatabaseAsync(db => db.Audits.CountAsync(a => a.Description == audit, Ct)));
    }

    private Task<HandlerResult<ContentVersion>> RestoreAsync(Guid versionId) =>
        _build.WithVersioningService(s => s.PublishVersionAsync(
            new PublishContentVersionParameters { VersionId = versionId, PublishedByUserId = _site.CurrentUser.Id },
            Ct));

    /// <summary>The stored draft of <paramref name="contentId"/>'s row.</summary>
    private Task<ContentItem> DraftAsync(Guid contentId) =>
        _site.QueryDatabaseAsync(async db =>
        {
            var draftId = await db.Contents.AsNoTracking().Where(c => c.Id == contentId)
                .Select(c => c.UnpublishedContentId).SingleAsync(Ct);
            Assert.NotNull(draftId);
            return (await db.UnpublishedContent.AsNoTracking().SingleAsync(d => d.Id == draftId, Ct)).JsonContent;
        });

    private async Task<List<ContentVersion>> VersionsAsync(Guid contentId) =>
        (await _build.WithVersioningService(s => s.GetContentVersionsAsync(
            new QueryContentVersionsParameters { ContentId = contentId }, Ct))).Items.ToList();
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class ContentVersionRestoreTestsOnPostgreSql : ContentVersionRestoreTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class ContentVersionRestoreTestsOnSqlServer : ContentVersionRestoreTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
