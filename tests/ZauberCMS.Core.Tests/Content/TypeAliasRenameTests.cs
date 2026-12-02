using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Content.Services;
using ZauberCMS.Core.Tests.Infrastructure;
using static ZauberCMS.Core.Tests.Infrastructure.ContentBuilder;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// Roadmap RB.8: a content type's alias change reaches what stores it, as RB.2 does for a property's: its pages and
/// blocks (<c>Content.ContentTypeAlias</c>, which block views are matched on), their stored drafts and the version
/// snapshots, in the type save. Runs on SQLite here and on PostgreSQL and SQL Server in the classes at the end.
/// </summary>
public class TypeAliasRenameTests : IAsyncLifetime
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

    [Fact]
    public async Task Changing_type_alias_updates_its_pages()
    {
        var card = await _build.TypeAsync("card", isElementType: true, properties: [TextBox("title")]);
        var article = await _build.TypeAsync("article", properties: [TextBox("heading"), BlockList("blocks")]);
        var block = await _build.NewAsync(card, "Card", ("title", "live"));
        var page = await _build.NewAsync(article, "News", ("heading", "live"), ("blocks", Ids(block)));
        await _build.SaveTreeOkAsync(page, block);
        // A pending draft of the page and of its block ("Save only")
        var draftPage = await _build.LoadAsync(page.Id);
        SetValue(draftPage, "heading", "draft");
        var draftBlock = await _build.LoadAsync(block.Id);
        SetValue(draftBlock, "title", "draft");
        var drafted = await _build.SaveTreeAsync(draftPage, [draftBlock], draftOnly: true);
        Assert.True(drafted.Success, TestSite.Describe(drafted.Messages));

        await ChangeAliasAsync(article.Id, "story");
        await ChangeAliasAsync(card.Id, "tile");

        // The rows, pages and blocks
        Assert.Equal("story", (await _build.LoadAsync(page.Id)).ContentTypeAlias);
        Assert.Equal("tile", (await _build.LoadAsync(block.Id)).ContentTypeAlias);

        // Their stored drafts
        var drafts = await _site.QueryDatabaseAsync(async db =>
        {
            var draftIds = await db.Contents.AsNoTracking()
                .Where(c => (c.Id == page.Id || c.Id == block.Id) && c.UnpublishedContentId != null)
                .Select(c => c.UnpublishedContentId!.Value).ToListAsync(Ct);
            return await db.UnpublishedContent.AsNoTracking().Where(d => draftIds.Contains(d.Id)).ToListAsync(Ct);
        });
        Assert.Equal(2, drafts.Count);
        Assert.Equal("story", drafts.Single(d => d.JsonContent.Id == page.Id).JsonContent.ContentTypeAlias);
        Assert.Equal("tile", drafts.Single(d => d.JsonContent.Id == block.Id).JsonContent.ContentTypeAlias);

        // Every version snapshot of the page, and of the block in each of them
        var versions = await VersionsAsync(page.Id);
        Assert.NotEmpty(versions);
        Assert.All(versions, v => Assert.Equal("story", v.Snapshot.ContentTypeAlias));
        var blockSnapshots = versions.SelectMany(v => v.BlockListSnapshots).Where(s => s.ContentId == block.Id).ToList();
        Assert.NotEmpty(blockSnapshots);
        Assert.All(blockSnapshots, s => Assert.Equal("tile", s.ContentSnapshot.ContentTypeAlias));
    }

    [Fact]
    public async Task Other_types_pages_keep_their_alias()
    {
        var article = await _build.TypeAsync("article", properties: [TextBox("heading")]);
        var news = await _build.TypeAsync("news", properties: [TextBox("heading")]);
        var first = await _build.NewAsync(article, "First", ("heading", "a"));
        var second = await _build.NewAsync(news, "Second", ("heading", "b"));
        await _build.SaveTreeOkAsync(first);
        await _build.SaveTreeOkAsync(second);

        await ChangeAliasAsync(article.Id, "story");

        Assert.Equal("news", (await _build.LoadAsync(second.Id)).ContentTypeAlias);
        Assert.All(await VersionsAsync(second.Id), v => Assert.Equal("news", v.Snapshot.ContentTypeAlias));
    }

    [Fact]
    public async Task A_recycled_page_takes_the_new_alias_too()
    {
        var article = await _build.TypeAsync("article", properties: [TextBox("heading")]);
        var page = await _build.NewAsync(article, "News", ("heading", "a"));
        await _build.SaveTreeOkAsync(page);
        await _site.QueryDatabaseAsync(async db =>
        {
            var row = await db.Contents.SingleAsync(x => x.Id == page.Id, Ct);
            row.Deleted = true;
            return await db.SaveChangesAsync(Ct);
        });

        await ChangeAliasAsync(article.Id, "story");

        Assert.Equal("story", (await _build.LoadAsync(page.Id)).ContentTypeAlias);
    }

    [Fact]
    public async Task A_page_opened_before_the_change_saves_the_new_alias()
    {
        var card = await _build.TypeAsync("card", isElementType: true, properties: [TextBox("title")]);
        var article = await _build.TypeAsync("article", properties: [TextBox("heading"), BlockList("blocks")]);
        var block = await _build.NewAsync(card, "Card", ("title", "live"));
        var page = await _build.NewAsync(article, "News", ("heading", "live"), ("blocks", Ids(block)));
        await _build.SaveTreeOkAsync(page, block);
        var openPage = await _build.LoadAsync(page.Id);
        var openBlock = await _build.LoadAsync(block.Id);

        await ChangeAliasAsync(article.Id, "story");
        await ChangeAliasAsync(card.Id, "tile");
        SetValue(openPage, "heading", "edited");
        SetValue(openBlock, "title", "edited");
        await _build.SaveTreeOkAsync(openPage, openBlock);

        Assert.Equal("story", (await _build.LoadAsync(page.Id)).ContentTypeAlias);
        Assert.Equal("tile", (await _build.LoadAsync(block.Id)).ContentTypeAlias);
        var newest = (await VersionsAsync(page.Id)).MaxBy(v => v.VersionNumber)!;
        Assert.Equal("story", newest.Snapshot.ContentTypeAlias);
        Assert.Equal("tile", newest.BlockListSnapshots.Single(s => s.ContentId == block.Id).ContentSnapshot.ContentTypeAlias);
    }

    [Fact]
    public async Task A_draft_saved_from_a_page_opened_before_the_change_has_the_new_alias()
    {
        var article = await _build.TypeAsync("article", properties: [TextBox("heading")]);
        var page = await _build.NewAsync(article, "News", ("heading", "live"));
        await _build.SaveTreeOkAsync(page);
        var openPage = await _build.LoadAsync(page.Id);

        await ChangeAliasAsync(article.Id, "story");
        SetValue(openPage, "heading", "draft");
        var drafted = await _build.SaveTreeAsync(openPage, [], draftOnly: true);
        Assert.True(drafted.Success, TestSite.Describe(drafted.Messages));

        var draft = await _site.QueryDatabaseAsync(async db =>
        {
            var row = await db.Contents.AsNoTracking().SingleAsync(x => x.Id == page.Id, Ct);
            return await db.UnpublishedContent.AsNoTracking().SingleAsync(x => x.Id == row.UnpublishedContentId, Ct);
        });
        Assert.Equal("story", draft.JsonContent.ContentTypeAlias);
    }

    // A version stored before RB.8 (a type renamed by an older release) still holds the old alias: a restore gives a
    // block the alias its type has now, as it does a value its property's (RB.2)
    // A published page gets the version as its draft (RV-26), its blocks' too: the alias is in the block's draft
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Restoring_an_older_version_gives_its_blocks_the_alias_their_type_has_now(bool published)
    {
        var card = await _build.TypeAsync("card", isElementType: true, properties: [TextBox("title")]);
        var article = await _build.TypeAsync("article", properties: [BlockList("blocks")]);
        var block = await _build.NewAsync(card, "Card", ("title", "first"));
        var page = await _build.NewAsync(article, "News", ("blocks", Ids(block)));
        page.Published = published;
        await _build.SaveTreeOkAsync(page, block);
        var firstVersion = (await VersionsAsync(page.Id)).MinBy(v => v.VersionNumber)!;
        await _site.QueryDatabaseAsync(async db =>
        {
            var stored = await db.ContentVersions.SingleAsync(v => v.Id == firstVersion.Id, Ct);
            stored.BlockListSnapshots.Single(s => s.ContentId == block.Id).ContentSnapshot.ContentTypeAlias = "oldCard";
            db.Entry(stored).Property(nameof(ContentVersion.BlockListSnapshots)).IsModified = true;
            return await db.SaveChangesAsync(Ct);
        });

        var restore = await _build.WithVersioningService(s => s.PublishVersionAsync(
            new PublishContentVersionParameters { VersionId = firstVersion.Id }, Ct));

        Assert.True(restore.Success, TestSite.Describe(restore.Messages));
        if (published)
        {
            var draft = await _site.QueryDatabaseAsync(async db =>
            {
                var draftId = await db.Contents.AsNoTracking().Where(c => c.Id == block.Id)
                    .Select(c => c.UnpublishedContentId).SingleAsync(Ct);
                return await db.UnpublishedContent.AsNoTracking().SingleAsync(d => d.Id == draftId, Ct);
            });
            Assert.Equal("card", draft.JsonContent.ContentTypeAlias);
            await _site.PublishSavedAsync(page.Id);
        }

        Assert.Equal("card", (await _build.LoadAsync(block.Id)).ContentTypeAlias);
    }

    // Found building RB.8: a type save that changed the alias to one another type has was accepted (only a new type
    // was checked), so two types had one alias and their pages and blocks matched each other's views. Refused, as
    // Umbraco's ContentTypeRepositoryBase.PersistUpdatedBaseContentType does
    [Fact]
    public async Task ZA790_changing_the_alias_to_one_another_type_has_is_refused()
    {
        await _build.TypeAsync("article", properties: [TextBox("heading")]);
        var news = await _build.TypeAsync("news", properties: [TextBox("heading")]);
        var page = await _build.NewAsync(news, "Second", ("heading", "b"));
        await _build.SaveTreeOkAsync(page);

        var type = await _build.StoredTypeAsync(news.Id);
        type.Alias = "article";
        var result = await _build.SaveTypeAsync(type);

        Assert.False(result.Success);
        Assert.Equal(nameof(ContentType.Alias), Assert.Single(result.Messages).Field);
        Assert.Equal("news", (await _build.StoredTypeAsync(news.Id)).Alias);
        Assert.Equal("news", (await _build.LoadAsync(page.Id)).ContentTypeAlias);
    }

    // ZA-962: the versions are read a batch at a time, as their id and the snapshot column a pass rewrites, and that
    // column alone is written back: more versions than a batch all take the new aliases, and nothing else of them
    // changes (their property snapshots, which are never read, above all)
    [Fact]
    public async Task ZA962_every_version_of_many_takes_the_new_aliases_and_keeps_its_other_columns()
    {
        var card = await _build.TypeAsync("card", isElementType: true, properties: [TextBox("title")]);
        var article = await _build.TypeAsync("article", properties: [TextBox("heading"), BlockList("blocks")]);
        var block = await _build.NewAsync(card, "Card", ("title", "live"));
        var page = await _build.NewAsync(article, "News", ("heading", "live"), ("blocks", Ids(block)));
        await _build.SaveTreeOkAsync(page, block);
        var extra = ContentService.TypeAliasVersionBatch + 5;
        var dateCreated = new DateTime(2026, 11, 1, 9, 30, 0, DateTimeKind.Utc);
        await _site.QueryDatabaseAsync(async db =>
        {
            var first = await db.ContentVersions.AsNoTracking().FirstAsync(v => v.ContentId == page.Id, Ct);
            for (var i = 0; i < extra; i++)
            {
                db.ContentVersions.Add(new ContentVersion
                {
                    ContentId = page.Id,
                    VersionNumber = 100 + i,
                    VersionName = $"Extra {i}",
                    Comments = $"extra {i}",
                    CreatedById = _site.CurrentUser.Id,
                    DateCreated = dateCreated,
                    Snapshot = JsonCopy(first.Snapshot),
                    PropertySnapshots = JsonCopy(first.PropertySnapshots),
                    BlockListSnapshots = JsonCopy(first.BlockListSnapshots),
                    Tags = ["kept"],
                    ContentSize = 1234
                });
            }

            return await db.SaveChangesAsync(Ct);
        });
        var before = (await VersionsAsync(page.Id)).ToDictionary(v => v.Id);
        Assert.Equal(extra + 1, before.Count);

        using (var recorder = SaveHookRecorder.Start())
        {
            await ChangeAliasAsync(article.Id, "story");

            // The save hooks see each version it writes, as the row it writes: its id, page and number, and the
            // snapshot with the new alias; its property snapshots were never read
            var written = recorder.Before<ContentVersion>(EntityState.Modified);
            Assert.Equal(before.Keys.Order(), written.Select(v => v.Id).Order());
            Assert.All(written, v =>
            {
                Assert.Equal(page.Id, v.ContentId);
                Assert.Equal(before[v.Id].VersionNumber, v.VersionNumber);
                Assert.Equal("story", v.Snapshot.ContentTypeAlias);
                Assert.Empty(v.PropertySnapshots);
            });
        }

        await ChangeAliasAsync(card.Id, "tile");

        var after = await VersionsAsync(page.Id);
        Assert.Equal(before.Count, after.Count);
        foreach (var version in after)
        {
            var was = before[version.Id];
            Assert.Equal("story", version.Snapshot.ContentTypeAlias);
            Assert.All(version.BlockListSnapshots.Where(s => s.ContentId == block.Id),
                s => Assert.Equal("tile", s.ContentSnapshot.ContentTypeAlias));
            Assert.NotEmpty(version.BlockListSnapshots);
            // The rest of the row as it was: the snapshots' other members and every other column
            Assert.Equal(was.Snapshot.Name, version.Snapshot.Name);
            Assert.Equal(JsonSerializer.Serialize(was.PropertySnapshots), JsonSerializer.Serialize(version.PropertySnapshots));
            Assert.Equal(
                JsonSerializer.Serialize(was.BlockListSnapshots.Select(s => s.PropertySnapshots)),
                JsonSerializer.Serialize(version.BlockListSnapshots.Select(s => s.PropertySnapshots)));
            Assert.Equal(was.ContentId, version.ContentId);
            Assert.Equal(was.VersionNumber, version.VersionNumber);
            Assert.Equal(was.VersionName, version.VersionName);
            Assert.Equal(was.Comments, version.Comments);
            Assert.Equal(was.CreatedById, version.CreatedById);
            Assert.Equal(was.DateCreated, version.DateCreated);
            Assert.Equal(was.Status, version.Status);
            Assert.Equal(was.IsLatestDraft, version.IsLatestDraft);
            Assert.Equal(was.IsCurrentPublished, version.IsCurrentPublished);
            Assert.Equal(was.Tags, version.Tags);
            Assert.Equal(was.ContentSize, version.ContentSize);
        }

        Assert.Contains(after, v => v.PropertySnapshots.Any(p => p.Value == "live"));
    }

    private static T JsonCopy<T>(T value) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value))!;

    private async Task ChangeAliasAsync(Guid typeId, string alias)
    {
        var type = await _build.StoredTypeAsync(typeId);
        type.Alias = alias;
        var result = await _build.SaveTypeAsync(type);
        Assert.True(result.Success, TestSite.Describe(result.Messages));
    }

    private Task<List<ContentVersion>> VersionsAsync(Guid contentId) =>
        _site.QueryDatabaseAsync(db => db.ContentVersions.AsNoTracking().Where(v => v.ContentId == contentId)
            .ToListAsync(Ct));
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class TypeAliasRenameTestsOnPostgreSql : TypeAliasRenameTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class TypeAliasRenameTestsOnSqlServer : TypeAliasRenameTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
