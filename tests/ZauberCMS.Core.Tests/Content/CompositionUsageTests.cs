using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Tests.Infrastructure;
using static ZauberCMS.Core.Tests.Infrastructure.ContentBuilder;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// Roadmap RB.7 (B8, COMP-12): a composition's "Used by", through <see cref="QueryContentTypesParameters"/>. Its query
/// is raw SQL on a JSON column, so it runs on SQLite here and on PostgreSQL and SQL Server in the classes at the end.
/// </summary>
public class CompositionUsageTests : IAsyncLifetime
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
    public async Task Used_by_lists_types_that_include_the_composition()
    {
        var seo = await _build.TypeAsync("seo", isComposition: true, properties: [TextBox("metaTitle")]);
        var hero = await _build.TypeAsync("hero", isComposition: true, properties: [TextBox("heroTitle")]);
        var news = await _build.TypeAsync("news", compositions: [seo]);
        await _build.TypeAsync("card", isElementType: true, compositions: [seo, hero]);
        await _build.TypeAsync("article", compositions: [hero, seo]);
        await _build.TypeAsync("landing", compositions: [hero]);
        await _build.TypeAsync("plain");
        await _build.SaveTreeOkAsync(await _build.NewAsync(news, "First"));
        var recycled = await _build.NewAsync(news, "Second");
        await _build.SaveTreeOkAsync(recycled);
        var binned = await _build.WithContentService(s => s.DeleteContentAsync(
            new DeleteContentParameters { ContentId = recycled.Id, MoveToRecycleBin = true }, Ct));
        Assert.True(binned.Success, TestSite.Describe(binned.Messages));

        var usedBy = await _build.WithContentService(s => s.QueryContentTypesAsync(new QueryContentTypesParameters
        {
            UsingCompositionId = seo.Id, IncludeUsage = true, AmountPerPage = 100
        }, Ct));

        var types = usedBy.Items.ToList();
        Assert.Equal(["article", "card", "news"], types.Select(t => t.Name));
        Assert.True(types.Single(t => t.Name == "card").IsElementType);
        var newsUsage = types.Single(t => t.Name == "news").Usage!;
        Assert.Equal((2, 1), (newsUsage.Pages, newsUsage.RecycledPages));
        Assert.Equal(0, types.Single(t => t.Name == "article").Usage!.Pages);
    }

    [Fact]
    public async Task A_composition_in_use_is_not_deleted()
    {
        var seo = await _build.TypeAsync("seo", isComposition: true, properties: [TextBox("metaTitle")]);
        await _build.TypeAsync("news", compositions: [seo]);

        var deleted = await _build.DeleteTypeAsync(seo.Id);

        Assert.False(deleted.Success);
        Assert.NotNull(await _build.StoredTypeAsync(seo.Id));
    }
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class CompositionUsageTestsOnPostgreSql : CompositionUsageTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class CompositionUsageTestsOnSqlServer : CompositionUsageTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
