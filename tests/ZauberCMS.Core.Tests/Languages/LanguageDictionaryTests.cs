using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Languages.Interfaces;
using ZauberCMS.Core.Languages.Models;
using ZauberCMS.Core.Languages.Parameters;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tests.Infrastructure;

namespace ZauberCMS.Core.Tests.Languages;

/// <summary>
/// ZA-319: a dictionary key could be created twice, and the site then used whichever item it met first. The save
/// refuses a key another item has, in any case, as Umbraco does; the item itself saves again under its own key.
/// </summary>
public class LanguageDictionaryTests : IAsyncLifetime
{
    /// <summary>Overridden by the PostgreSQL and SQL Server copies of this class at the end of the file.</summary>
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private TestSite _site = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task ZA319_a_second_dictionary_item_with_the_same_key_in_any_case_is_refused()
    {
        Assert.True((await SaveAsync(new LanguageDictionary { Key = "Footer.Copyright" })).Success);

        var again = await SaveAsync(new LanguageDictionary { Key = "footer.copyright" });

        Assert.False(again.Success);
        // Keyed to the Key box, so the panel shows it under it (Roadmap D230)
        Assert.Contains(again.Messages, m => m.MessageType == ResultMessageType.Error &&
                                             m.Message == "A dictionary item with the key footer.copyright already exists" &&
                                             m.Field == nameof(LanguageDictionary.Key));
        Assert.Equal(1, await _site.QueryDatabaseAsync(db => db.LanguageDictionaries.CountAsync(Ct)));
    }

    [Theory]
    [InlineData("Über.Uns", "über.uns")] // beyond ASCII: SQLite's LOWER() would not fold it
    [InlineData("Footer.Copyright", " footer.copyright ")]
    public async Task ZA319_a_key_differing_only_in_case_or_spaces_round_it_is_refused(string first, string second)
    {
        Assert.True((await SaveAsync(new LanguageDictionary { Key = first })).Success);

        Assert.False((await SaveAsync(new LanguageDictionary { Key = second })).Success);
        Assert.Equal(1, await _site.QueryDatabaseAsync(db => db.LanguageDictionaries.CountAsync(Ct)));
    }

    [Fact]
    public async Task ZA319_a_key_stored_with_spaces_round_it_still_counts()
    {
        // Saved before the save trimmed keys
        await _site.QueryDatabaseAsync(async db =>
        {
            db.LanguageDictionaries.Add(new LanguageDictionary { Key = " Footer.Copyright " });
            return await db.SaveChangesAsync(Ct);
        });

        Assert.False((await SaveAsync(new LanguageDictionary { Key = "footer.copyright" })).Success);
    }

    [Fact]
    public async Task ZA319_a_key_is_saved_without_spaces_round_it()
    {
        Assert.True((await SaveAsync(new LanguageDictionary { Key = " Header.Subtitle " })).Success);

        Assert.Equal("Header.Subtitle", await _site.QueryDatabaseAsync(db => db.LanguageDictionaries.Select(x => x.Key).SingleAsync(Ct)));
    }

    [Fact]
    public async Task ZA319_an_item_saves_again_under_its_own_key()
    {
        var item = new LanguageDictionary { Key = "Header.Title" };
        Assert.True((await SaveAsync(item)).Success);

        var again = await SaveAsync(new LanguageDictionary { Id = item.Id, Key = "Header.Title" });

        Assert.True(again.Success);
        Assert.Equal(1, await _site.QueryDatabaseAsync(db => db.LanguageDictionaries.CountAsync(Ct)));
    }

    private async Task<HandlerResult<LanguageDictionary>> SaveAsync(LanguageDictionary item)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ILanguageService>()
            .SaveLanguageDictionaryAsync(new SaveLanguageDictionaryParameters { LanguageDictionary = item }, Ct);
    }
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class LanguageDictionaryTestsOnPostgreSql : LanguageDictionaryTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class LanguageDictionaryTestsOnSqlServer : LanguageDictionaryTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
