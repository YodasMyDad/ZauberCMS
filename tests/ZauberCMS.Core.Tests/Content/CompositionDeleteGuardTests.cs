using ZauberCMS.Core.Tests.Infrastructure;
using static ZauberCMS.Core.Tests.Infrastructure.ContentBuilder;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// UI redesign R5.13 (B8, mock-up <c>types/t11-a</c>): the service's refusal of a composition delete while types use it
/// names those types, the safety net behind the admin's refusal, which names them before it asks. The types are found
/// by raw SQL on a JSON column, so it runs on SQLite here and on PostgreSQL and SQL Server in the classes at the end.
/// </summary>
public class CompositionDeleteGuardTests : IAsyncLifetime
{
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private TestSite _site = null!;
    private ContentBuilder _build = null!;

    public async ValueTask InitializeAsync()
    {
        _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);
        _build = new ContentBuilder(_site);
    }

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task In_use_composition_is_refused_and_named()
    {
        var seo = await _build.TypeAsync("SEO", isComposition: true, properties: [TextBox("metaTitle")]);
        await _build.TypeAsync("News", compositions: [seo]);
        await _build.TypeAsync("Card", isElementType: true, compositions: [seo]);
        await _build.TypeAsync("Article", compositions: [seo]);
        await _build.TypeAsync("Plain");

        var deleted = await _build.DeleteTypeAsync(seo.Id);

        Assert.False(deleted.Success);
        Assert.Equal("SEO can't be deleted: 3 types use it (Article, Card, News). Take it off those types first.",
            Assert.Single(deleted.Messages).Message);
        Assert.NotNull(await _build.StoredTypeAsync(seo.Id));
    }

    [Fact]
    public async Task One_type_is_named_alone_and_more_than_five_are_counted()
    {
        var seo = await _build.TypeAsync("SEO", isComposition: true, properties: [TextBox("metaTitle")]);
        await _build.TypeAsync("News", compositions: [seo]);

        var one = await _build.DeleteTypeAsync(seo.Id);
        Assert.Equal("SEO can't be deleted: the type News uses it. Take it off that type first.",
            Assert.Single(one.Messages).Message);

        foreach (var name in new[] { "A1", "A2", "A3", "A4", "A5", "A6" })
        {
            await _build.TypeAsync(name, compositions: [seo]);
        }

        var seven = await _build.DeleteTypeAsync(seo.Id);
        Assert.Equal("SEO can't be deleted: 7 types use it (A1, A2, A3, A4, A5 and 2 more). Take it off those types first.",
            Assert.Single(seven.Messages).Message);
    }

    [Fact]
    public async Task An_unused_composition_is_deleted()
    {
        var seo = await _build.TypeAsync("SEO", isComposition: true, properties: [TextBox("metaTitle")]);

        var deleted = await _build.DeleteTypeAsync(seo.Id);

        Assert.True(deleted.Success, TestSite.Describe(deleted.Messages));
    }
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class CompositionDeleteGuardTestsOnPostgreSql : CompositionDeleteGuardTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class CompositionDeleteGuardTestsOnSqlServer : CompositionDeleteGuardTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
