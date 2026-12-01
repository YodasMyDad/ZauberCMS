using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Seo.Interfaces;
using ZauberCMS.Core.Seo.Models;
using ZauberCMS.Core.Seo.Parameters;
using ZauberCMS.Core.Tests.Infrastructure;

namespace ZauberCMS.Core.Tests.Seo;

/// <summary>
/// ZA-800: a redirect's save and delete wrote their audit row in a save of its own before the change (AGENTS.md rule
/// 5, as ZA-012 was for content), so a change a save hook stopped, or one that failed, still read as done in the audit.
/// The row is staged with the change and written by its one save. Runs on SQLite here and on PostgreSQL and SQL Server
/// in the classes at the end.
/// </summary>
public class RedirectAuditTests : IAsyncLifetime
{
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private TestSite _site = null!;

    public async ValueTask InitializeAsync() => _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task ZA800_a_vetoed_redirect_save_or_delete_writes_no_audit_row()
    {
        var kept = new SeoRedirect { FromUrl = "/kept", ToUrl = "/new" };
        Assert.True((await SaveAsync(kept)).Success);
        var auditsBefore = await AuditCountAsync();

        using (var recorder = SaveHookRecorder.Start())
        {
            recorder.Veto = (row, _) => row is SeoRedirect;
            Assert.False((await SaveAsync(new SeoRedirect { FromUrl = "/vetoed", ToUrl = "/new" })).Success);
            Assert.False((await DeleteAsync(kept.Id)).Success);
        }

        Assert.Equal(auditsBefore, await AuditCountAsync());
        Assert.True(await _site.QueryDatabaseAsync(db => db.Redirects.AnyAsync(r => r.Id == kept.Id, Ct)));

        // Not vetoed, each writes its row with the change
        Assert.True((await DeleteAsync(kept.Id)).Success);
        Assert.Equal(auditsBefore + 1, await AuditCountAsync());
        Assert.True(await _site.QueryDatabaseAsync(db =>
            db.Audits.AnyAsync(a => a.Description == "test-admin Deleted Redirect (/kept -> /new)", Ct)));
    }

    private Task<int> AuditCountAsync() => _site.QueryDatabaseAsync(db => db.Audits.CountAsync(Ct));

    private async Task<ZauberCMS.Core.Shared.Models.HandlerResult<SeoRedirect>> SaveAsync(SeoRedirect redirect)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ISeoService>()
            .SaveRedirectAsync(new SaveRedirectParameters { Redirect = redirect }, Ct);
    }

    private async Task<ZauberCMS.Core.Shared.Models.HandlerResult<SeoRedirect?>> DeleteAsync(Guid id)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ISeoService>()
            .DeleteRedirectAsync(new DeleteRedirectParameters { Id = id }, Ct);
    }
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class RedirectAuditTestsOnPostgreSql : RedirectAuditTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class RedirectAuditTestsOnSqlServer : RedirectAuditTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
