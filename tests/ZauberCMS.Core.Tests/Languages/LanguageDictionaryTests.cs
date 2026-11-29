using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Languages.Interfaces;
using ZauberCMS.Core.Languages.Models;
using ZauberCMS.Core.Extensions;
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

    // ZA-584: a text in a language deleted since the panel opened was refused by the database's foreign key after the
    // item was saved (half written, with the database's message); it is left out
    [Fact]
    public async Task ZA584_a_text_in_a_language_that_is_gone_is_left_out_and_the_item_and_its_other_texts_are_saved()
    {
        var language = await LanguageAsync("en-GB");
        var item = new LanguageDictionary { Key = "Header.Title" };
        item.Texts.Add(new LanguageText { LanguageDictionaryId = item.Id, LanguageId = language.Id, Value = "Title" });
        item.Texts.Add(new LanguageText { LanguageDictionaryId = item.Id, LanguageId = Guid.NewGuid(), Value = "Gone" });

        var saved = await SaveAsync(item);

        Assert.True(saved.Success, TestSite.Describe(saved.Messages));
        Assert.Equal("Title", Assert.Single(await _site.QueryDatabaseAsync(db => db.LanguageTexts.Select(x => x.Value).ToListAsync(Ct))));
    }

    // ZP-041 (D280): one rule for a key, as Umbraco's dictionary has: unique in any case (D203) and found in any case
    [Fact]
    public async Task ZP041_a_view_finds_a_dictionary_item_by_its_key_in_any_case_and_the_key_is_stored_as_typed()
    {
        var language = await LanguageAsync("en-GB");
        var item = new LanguageDictionary { Key = "Header.Welcome" };
        item.Texts.Add(new LanguageText { LanguageDictionaryId = item.Id, LanguageId = language.Id, Value = "Welcome" });
        Assert.True((await SaveAsync(item)).Success);

        var keys = await AllKeysAsync();

        Assert.Equal("Welcome", keys["en-GB"].Get("header.welcome"));
        Assert.Equal("Welcome", keys["en-gb"].Get("HEADER.WELCOME"));
        Assert.Equal("Missing.Key", keys["en-GB"].Get("Missing.Key")); // a missing item shows its key, as before
        Assert.Equal("Header.Welcome",
            await _site.QueryDatabaseAsync(db => db.LanguageDictionaries.Select(x => x.Key).SingleAsync(Ct)));
    }

    [Fact]
    public async Task ZP041_a_key_stored_with_spaces_round_it_is_found_without_them()
    {
        var language = await LanguageAsync("en-GB");
        // Saved before the save trimmed keys (D203)
        await _site.QueryDatabaseAsync(async db =>
        {
            var item = new LanguageDictionary { Key = " Footer.Copyright " };
            db.LanguageDictionaries.Add(item);
            db.LanguageTexts.Add(new LanguageText { LanguageDictionaryId = item.Id, LanguageId = language.Id, Value = "©" });
            return await db.SaveChangesAsync(Ct);
        });

        Assert.Equal("©", (await AllKeysAsync())["en-GB"].Get("footer.copyright"));
    }

    [Fact]
    public async Task ZP041_of_two_keys_stored_before_D203_that_differ_only_in_case_the_same_one_is_found_every_time()
    {
        var language = await LanguageAsync("en-GB");
        // Saved before the save refused a key in any case: the one with capitals first is found
        await _site.QueryDatabaseAsync(async db =>
        {
            foreach (var (key, value) in new[] { ("header.title", "lower"), ("Header.Title", "capital") })
            {
                var item = new LanguageDictionary { Key = key };
                db.LanguageDictionaries.Add(item);
                db.LanguageTexts.Add(new LanguageText { LanguageDictionaryId = item.Id, LanguageId = language.Id, Value = value });
            }

            return await db.SaveChangesAsync(Ct);
        });

        Assert.Equal("capital", (await AllKeysAsync())["en-GB"].Get("HEADER.TITLE"));
    }

    // ZP-120 (D310): the text has no index of its own, as Umbraco's has none, so its column's 1,000 characters hold on
    // every database. The index held it to 850 on SQL Server and 2,688 bytes of UTF-8 on PostgreSQL (896 Chinese
    // characters); a save there was refused (D281), and failed in the database before that.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ZP120_a_dictionary_text_of_1000_characters_is_saved_and_found_by_its_key_in_any_case(bool chinese)
    {
        var language = await LanguageAsync("en-GB");
        // Random, so PostgreSQL cannot compress them below its index entry
        var random = new Random(120);
        var text = chinese
            ? new string([.. Enumerable.Range(0, 1000).Select(_ => (char)random.Next(0x4E00, 0x9FA5))])
            : new string([.. Enumerable.Range(0, 1000).Select(_ => (char)random.Next('a', 'z' + 1))]);
        var item = new LanguageDictionary { Key = "Footer.Legal" };
        item.Texts.Add(new LanguageText { LanguageDictionaryId = item.Id, LanguageId = language.Id, Value = text });

        var saved = await SaveAsync(item);

        Assert.True(saved.Success, TestSite.Describe(saved.Messages));
        Assert.Equal(text, await _site.QueryDatabaseAsync(db => db.LanguageTexts.Select(x => x.Value).SingleAsync(Ct)));
        Assert.Equal(text, (await AllKeysAsync())["en-gb"].Get("footer.LEGAL"));
    }

    [Fact]
    public async Task ZP120_a_dictionary_text_of_1001_characters_is_refused_at_1000_on_every_database()
    {
        var language = await LanguageAsync("en-GB");
        var item = new LanguageDictionary { Key = "Footer.Legal" };
        item.Texts.Add(new LanguageText
            { LanguageDictionaryId = item.Id, LanguageId = language.Id, Value = new string('t', 1001) });

        var saved = await SaveAsync(item);

        Assert.False(saved.Success);
        // The D281 message under its language's box, with the column's length on SQL Server too (it said 850)
        Assert.Contains(saved.Messages, m => m.MessageType == ResultMessageType.Error &&
                                             m.Message == "LanguageText.Value is 1,001 characters long; it can be at most 1,000." &&
                                             m.Field == ZauberCMS.Core.Shared.Validation.ValidationFields.DictionaryText(language.Id));
        Assert.False(await _site.QueryDatabaseAsync(db => db.LanguageDictionaries.AnyAsync(Ct)));
    }

    private async Task<Language> LanguageAsync(string culture)
    {
        using var scope = _site.CreateScope();
        var saved = await scope.ServiceProvider.GetRequiredService<ILanguageService>().SaveLanguageAsync(
            new SaveLanguageParameters { CultureInfo = new System.Globalization.CultureInfo(culture) }, Ct);
        Assert.True(saved.Success, TestSite.Describe(saved.Messages));
        return saved.Entity!;
    }

    private async Task<Dictionary<string, Dictionary<string, string>>> AllKeysAsync()
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ILanguageService>()
            .GetCachedAllLanguageDictionariesAsync(new GetCachedAllLanguageDictionariesParameters(), Ct);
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
