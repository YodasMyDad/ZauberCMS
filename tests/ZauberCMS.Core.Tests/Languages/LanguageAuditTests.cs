using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Languages.Interfaces;
using ZauberCMS.Core.Languages.Models;
using ZauberCMS.Core.Languages.Parameters;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tests.Infrastructure;

namespace ZauberCMS.Core.Tests.Languages;

/// <summary>
/// ZA-801: a language's save and a dictionary item's save and delete wrote their audit row in a save of its own before
/// the change (AGENTS.md rule 5, as ZA-800 was for redirects), so a change a save hook stopped, or one that failed,
/// still read as done in the audit. The row is staged with the change and written by its one save. Runs on SQLite here
/// and on PostgreSQL and SQL Server in the classes at the end.
/// </summary>
public class LanguageAuditTests : IAsyncLifetime
{
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private TestSite _site = null!;

    public async ValueTask InitializeAsync() => _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task ZA801_a_vetoed_language_save_writes_no_audit_row()
    {
        var german = await SaveLanguageAsync("de-DE");
        Assert.True(german.Success, TestSite.Describe(german.Messages));
        var auditsBefore = await AuditCountAsync();

        using (var recorder = SaveHookRecorder.Start())
        {
            recorder.Veto = (row, _) => row is Language;
            Assert.False((await SaveLanguageAsync("fr-FR")).Success);
            Assert.False((await SaveLanguageAsync("de-AT", german.Entity!.Id)).Success);
        }

        Assert.Equal(auditsBefore, await AuditCountAsync());
        Assert.Equal(["de-DE"], await _site.QueryDatabaseAsync(db =>
            db.Languages.Select(x => x.LanguageIsoCode).ToListAsync(Ct)));

        // Not vetoed, the save writes its row with the change
        Assert.True((await SaveLanguageAsync("fr-FR")).Success);
        Assert.Equal(auditsBefore + 1, await AuditCountAsync());
        Assert.True(await HasAuditAsync("test-admin Created Language (French (France))"));
    }

    [Fact]
    public async Task ZA801_a_vetoed_dictionary_save_writes_no_audit_row()
    {
        var auditsBefore = await AuditCountAsync();

        using (var recorder = SaveHookRecorder.Start())
        {
            recorder.Veto = (row, _) => row is LanguageDictionary;
            Assert.False((await SaveDictionaryItemAsync(new LanguageDictionary { Key = "Header.Title" })).Success);
        }

        Assert.Equal(auditsBefore, await AuditCountAsync());
        Assert.False(await _site.QueryDatabaseAsync(db => db.LanguageDictionaries.AnyAsync(Ct)));

        Assert.True((await SaveDictionaryItemAsync(new LanguageDictionary { Key = "Header.Title" })).Success);
        Assert.Equal(auditsBefore + 1, await AuditCountAsync());
        Assert.True(await HasAuditAsync("test-admin Updated Language Dictionary (Header.Title)"));
    }

    [Fact]
    public async Task ZA801_a_vetoed_dictionary_delete_writes_no_audit_row()
    {
        var item = new LanguageDictionary { Key = "Header.Title" };
        Assert.True((await SaveDictionaryItemAsync(item)).Success);
        var auditsBefore = await AuditCountAsync();

        using (var recorder = SaveHookRecorder.Start())
        {
            recorder.Veto = (row, state) => row is LanguageDictionary && state == EntityState.Deleted;
            Assert.False((await DeleteDictionaryItemAsync(item.Id)).Success);
        }

        Assert.Equal(auditsBefore, await AuditCountAsync());
        Assert.True(await _site.QueryDatabaseAsync(db => db.LanguageDictionaries.AnyAsync(x => x.Id == item.Id, Ct)));

        Assert.True((await DeleteDictionaryItemAsync(item.Id)).Success);
        Assert.Equal(auditsBefore + 1, await AuditCountAsync());
        Assert.True(await HasAuditAsync("test-admin Deleted Language Dictionary (Header.Title)"));
    }

    [Fact]
    public async Task ZA801_a_hook_that_refuses_the_audit_row_stops_the_change_it_belongs_to()
    {
        // One change: the row is written by the save that writes the language, so a veto on either stops both
        using var recorder = SaveHookRecorder.Start();
        recorder.Veto = (row, _) => row is ZauberCMS.Core.Audit.Models.Audit;

        Assert.False((await SaveLanguageAsync("de-DE")).Success);
        Assert.False((await SaveDictionaryItemAsync(new LanguageDictionary { Key = "Header.Title" })).Success);

        Assert.False(await _site.QueryDatabaseAsync(db => db.Languages.AnyAsync(Ct)));
        Assert.False(await _site.QueryDatabaseAsync(db => db.LanguageDictionaries.AnyAsync(Ct)));
    }

    private Task<int> AuditCountAsync() => _site.QueryDatabaseAsync(db => db.Audits.CountAsync(Ct));

    private Task<bool> HasAuditAsync(string description) =>
        _site.QueryDatabaseAsync(db => db.Audits.AnyAsync(a => a.Description == description, Ct));

    private async Task<HandlerResult<Language>> SaveLanguageAsync(string culture, Guid? id = null)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ILanguageService>().SaveLanguageAsync(
            new SaveLanguageParameters { CultureInfo = new CultureInfo(culture), Id = id }, Ct);
    }

    private async Task<HandlerResult<LanguageDictionary>> SaveDictionaryItemAsync(LanguageDictionary item)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ILanguageService>()
            .SaveLanguageDictionaryAsync(new SaveLanguageDictionaryParameters { LanguageDictionary = item }, Ct);
    }

    private async Task<HandlerResult<LanguageDictionary?>> DeleteDictionaryItemAsync(Guid id)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ILanguageService>()
            .DeleteLanguageDictionaryAsync(new DeleteLanguageDictionaryParameters { Id = id }, Ct);
    }
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class LanguageAuditTestsOnPostgreSql : LanguageAuditTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class LanguageAuditTestsOnSqlServer : LanguageAuditTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
