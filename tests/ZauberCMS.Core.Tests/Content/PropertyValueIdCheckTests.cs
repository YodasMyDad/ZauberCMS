using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content;
using ZauberCMS.Core.Tests.Infrastructure;
using static ZauberCMS.Core.Tests.Infrastructure.ContentBuilder;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// The one-off step the daily clean-up runs after the update to PB: values stored with no property id get their
/// property's, once per site. Its query joins two tables, so it runs on every provider.
/// </summary>
public class PropertyValueIdCheckTests : IAsyncLifetime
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

    // Found in review: values stored before PB with no property id were given one only on their page's next save, so a
    // rename or removal of the property (which go by id) missed them until then
    [Fact]
    public async Task ZA_TBD_stored_values_with_no_property_id_get_their_propertys_once_per_site()
    {
        var article = await _build.TypeAsync("article", properties: [TextBox("title")]);
        var titleId = (await _build.StoredTypeAsync(article.Id)).ContentProperties.Single().Id;
        var page = await _build.NewAsync(article, "News", ("title", "Hello"));
        await _build.SaveTreeOkAsync(page);
        await ClearPropertyIdAsync(page.Id);

        await RunAsync();

        Assert.Equal(titleId, Assert.Single(await _build.StoredValuesAsync(page.Id)).ContentTypePropertyId);
        Assert.True(await _site.QueryDatabaseAsync(db =>
            db.GlobalDatas.AnyAsync(x => x.Alias == PropertyValueIdCheck.FlagAlias, Ct)));

        // Once per site: a later run leaves things alone
        await ClearPropertyIdAsync(page.Id);
        await RunAsync();

        Assert.Equal(Guid.Empty, Assert.Single(await _build.StoredValuesAsync(page.Id)).ContentTypePropertyId);
    }

    private async Task RunAsync() =>
        await ActivatorUtilities.CreateInstance<PropertyValueIdCheck>(_site.Services).RunAsync(Ct);

    private Task<int> ClearPropertyIdAsync(Guid contentId) => _site.QueryDatabaseAsync(async db =>
    {
        (await db.ContentPropertyValues.SingleAsync(v => v.ContentId == contentId, Ct)).ContentTypePropertyId = Guid.Empty;
        return await db.SaveChangesAsync(Ct);
    });
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class PropertyValueIdCheckTestsOnPostgreSql : PropertyValueIdCheckTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class PropertyValueIdCheckTestsOnSqlServer : PropertyValueIdCheckTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
