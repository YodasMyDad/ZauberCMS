using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Data.Interfaces;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Languages.Interfaces;
using ZauberCMS.Core.Languages.Models;
using ZauberCMS.Core.Languages.Parameters;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tests.Infrastructure;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Core.Tests.Languages;

/// <summary>
/// ZA-548 (Roadmap D430): deleting a language that content used failed with the database's own words ("SQLite Error
/// 19: 'FOREIGN KEY constraint failed'"). A page here has one language of its own and is never a variant of another,
/// so, as Umbraco never deletes a node when a language goes, the delete is refused while a page or a domain has the
/// language, with a message that names them; the default language is refused, as Umbraco refuses it; otherwise the
/// language goes with its dictionary texts in one change, as Umbraco deletes its dictionary values.
/// </summary>
public class LanguageDeleteTests : IAsyncLifetime
{
    /// <summary>Overridden by the PostgreSQL and SQL Server copies of this class at the end of the file.</summary>
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private TestSite _site = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task ZA548_a_language_nothing_uses_is_deleted_with_its_dictionary_texts_in_one_change()
    {
        var german = await LanguageAsync("de-DE");
        var english = await LanguageAsync("en-GB");
        await DictionaryItemAsync("Header.Title", (german, "Titel"), (english, "Title"));
        await DictionaryItemAsync("Footer.Text", (german, "Fußzeile"));
        Assert.Equal("Titel", (await AllKeysAsync())["de-DE"]["Header.Title"]); // cached now

        var check = await CanDeleteAsync(german);
        Assert.True(check.Success, TestSite.Describe(check.Messages));
        Assert.Equal(2, check.Entity!.DictionaryTextCount);

        using var recorder = SaveHookRecorder.Start();
        var deleted = await DeleteAsync(german);

        Assert.True(deleted.Success, TestSite.Describe(deleted.Messages));
        Assert.False(await _site.QueryDatabaseAsync(db => db.Languages.AnyAsync(x => x.Id == german.Id, Ct)));
        // Its texts are gone; the items, and their text in the other language, stay
        Assert.Equal("Title", Assert.Single(await _site.QueryDatabaseAsync(db => db.LanguageTexts.Select(x => x.Value).ToListAsync(Ct))));
        Assert.Equal(2, await _site.QueryDatabaseAsync(db => db.LanguageDictionaries.CountAsync(Ct)));
        // Through the one change, so a site's save hooks see the texts go
        Assert.Equal(2, recorder.Before<LanguageText>(EntityState.Deleted).Count);
        // The cached dictionary no longer has the language
        Assert.False((await AllKeysAsync()).ContainsKey("de-DE"));
        // Its audit row was written by the same change
        Assert.Equal("test-admin Deleted Language (German (Germany))", Assert.Single(await DeleteAuditsAsync()));
    }

    [Fact]
    public async Task ZA548_a_language_a_page_has_is_refused_with_a_message_that_names_the_page_and_nothing_is_deleted()
    {
        var german = await LanguageAsync("de-DE");
        await DictionaryItemAsync("Header.Title", (german, "Titel"));
        var type = await _site.CreateContentTypeAsync("page");
        var home = await _site.CreateContentAsync(type, "Startseite");
        await SetLanguageAsync(home.Id, german.Id);

        var deleted = await DeleteAsync(german);

        Assert.False(deleted.Success);
        var message = Assert.Single(deleted.Messages);
        Assert.Equal(ResultMessageType.Error, message.MessageType);
        Assert.Equal("German (Germany) cannot be deleted: it is the language of the page Startseite. Choose another " +
                     "language in Culture and hostnames first.", message.Message);
        Assert.True(await _site.QueryDatabaseAsync(db => db.Languages.AnyAsync(x => x.Id == german.Id, Ct)));
        Assert.Equal(1, await _site.QueryDatabaseAsync(db => db.LanguageTexts.CountAsync(Ct)));

        // The question before the delete is refused the same way
        var check = await CanDeleteAsync(german);
        Assert.False(check.Success);
        Assert.Equal(message.Message, Assert.Single(check.Messages).Message);
        Assert.Equal(1, check.Entity!.PageCount);
        Assert.Equal(home.Id, Assert.Single(check.Entity.Pages).Id);
    }

    [Fact]
    public async Task ZA548_pages_in_the_recycle_bin_count_and_more_than_five_are_counted_after_the_first_names()
    {
        var german = await LanguageAsync("de-DE");
        var type = await _site.CreateContentTypeAsync("page");
        var names = new[] { "Alpha", "Bravo", "Charlie", "Delta", "Echo", "Foxtrot", "Golf" };
        var pages = new List<ContentItem>();
        foreach (var name in names)
        {
            var page = await _site.CreateContentAsync(type, name);
            await SetLanguageAsync(page.Id, german.Id);
            pages.Add(page);
        }

        // Alpha is in the recycle bin: it is still a page in the language, listed after those outside the bin
        await _site.QueryDatabaseAsync(async db =>
        {
            var alpha = await db.Contents.SingleAsync(x => x.Id == pages[0].Id, Ct);
            alpha.Deleted = true;
            return await db.SaveChangesAsync(Ct);
        });

        var check = await CanDeleteAsync(german);

        Assert.False(check.Success);
        Assert.Equal(7, check.Entity!.PageCount);
        Assert.Equal("Bravo, Charlie, Delta, Echo, Foxtrot", string.Join(", ", check.Entity.Pages.Select(p => p.Name)));
        Assert.Equal(1, check.Entity.RecycleBinPageCount);
        // Culture and hostnames is not in the recycle bin's menu: the message says what keeps the language there
        Assert.Equal("German (Germany) cannot be deleted: it is the language of 7 pages (Bravo, Charlie, Delta, Echo, " +
                     "Foxtrot and 2 more). Choose another language in Culture and hostnames first; a page in the recycle " +
                     "bin keeps it until it is deleted from the bin.",
            Assert.Single(check.Messages).Message);

        // With only the one in the recycle bin left, it says so
        await _site.QueryDatabaseAsync(async db =>
        {
            foreach (var page in await db.Contents.Where(x => x.Id != pages[0].Id && x.LanguageId == german.Id).ToListAsync(Ct))
            {
                page.LanguageId = null;
            }

            return await db.SaveChangesAsync(Ct);
        });
        Assert.Equal("German (Germany) cannot be deleted: it is the language of the page Alpha (in the recycle bin). " +
                     "Choose another language in Culture and hostnames first; a page in the recycle bin keeps it until it " +
                     "is deleted from the bin.",
            Assert.Single((await DeleteAsync(german)).Messages).Message);
    }

    [Fact]
    public async Task ZA548_a_language_a_domain_has_is_refused_and_the_domain_is_kept()
    {
        var german = await LanguageAsync("de-DE");
        var type = await _site.CreateContentTypeAsync("page");
        var home = await _site.CreateContentAsync(type, "Home");
        await _site.QueryDatabaseAsync(async db =>
        {
            db.Domains.Add(new Domain { Url = "example.de", ContentId = home.Id, LanguageId = german.Id });
            return await db.SaveChangesAsync(Ct);
        });

        var deleted = await DeleteAsync(german);

        Assert.False(deleted.Success);
        Assert.Equal("German (Germany) cannot be deleted: it is the language of the domain example.de. Choose another " +
                     "language in Culture and hostnames first.", Assert.Single(deleted.Messages).Message);
        Assert.Equal(1, await _site.QueryDatabaseAsync(db => db.Domains.CountAsync(Ct)));

        // A page and a domain: both are named
        await SetLanguageAsync(home.Id, german.Id);
        Assert.Equal("German (Germany) cannot be deleted: it is the language of the page Home and the domain " +
                     "example.de. Choose another language in Culture and hostnames first.",
            Assert.Single((await DeleteAsync(german)).Messages).Message);
    }

    [Fact]
    public async Task D430_the_site_s_default_language_is_refused()
    {
        var german = await LanguageAsync("de-DE");
        await SetDefaultLanguageAsync("de-de"); // a culture's name in any case

        var deleted = await DeleteAsync(german);

        Assert.False(deleted.Success);
        Assert.Equal("German (Germany) is the site's default language, so it cannot be deleted. Choose another default " +
                     "language in Global settings first.", Assert.Single(deleted.Messages).Message);
        Assert.True((await CanDeleteAsync(german)).Entity!.IsDefaultLanguage);
        Assert.True(await _site.QueryDatabaseAsync(db => db.Languages.AnyAsync(x => x.Id == german.Id, Ct)));
    }

    [Fact]
    public async Task D430_with_no_default_language_set_the_admin_default_language_is_the_default()
    {
        // The test site's Zauber:AdminDefaultLanguage is en-US: the language of pages that have none
        var american = await LanguageAsync("en-US");
        var german = await LanguageAsync("de-DE");

        Assert.False((await DeleteAsync(american)).Success);
        Assert.True((await DeleteAsync(german)).Success);
    }

    // ZA-583 (older): a language's culture changed in place (en-GB to en-AU) is still the one its pages, domains and
    // texts point at by id; what holds it by its code follows: the default language setting and the cached dictionary
    [Fact]
    public async Task ZA583_a_language_whose_culture_changes_stays_the_default_and_its_texts_are_found_by_the_new_code()
    {
        var british = await LanguageAsync("en-GB");
        await DictionaryItemAsync("Header.Title", (british, "Colour"));
        await SetDefaultLanguageAsync("en-GB");
        Assert.Equal("Colour", (await AllKeysAsync())["en-GB"]["Header.Title"]); // cached now

        using (var scope = _site.CreateScope())
        {
            var saved = await scope.ServiceProvider.GetRequiredService<ILanguageService>().SaveLanguageAsync(
                new SaveLanguageParameters { Id = british.Id, CultureInfo = new CultureInfo("en-AU") }, Ct);
            Assert.True(saved.Success, TestSite.Describe(saved.Messages));
        }

        using (var scope = _site.CreateScope())
        {
            Assert.Equal("en-AU", (await scope.ServiceProvider.GetRequiredService<IDataService>().GetGlobalSettings()).DefaultLanguage);
        }

        var keys = await AllKeysAsync();
        Assert.Equal("Colour", keys["en-AU"]["Header.Title"]);
        Assert.False(keys.ContainsKey("en-GB"));
        // Still the default: it cannot be deleted
        Assert.True((await CanDeleteAsync(british)).Entity!.IsDefaultLanguage);
    }

    [Fact]
    public async Task D430_a_language_that_is_not_there_is_not_found()
    {
        var missing = new Language { Id = Guid.NewGuid(), LanguageCultureName = "Gone" };

        var deleted = await DeleteAsync(missing);
        var check = await CanDeleteAsync(missing);

        Assert.False(deleted.Success);
        Assert.Equal("Language not found", Assert.Single(deleted.Messages).Message);
        Assert.False(check.Success);
        Assert.Null(check.Entity);
    }

    [Fact]
    public async Task ZA548_a_page_given_the_language_while_it_is_deleted_is_named_not_the_database_s_error()
    {
        var german = await LanguageAsync("de-DE");
        await DictionaryItemAsync("Header.Title", (german, "Titel"));
        var type = await _site.CreateContentTypeAsync("page");
        var home = await _site.CreateContentAsync(type, "Home");

        // Between the check and the save another editor gives the page the language: the save fails on the page's
        // foreign key
        using var recorder = SaveHookRecorder.Start();
        var given = false;
        recorder.Veto = (row, state) =>
        {
            if (!given && row is LanguageText && state == EntityState.Deleted)
            {
                given = true;
                SetLanguageAsync(home.Id, german.Id).GetAwaiter().GetResult();
            }

            return false;
        };

        var deleted = await DeleteAsync(german);

        Assert.True(given);
        Assert.False(deleted.Success);
        Assert.Equal("German (Germany) cannot be deleted: it is the language of the page Home. Choose another language " +
                     "in Culture and hostnames first.", Assert.Single(deleted.Messages).Message);
        Assert.True(await _site.QueryDatabaseAsync(db => db.Languages.AnyAsync(x => x.Id == german.Id, Ct)));
        Assert.Equal(1, await _site.QueryDatabaseAsync(db => db.LanguageTexts.CountAsync(Ct)));
        // The audit row was part of the change that failed
        Assert.Empty(await DeleteAuditsAsync());
    }

    [Fact]
    public async Task ZA548_any_other_failure_of_the_save_is_told_in_words_not_with_the_exception_s_text()
    {
        var german = await LanguageAsync("de-DE");
        await DictionaryItemAsync("Header.Title", (german, "Titel"));
        using var recorder = SaveHookRecorder.Start();
        recorder.Veto = (_, _) => throw new InvalidOperationException("SQLite Error 19: 'something the database said'");

        var deleted = await DeleteAsync(german);

        Assert.False(deleted.Success);
        Assert.Equal("German (Germany) could not be deleted. The reason is in the site's log.",
            Assert.Single(deleted.Messages).Message);
        Assert.True(await _site.QueryDatabaseAsync(db => db.Languages.AnyAsync(x => x.Id == german.Id, Ct)));
    }

    [Fact]
    public async Task D430_a_save_hook_that_refuses_a_text_stops_the_whole_delete()
    {
        var german = await LanguageAsync("de-DE");
        await DictionaryItemAsync("Header.Title", (german, "Titel"));
        using var recorder = SaveHookRecorder.Start();
        recorder.Veto = (row, state) => row is LanguageText && state == EntityState.Deleted;

        var deleted = await DeleteAsync(german);

        Assert.False(deleted.Success);
        // The hook's own message, not replaced
        Assert.Equal("Save was purposely abandoned", Assert.Single(deleted.Messages).Message);
        Assert.True(await _site.QueryDatabaseAsync(db => db.Languages.AnyAsync(x => x.Id == german.Id, Ct)));
        Assert.Equal(1, await _site.QueryDatabaseAsync(db => db.LanguageTexts.CountAsync(Ct)));
        Assert.Empty(await DeleteAuditsAsync());
    }

    private async Task<Language> LanguageAsync(string culture)
    {
        using var scope = _site.CreateScope();
        var saved = await scope.ServiceProvider.GetRequiredService<ILanguageService>().SaveLanguageAsync(
            new SaveLanguageParameters { CultureInfo = new CultureInfo(culture) }, Ct);
        Assert.True(saved.Success, TestSite.Describe(saved.Messages));
        return saved.Entity!;
    }

    private async Task DictionaryItemAsync(string key, params (Language Language, string Value)[] texts)
    {
        var item = new LanguageDictionary { Key = key };
        foreach (var (language, value) in texts)
        {
            item.Texts.Add(new LanguageText { LanguageDictionaryId = item.Id, LanguageId = language.Id, Value = value });
        }

        using var scope = _site.CreateScope();
        var saved = await scope.ServiceProvider.GetRequiredService<ILanguageService>()
            .SaveLanguageDictionaryAsync(new SaveLanguageDictionaryParameters { LanguageDictionary = item }, Ct);
        Assert.True(saved.Success, TestSite.Describe(saved.Messages));
    }

    private Task<int> SetLanguageAsync(Guid contentId, Guid languageId) => _site.QueryDatabaseAsync(async db =>
    {
        var content = await db.Contents.SingleAsync(x => x.Id == contentId, Ct);
        content.LanguageId = languageId;
        return await db.SaveChangesAsync(Ct);
    });

    private async Task SetDefaultLanguageAsync(string culture)
    {
        using var scope = _site.CreateScope();
        var dataService = scope.ServiceProvider.GetRequiredService<IDataService>();
        var settings = await dataService.GetGlobalSettings();
        settings.DefaultLanguage = culture;
        Assert.True(await dataService.SaveGlobalSettings(settings));
    }

    private Task<List<string>> DeleteAuditsAsync() => _site.QueryDatabaseAsync(db => db.Audits
        .Where(a => a.Description != null && a.Description.Contains("Deleted Language"))
        .Select(a => a.Description ?? string.Empty)
        .ToListAsync(Ct));

    private async Task<Dictionary<string, Dictionary<string, string>>> AllKeysAsync()
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ILanguageService>()
            .GetCachedAllLanguageDictionariesAsync(new GetCachedAllLanguageDictionariesParameters(), Ct);
    }

    private async Task<HandlerResult<Language?>> DeleteAsync(Language language)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ILanguageService>()
            .DeleteLanguageAsync(new DeleteLanguageParameters { Id = language.Id }, Ct);
    }

    private async Task<HandlerResult<LanguageUsage>> CanDeleteAsync(Language language)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ILanguageService>()
            .CanDeleteLanguageAsync(new DeleteLanguageParameters { Id = language.Id }, Ct);
    }
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class LanguageDeleteTestsOnPostgreSql : LanguageDeleteTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class LanguageDeleteTestsOnSqlServer : LanguageDeleteTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
