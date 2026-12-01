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
    public async Task ZA683_stored_values_with_no_property_id_get_their_propertys_once_per_site()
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

    // ZA-687: the step worked in one load and one save; it now goes in batches by value id, with the last id done in its
    // row, so a run stopped part-way carries on where it was
    [Fact]
    public async Task ZA687_a_run_stopped_part_way_carries_on_after_the_last_value_done()
    {
        var article = await _build.TypeAsync("article", properties: [TextBox("title")]);
        var pages = new[] { await _build.NewAsync(article, "One", ("title", "1")), await _build.NewAsync(article, "Two", ("title", "2")) };
        foreach (var page in pages)
        {
            await _build.SaveTreeOkAsync(page);
            await ClearPropertyIdAsync(page.Id);
        }

        // The first value in the database's order was done by a run that stopped
        var ordered = await _site.QueryDatabaseAsync(db => db.ContentPropertyValues.AsNoTracking()
            .Where(v => v.ContentTypePropertyId == Guid.Empty).OrderBy(v => v.Id).Select(v => v.Id).ToListAsync(Ct));
        await _site.QueryDatabaseAsync(async db =>
        {
            db.GlobalDatas.Add(new Core.Data.Models.GlobalData
            {
                Alias = PropertyValueIdCheck.FlagAlias,
                Data = System.Text.Json.JsonSerializer.Serialize(new PropertyValueIdCheck.Progress { ValuesUpTo = ordered[0] })
            });
            return await db.SaveChangesAsync(Ct);
        });

        await RunAsync();

        var stored = await _site.QueryDatabaseAsync(db => db.ContentPropertyValues.AsNoTracking()
            .Where(v => ordered.Contains(v.Id)).ToDictionaryAsync(v => v.Id, v => v.ContentTypePropertyId, Ct));
        Assert.Equal(Guid.Empty, stored[ordered[0]]);
        Assert.NotEqual(Guid.Empty, stored[ordered[1]]);
        var row = await _site.QueryDatabaseAsync(db => db.GlobalDatas.AsNoTracking()
            .SingleAsync(x => x.Alias == PropertyValueIdCheck.FlagAlias, Ct));
        Assert.NotNull(System.Text.Json.JsonSerializer.Deserialize<PropertyValueIdCheck.Progress>(row.Data!)!.CompletedOn);
    }

    // ZA-688: a pending draft holds its values as JSON; one saved before ZA-676 with a value with no property id was
    // missed by the step, and by renames and removals, and published again with the page
    [Fact]
    public async Task ZA688_a_drafts_values_with_no_property_id_get_their_propertys()
    {
        var article = await _build.TypeAsync("article", properties: [TextBox("title")]);
        var titleId = (await _build.StoredTypeAsync(article.Id)).ContentProperties.Single().Id;
        var page = await _build.NewAsync(article, "News", ("title", "Live"));
        await _build.SaveTreeOkAsync(page);
        var draft = await _build.LoadAsync(page.Id);
        SetValue(draft, "title", "Draft");
        Assert.True((await _build.SaveTreeAsync(draft, [], draftOnly: true)).Success);
        var draftId = await _site.QueryDatabaseAsync(async db =>
        {
            var row = await db.Contents.AsNoTracking().SingleAsync(x => x.Id == page.Id, Ct);
            var stored = await db.UnpublishedContent.SingleAsync(x => x.Id == row.UnpublishedContentId, Ct);
            stored.JsonContent.PropertyData.Single().ContentTypePropertyId = Guid.Empty;
            await db.SaveChangesAsync(Ct);
            return stored.Id;
        });

        await RunAsync();

        var value = await _site.QueryDatabaseAsync(async db =>
            (await db.UnpublishedContent.AsNoTracking().SingleAsync(x => x.Id == draftId, Ct)).JsonContent.PropertyData.Single());
        Assert.Equal(("Draft", titleId), (value.Value, value.ContentTypePropertyId));
    }

    // ZA-699: the step loaded a batch of drafts, filled their ids and wrote each draft's whole JSON back with no
    // transaction, so a draft an editor saved in between was overwritten by the step's older copy without an error.
    // The drafts batch now reads and writes inside one repeatable-read (or stricter) transaction.
    [Fact]
    public async Task ZA699_a_drafts_batch_reads_and_writes_its_drafts_in_one_repeatable_read_transaction()
    {
        var article = await _build.TypeAsync("article", properties: [TextBox("title")]);
        var page = await _build.NewAsync(article, "News", ("title", "Live"));
        await _build.SaveTreeOkAsync(page);
        var draft = await _build.LoadAsync(page.Id);
        SetValue(draft, "title", "Draft");
        Assert.True((await _build.SaveTreeAsync(draft, [], draftOnly: true)).Success);
        await _site.QueryDatabaseAsync(async db =>
        {
            var row = await db.Contents.AsNoTracking().SingleAsync(x => x.Id == page.Id, Ct);
            var stored = await db.UnpublishedContent.SingleAsync(x => x.Id == row.UnpublishedContentId, Ct);
            stored.JsonContent.PropertyData.Single().ContentTypePropertyId = Guid.Empty;
            return await db.SaveChangesAsync(Ct);
        });

        static bool Drafts(System.Data.Common.DbCommand command) =>
            command.CommandText.Contains("UnpublishedContent", StringComparison.OrdinalIgnoreCase);
        using var all = new CommandCounter(_site, Drafts);
        using var unguarded = new CommandCounter(_site, command => Drafts(command) &&
            command.Transaction?.IsolationLevel is not (System.Data.IsolationLevel.RepeatableRead
                or System.Data.IsolationLevel.Serializable or System.Data.IsolationLevel.Snapshot));
        await RunAsync();

        Assert.Contains(all.Texts, t => t.Contains("UPDATE", StringComparison.OrdinalIgnoreCase));
        Assert.Empty(unguarded.Texts);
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
