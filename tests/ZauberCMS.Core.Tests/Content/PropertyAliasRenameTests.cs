using Microsoft.EntityFrameworkCore;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Tests.Infrastructure;
using static ZauberCMS.Core.Tests.Infrastructure.ContentBuilder;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// Roadmap RB.2 (COMP-4, GitHub #50): renaming a property's alias keeps every value of it, live, in drafts, after a
/// save from a page opened before the rename and after a version restore. Runs on SQLite here and on PostgreSQL and
/// SQL Server in the classes at the end.
/// </summary>
public class PropertyAliasRenameTests : IAsyncLifetime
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
    public async Task Renaming_an_alias_keeps_page_values()
    {
        var article = await _build.TypeAsync("article", properties: [TextBox("title")]);
        var page = await _build.NewAsync(article, "News", ("title", "Hello"));
        await _build.SaveTreeOkAsync(page);

        await RenameAsync(article.Id, "title", "heading");

        var reloaded = await _build.LoadAsync(page.Id);
        Assert.Equal("Hello", reloaded.GetValue<string>("heading"));
        Assert.Equal("heading", Assert.Single(await _build.StoredValuesAsync(page.Id)).Alias);
    }

    [Fact]
    public async Task Renaming_a_composition_alias_keeps_values_on_every_type()
    {
        var seo = await _build.TypeAsync("seo", isComposition: true, properties: [TextBox("metaTitle")]);
        var article = await _build.TypeAsync("article", compositions: [seo]);
        var news = await _build.TypeAsync("news", compositions: [seo]);
        var first = await _build.NewAsync(article, "First", ("metaTitle", "First meta"));
        var second = await _build.NewAsync(news, "Second", ("metaTitle", "Second meta"));
        await _build.SaveTreeOkAsync(first);
        await _build.SaveTreeOkAsync(second);

        await RenameAsync(seo.Id, "metaTitle", "seoTitle");

        Assert.Equal("First meta", (await _build.LoadAsync(first.Id)).GetValue<string>("seoTitle"));
        Assert.Equal("Second meta", (await _build.LoadAsync(second.Id)).GetValue<string>("seoTitle"));
    }

    [Fact]
    public async Task Renaming_keeps_draft_values()
    {
        var article = await _build.TypeAsync("article", properties: [TextBox("title")]);
        var page = await _build.NewAsync(article, "News", ("title", "live"));
        await _build.SaveTreeOkAsync(page);
        var draft = await _build.LoadAsync(page.Id);
        SetValue(draft, "title", "draft");
        var saved = await _build.SaveTreeAsync(draft, [], draftOnly: true);
        Assert.True(saved.Success, TestSite.Describe(saved.Messages));

        await RenameAsync(article.Id, "title", "heading");

        var storedDraft = await _site.QueryDatabaseAsync(async db =>
        {
            var row = await db.Contents.AsNoTracking().SingleAsync(x => x.Id == page.Id, Ct);
            return await db.UnpublishedContent.AsNoTracking().SingleAsync(x => x.Id == row.UnpublishedContentId, Ct);
        });
        var draftValue = Assert.Single(storedDraft.JsonContent.PropertyData);
        Assert.Equal(("heading", "draft"), (draftValue.Alias, draftValue.Value));
        Assert.Equal("live", (await _build.LoadAsync(page.Id)).GetValue<string>("heading"));
    }

    [Fact]
    public async Task A_page_opened_before_a_rename_saves_its_values_under_the_new_alias()
    {
        var article = await _build.TypeAsync("article", properties: [TextBox("title")]);
        var page = await _build.NewAsync(article, "News", ("title", "Hello"));
        await _build.SaveTreeOkAsync(page);
        var openBefore = await _build.LoadAsync(page.Id);

        await RenameAsync(article.Id, "title", "heading");
        SetValue(openBefore, "title", "Edited");
        await _build.SaveTreeOkAsync(openBefore);

        Assert.Equal("Edited", (await _build.LoadAsync(page.Id)).GetValue<string>("heading"));
    }

    // A published page gets the version as its draft (RV-26), live once published; an unpublished one on its row
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Restoring_a_version_from_before_a_rename_uses_the_new_alias(bool published)
    {
        var article = await _build.TypeAsync("article", properties: [TextBox("title")]);
        var page = await _build.NewAsync(article, "News", ("title", "first"));
        page.Published = published;
        await _build.SaveTreeOkAsync(page);
        var firstVersion = (await _build.WithVersioningService(s => s.GetContentVersionsAsync(
            new QueryContentVersionsParameters { ContentId = page.Id }, Ct))).Items.MinBy(v => v.VersionNumber)!;
        var edited = await _build.LoadAsync(page.Id);
        SetValue(edited, "title", "second");
        await _build.SaveTreeOkAsync(edited);

        await RenameAsync(article.Id, "title", "heading");
        var restore = await _build.WithVersioningService(s => s.PublishVersionAsync(
            new PublishContentVersionParameters { VersionId = firstVersion.Id }, Ct));

        Assert.True(restore.Success, TestSite.Describe(restore.Messages));
        if (published)
        {
            Assert.Equal("second", (await _build.LoadAsync(page.Id)).GetValue<string>("heading"));
            await _site.PublishSavedAsync(page.Id);
        }

        Assert.Equal("first", (await _build.LoadAsync(page.Id)).GetValue<string>("heading"));
    }

    // Found in the PB review: the rename reached the values of every type with a property of that id, also a type that
    // no longer uses the composition and keeps its own copy of the property (left by an older save)
    [Fact]
    public async Task ZA663_a_rename_leaves_types_that_no_longer_use_the_composition_alone()
    {
        var seo = await _build.TypeAsync("seo", isComposition: true, properties: [TextBox("metaTitle")]);
        var article = await _build.TypeAsync("article", compositions: [seo]);
        var page = await _build.NewAsync(article, "News", ("metaTitle", "Meta"));
        await _build.SaveTreeOkAsync(page);
        // Stored before RB.3: the composition taken off, a copy of its property kept as the type's own
        await _site.QueryDatabaseAsync(async db =>
        {
            var stored = await db.ContentTypes.SingleAsync(x => x.Id == article.Id, Ct);
            var copy = seo.ContentProperties.Single();
            stored.CompositionIds = [];
            stored.ContentProperties = [new Core.Shared.Models.PropertyType
            {
                Id = copy.Id, Alias = copy.Alias, Name = copy.Name, ComponentAlias = copy.ComponentAlias,
                Component = copy.Component
            }];
            return await db.SaveChangesAsync(Ct);
        });

        await RenameAsync(seo.Id, "metaTitle", "seoTitle");

        Assert.Equal("Meta", (await _build.LoadAsync(page.Id)).GetValue<string>("metaTitle"));
    }

    // Found in review: a value code sets by its alias only (no property id) was never renamed with its property
    [Fact]
    public async Task ZA676_a_value_set_by_alias_only_follows_a_rename()
    {
        var article = await _build.TypeAsync("article", properties: [TextBox("title")]);
        var page = await _build.NewAsync(article, "News");
        page.PropertyData.Add(new Core.Content.Models.ContentPropertyValue
        {
            ContentId = page.Id, Alias = "title", Value = "Hello"
        });
        await _build.SaveTreeOkAsync(page);

        await RenameAsync(article.Id, "title", "heading");

        Assert.Equal("Hello", (await _build.LoadAsync(page.Id)).GetValue<string>("heading"));
    }

    private async Task RenameAsync(Guid typeId, string from, string to)
    {
        var type = await _build.StoredTypeAsync(typeId);
        type.ContentProperties.Single(p => p.Alias == from).Alias = to;
        var result = await _build.SaveTypeAsync(type);
        Assert.True(result.Success, TestSite.Describe(result.Messages));
    }
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class PropertyAliasRenameTestsOnPostgreSql : PropertyAliasRenameTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class PropertyAliasRenameTestsOnSqlServer : PropertyAliasRenameTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
