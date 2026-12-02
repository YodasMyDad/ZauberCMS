using Microsoft.EntityFrameworkCore;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Tests.Infrastructure;
using static ZauberCMS.Core.Tests.Infrastructure.ContentBuilder;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// Roadmap R3.11 (SB9), the backend of the Info view's "Created … by": <c>Content.CreatedById</c> is the signed-in user
/// when the item is created (a copy's is whoever copies it, as Umbraco's <c>ContentService.Copy</c> sets
/// <c>CreatorId</c>), and no later save changes it. Runs on SQLite here and on PostgreSQL and SQL Server in the
/// classes at the end.
/// </summary>
public class ContentCreatedByTests : IAsyncLifetime
{
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private TestSite _site = null!;
    private ContentBuilder _build = null!;
    private ContentType _card = null!;
    private ContentType _pageType = null!;

    public async ValueTask InitializeAsync()
    {
        _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);
        _build = new ContentBuilder(_site);
        _card = await _build.TypeAsync("card", isElementType: true, properties: [TextBox("title")]);
        _pageType = await _build.TypeAsync("page", properties: [TextBox("heading"), BlockList("blocks")]);
    }

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task Creating_content_records_who_created_it()
    {
        var (page, block) = await CreatePageWithBlockAsync();

        Assert.Equal(_site.CurrentUser.Id, await StoredCreatorAsync(page.Id));
        Assert.Equal(_site.CurrentUser.Id, await StoredCreatorAsync(block.Id));
        Assert.Equal(_site.CurrentUser.Id, (await _build.LoadAsync(page.Id)).CreatedById);
    }

    [Fact]
    public async Task A_creator_the_caller_sends_is_not_stored()
    {
        var page = await _build.NewAsync(_pageType, "Home", ("heading", "first"));
        page.CreatedById = Guid.NewGuid();

        await _build.SaveTreeOkAsync(page);

        Assert.Equal(_site.CurrentUser.Id, await StoredCreatorAsync(page.Id));
    }

    [Fact]
    public async Task Saving_again_keeps_the_creator()
    {
        var (page, block) = await CreatePageWithBlockAsync();
        var editor = await _site.CreateUserAsync("editor");
        _site.SignIn(editor);

        // A save of the values, from a copy that does not carry the creator
        var edited = await _build.LoadAsync(page.Id);
        edited.CreatedById = null;
        SetValue(edited, "heading", "second");
        var editedBlock = await _build.LoadAsync(block.Id);
        editedBlock.CreatedById = editor.Id;
        SetValue(editedBlock, "title", "second");
        await _build.SaveTreeOkAsync(edited, editedBlock);
        // A save without values (sort, move, culture …)
        var moved = await _build.LoadAsync(page.Id);
        moved.CreatedById = editor.Id;
        var placed = await _build.WithContentService(s => s.SaveContentAsync(
            new SaveContentParameters { Content = moved, ExcludePropertyData = true }, Ct));
        Assert.True(placed.Success, TestSite.Describe(placed.Messages));

        var stored = await _build.LoadAsync(page.Id);
        Assert.Equal(_site.CurrentUser.Id, stored.CreatedById);
        Assert.Equal(editor.Id, stored.LastUpdatedById);
        Assert.Equal(_site.CurrentUser.Id, await StoredCreatorAsync(block.Id));
    }

    [Fact]
    public async Task Content_created_with_nobody_signed_in_has_no_creator()
    {
        _site.SignIn(null);

        var (page, block) = await CreatePageWithBlockAsync();

        Assert.Null(await StoredCreatorAsync(page.Id));
        Assert.Null(await StoredCreatorAsync(block.Id));
    }

    // A row stored before the column came has none: a later save, by whoever, does not make them its creator
    [Fact]
    public async Task An_existing_row_keeps_no_creator()
    {
        var (page, _) = await CreatePageWithBlockAsync();
        await _site.QueryDatabaseAsync(async db =>
        {
            var row = await db.Contents.SingleAsync(x => x.Id == page.Id, Ct);
            row.CreatedById = null;
            return await db.SaveChangesAsync(Ct);
        });

        var edited = await _build.LoadAsync(page.Id);
        SetValue(edited, "heading", "second");
        await _build.SaveTreeOkAsync(edited);

        Assert.Null(await StoredCreatorAsync(page.Id));
    }

    [Fact]
    public async Task A_copy_is_created_by_the_copier()
    {
        var (page, _) = await CreatePageWithBlockAsync();
        var copier = await _site.CreateUserAsync("copier");
        _site.SignIn(copier);

        var copied = await _build.WithContentService(s => s.CopyContentAsync(
            new CopyContentParameters { ContentToCopy = page.Id }, Ct));

        Assert.True(copied.Success, TestSite.Describe(copied.Messages));
        var copies = await _site.QueryDatabaseAsync(db => db.Contents.AsNoTracking()
            .Where(c => c.Id != page.Id && (c.ContentTypeId == _pageType.Id || c.ContentTypeId == _card.Id))
            .Where(c => c.Name == "Home (Copy)" || c.IsNestedContent)
            .ToListAsync(Ct));
        var copy = Assert.Single(copies, c => !c.IsNestedContent);
        var copiedBlock = Assert.Single(copies, c => c.IsNestedContent && c.RelatedContentId == copy.Id);
        Assert.Equal(copier.Id, copy.CreatedById);
        Assert.Equal(copier.Id, copiedBlock.CreatedById);
        Assert.Equal(_site.CurrentUser.Id, await StoredCreatorAsync(page.Id));
    }

    // ZA-961: a block a version restore makes again is created by whoever restores, not by the version's author, on
    // a published page's path (its draft's save) and on an unpublished page's (the row) alike
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ZA961_a_block_a_restore_makes_again_is_created_by_the_user_who_restores(bool published)
    {
        var block = await _build.NewAsync(_card, "Card", ("title", "first"));
        var page = await _build.NewAsync(_pageType, "Home", ("heading", "first"), ("blocks", Ids(block)));
        page.Published = published;
        await _build.SaveTreeOkAsync(page, block);
        var firstVersion = (await _build.WithVersioningService(s => s.GetContentVersionsAsync(
            new QueryContentVersionsParameters { ContentId = page.Id }, Ct))).Items.MinBy(v => v.VersionNumber)!;
        Assert.Equal(_site.CurrentUser.Id, firstVersion.CreatedById);
        var edited = await _build.LoadAsync(page.Id);
        SetValue(edited, "blocks", "[]");
        await _build.SaveTreeOkAsync(edited);
        // Gone, so the restore makes it again rather than updating it
        Assert.False(await _build.ExistsAsync(block.Id));

        var restorer = await _site.CreateUserAsync("restorer");
        _site.SignIn(restorer);
        var restored = await _build.WithVersioningService(s => s.PublishVersionAsync(
            new PublishContentVersionParameters { VersionId = firstVersion.Id, PublishedByUserId = restorer.Id }, Ct));
        Assert.True(restored.Success, TestSite.Describe(restored.Messages));
        if (published)
        {
            await _site.PublishSavedAsync(page.Id);
        }

        Assert.Equal(restorer.Id, await StoredCreatorAsync(block.Id));
        Assert.Equal(_site.CurrentUser.Id, await StoredCreatorAsync(page.Id));
    }

    private async Task<(ZauberCMS.Core.Content.Models.Content Page, ZauberCMS.Core.Content.Models.Content Block)>
        CreatePageWithBlockAsync()
    {
        var block = await _build.NewAsync(_card, "Card", ("title", "first"));
        var page = await _build.NewAsync(_pageType, "Home", ("heading", "first"), ("blocks", Ids(block)));
        await _build.SaveTreeOkAsync(page, block);
        return (page, block);
    }

    private Task<Guid?> StoredCreatorAsync(Guid id) =>
        _site.QueryDatabaseAsync(db => db.Contents.AsNoTracking().Where(x => x.Id == id)
            .Select(x => x.CreatedById).SingleAsync(Ct));
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class ContentCreatedByTestsOnPostgreSql : ContentCreatedByTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class ContentCreatedByTestsOnSqlServer : ContentCreatedByTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
