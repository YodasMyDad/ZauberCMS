using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Content.Services;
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
/// ZA-585: a page's language set to a language deleted meanwhile (Culture &amp; Domains open while another admin
/// deleted it) failed with the database's message, and a version restored with a block whose snapshot had such a
/// language failed the same way. The save refuses it under the language box, keyed <c>LanguageId</c> (Roadmap D230);
/// the restore keeps the block's own language. ZP-270 (Roadmap D450): the Languages list reads what uses each of its
/// languages in one grouped query per kind.
/// </summary>
public class ContentLanguageTests : IAsyncLifetime
{
    /// <summary>Overridden by the PostgreSQL and SQL Server copies of this class at the end of the file.</summary>
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private TestSite _site = null!;

    public async ValueTask InitializeAsync() => _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task ZA585_culture_and_domains_with_a_language_deleted_meanwhile_is_refused_under_the_language_box()
    {
        var german = await LanguageAsync("de-DE");
        var page = await _site.CreateContentAsync(await _site.CreateContentTypeAsync("page"), "Startseite");
        var opened = await LoadAsync(page.Id);
        // Another admin deletes the language while the panel is open
        Assert.True((await DeleteLanguageAsync(german)).Success);

        opened.LanguageId = german.Id;
        var saved = await WithContentService(s => s.SaveContentAsync(
            new SaveContentParameters { Content = opened, ExcludePropertyData = true }, Ct));

        Assert.False(saved.Success);
        var message = Assert.Single(saved.Messages);
        Assert.Equal(("Language not found", ResultMessageType.Error, nameof(ContentItem.LanguageId)),
            (message.Message, message.MessageType, message.Field));
        Assert.Null((await LoadAsync(page.Id)).LanguageId);
    }

    [Fact]
    public async Task ZA585_a_copy_older_than_the_stored_page_is_refused_as_changed_by_someone_else_whatever_its_language()
    {
        var german = await LanguageAsync("de-DE");
        var page = await _site.CreateContentAsync(await _site.CreateContentTypeAsync("page"), "Startseite");
        var stale = await LoadAsync(page.Id);
        // Someone else saves the page, then the language goes
        var current = await LoadAsync(page.Id);
        current.Name = "Home";
        Assert.True((await WithContentService(s => s.SaveContentAsync(
            new SaveContentParameters { Content = current, ExcludePropertyData = true }, Ct))).Success);
        Assert.True((await DeleteLanguageAsync(german)).Success);

        stale.LanguageId = german.Id;
        var saved = await WithContentService(s => s.SaveContentAsync(
            new SaveContentParameters { Content = stale, ExcludePropertyData = true }, Ct));

        Assert.False(saved.Success);
        // The reason that holds: the copy is out of date
        Assert.Equal(TestText.Localizer["shared_changedBySomeoneElse"].Value, Assert.Single(saved.Messages).Message);
    }

    [Fact]
    public async Task ZA585_the_editor_s_save_of_a_page_and_its_blocks_refuses_a_language_that_is_not_one()
    {
        var page = await _site.CreateContentAsync(await _site.CreateContentTypeAsync("page"), "Home");
        var opened = await LoadAsync(page.Id);
        opened.LanguageId = Guid.NewGuid();

        var saved = await WithContentService(s => s.SaveContentAsync(new SaveContentParameters { Content = opened }, Ct));

        Assert.False(saved.Success);
        Assert.Equal(nameof(ContentItem.LanguageId), Assert.Single(saved.Messages).Field);
    }

    [Fact]
    public async Task ZA585_a_language_that_is_one_is_saved_and_kept_by_a_later_save()
    {
        var german = await LanguageAsync("de-DE");
        var page = await _site.CreateContentAsync(await _site.CreateContentTypeAsync("page"), "Startseite");
        var opened = await LoadAsync(page.Id);
        opened.LanguageId = german.Id;
        var saved = await WithContentService(s => s.SaveContentAsync(
            new SaveContentParameters { Content = opened, ExcludePropertyData = true }, Ct));
        Assert.True(saved.Success, TestSite.Describe(saved.Messages));

        var again = await LoadAsync(page.Id);
        again.Name = "Startseite (neu)";
        var savedAgain = await WithContentService(s => s.SaveContentAsync(new SaveContentParameters { Content = again }, Ct));

        Assert.True(savedAgain.Success, TestSite.Describe(savedAgain.Messages));
        Assert.Equal(german.Id, (await LoadAsync(page.Id)).LanguageId);
    }

    // A published page gets the version as its draft (RV-26), live once published; an unpublished one on its row
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ZA585_a_version_whose_block_had_a_language_deleted_since_is_restored_and_the_block_keeps_its_own(
        bool published)
    {
        var german = await LanguageAsync("de-DE");
        var pageType = await CreateTypeAsync("languagePage", isElementType: false, BlockList("blocks"));
        var blockType = await CreateTypeAsync("languageBlock", isElementType: true, TextBox("text"));
        var block = new ContentItem
        {
            Name = "v1", ContentTypeId = blockType.Id, ContentTypeAlias = blockType.Alias, IsNestedContent = true,
            Published = true, LanguageId = german.Id
        };
        AddValue(block, blockType, "text", "v1");
        var page = new ContentItem
        {
            Name = "Page", ContentTypeId = pageType.Id, ContentTypeAlias = pageType.Alias, IsRootContent = true,
            Published = published
        };
        AddValue(page, pageType, "blocks", JsonSerializer.Serialize(new[] { block.Id }));
        var created = await WithContentService(s => s.SaveContentAsync(
            new SaveContentParameters { Content = page, Blocks = [block] }, Ct));
        Assert.True(created.Success, TestSite.Describe(created.Messages));
        var version = Assert.Single((await WithVersioningService(s => s.GetContentVersionsAsync(
            new QueryContentVersionsParameters { ContentId = page.Id }, Ct))).Items);
        Assert.Equal(german.Id, Assert.Single(version.BlockListSnapshots).ContentSnapshot.LanguageId);

        // The block gets no language of its own, and the language goes
        await _site.QueryDatabaseAsync(async db =>
        {
            var stored = await db.Contents.SingleAsync(c => c.Id == block.Id, Ct);
            stored.LanguageId = null;
            return await db.SaveChangesAsync(Ct);
        });
        Assert.True((await DeleteLanguageAsync(german)).Success);

        var restored = await WithVersioningService(s => s.PublishVersionAsync(
            new PublishContentVersionParameters { VersionId = version.Id }, Ct));

        Assert.True(restored.Success, TestSite.Describe(restored.Messages));
        if (published)
        {
            await _site.PublishSavedAsync(page.Id);
        }

        var rows = await _site.QueryDatabaseAsync(db => db.Contents.AsNoTracking()
            .Where(c => c.Id == block.Id || c.Id == page.Id).ToDictionaryAsync(c => c.Id, Ct));
        Assert.Null(rows[block.Id].LanguageId);
        Assert.Null(rows[page.Id].LanguageId);
        Assert.Equal("v1", rows[block.Id].Name);
    }

    // A published page gets the version as its draft (RV-26), live once published; an unpublished one on its row
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ZA603_a_version_whose_block_s_element_type_was_deleted_is_restored_without_that_block(bool published)
    {
        var pageType = await CreateTypeAsync("restorePage", isElementType: false, BlockList("blocks"));
        var blockType = await CreateTypeAsync("goneBlock", isElementType: true, TextBox("text"), BlockList("inner"));
        var keptType = await CreateTypeAsync("keptBlock", isElementType: true, TextBox("text"));
        var gone = new ContentItem
        {
            Name = "Gone block", ContentTypeId = blockType.Id, ContentTypeAlias = blockType.Alias,
            IsNestedContent = true, Published = true
        };
        var inside = new ContentItem
        {
            Name = "Inside", ContentTypeId = keptType.Id, ContentTypeAlias = keptType.Alias,
            IsNestedContent = true, Published = true, ParentId = gone.Id
        };
        AddValue(inside, keptType, "text", "nested");
        AddValue(gone, blockType, "text", "old");
        AddValue(gone, blockType, "inner", JsonSerializer.Serialize(new[] { inside.Id }));
        var kept = new ContentItem
        {
            Name = "Kept block", ContentTypeId = keptType.Id, ContentTypeAlias = keptType.Alias,
            IsNestedContent = true, Published = true
        };
        AddValue(kept, keptType, "text", "stays");
        var page = new ContentItem
        {
            Name = "Page v1", ContentTypeId = pageType.Id, ContentTypeAlias = pageType.Alias, IsRootContent = true,
            Published = published
        };
        AddValue(page, pageType, "blocks", JsonSerializer.Serialize(new[] { gone.Id, kept.Id }));
        var created = await WithContentService(s => s.SaveContentAsync(
            new SaveContentParameters { Content = page, Blocks = [gone, inside, kept] }, Ct));
        Assert.True(created.Success, TestSite.Describe(created.Messages));
        var version = Assert.Single((await WithVersioningService(s => s.GetContentVersionsAsync(
            new QueryContentVersionsParameters { ContentId = page.Id }, Ct))).Items);

        // The block is taken off the page, then its element type is deleted (it can go once nothing points at it)
        var current = await LoadAsync(page.Id);
        current.Name = "Page v2";
        current.PropertyData.Single(p => p.Alias == "blocks").Value = JsonSerializer.Serialize(new[] { kept.Id });
        var saved = await WithContentService(s => s.SaveContentAsync(
            new SaveContentParameters { Content = current, Blocks = [kept] }, Ct));
        Assert.True(saved.Success, TestSite.Describe(saved.Messages));
        var deleted = await WithContentService(s => s.DeleteContentTypeAsync(
            new DeleteContentTypeParameters { ContentTypeId = blockType.Id }, Ct));
        Assert.True(deleted.Success, TestSite.Describe(deleted.Messages));
        Assert.False(await _site.QueryDatabaseAsync(db => db.Contents.AnyAsync(c => c.Id == gone.Id || c.Id == inside.Id, Ct)));

        var restored = await WithVersioningService(s => s.PublishVersionAsync(
            new PublishContentVersionParameters { VersionId = version.Id }, Ct));

        Assert.True(restored.Success, TestSite.Describe(restored.Messages));
        Assert.Contains(restored.Messages, m => m.Message.Contains("Gone block", StringComparison.Ordinal) &&
                                                m.Message.Contains("goneBlock", StringComparison.Ordinal));
        if (published)
        {
            Assert.Equal("Page v2", (await LoadAsync(page.Id)).Name);
            await _site.PublishSavedAsync(page.Id);
        }

        var rows = await _site.QueryDatabaseAsync(db => db.Contents.AsNoTracking()
            .Include(c => c.PropertyData)
            .Where(c => c.Id == page.Id || c.Id == kept.Id || c.Id == gone.Id || c.Id == inside.Id)
            .ToDictionaryAsync(c => c.Id, Ct));
        Assert.False(rows.ContainsKey(gone.Id));
        Assert.False(rows.ContainsKey(inside.Id));
        Assert.Equal("Page v1", rows[page.Id].Name);
        Assert.Equal("Kept block", rows[kept.Id].Name);
        var blockList = rows[page.Id].PropertyData.Single(p => p.Alias == "blocks").Value;
        Assert.DoesNotContain(gone.Id.ToString(), blockList, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(kept.Id.ToString(), blockList, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ZP270_the_list_reads_the_default_language_and_what_uses_each_of_its_languages()
    {
        var english = await LanguageAsync("en-US"); // Zauber:AdminDefaultLanguage, with no default in Global Settings
        var german = await LanguageAsync("de-DE");
        var french = await LanguageAsync("fr-FR");
        var type = await _site.CreateContentTypeAsync("page");
        var home = await _site.CreateContentAsync(type, "Startseite");
        var about = await _site.CreateContentAsync(type, "Über uns", home.Id);
        var binned = await _site.CreateContentAsync(type, "Alt", home.Id);
        await _site.QueryDatabaseAsync(async db =>
        {
            foreach (var content in await db.Contents.Where(c => c.Id == home.Id || c.Id == about.Id || c.Id == binned.Id)
                         .ToListAsync(Ct))
            {
                content.LanguageId = german.Id;
                content.Deleted = content.Id == binned.Id;
            }

            db.Domains.Add(new Domain { ContentId = home.Id, LanguageId = german.Id, Url = "example.de" });
            db.Domains.Add(new Domain { ContentId = home.Id, LanguageId = french.Id, Url = "example.fr" });
            return await db.SaveChangesAsync(Ct);
        });
        await DictionaryItemAsync("Header.Title", (german, "Titel"), (english, "Title"));
        await DictionaryItemAsync("Footer.Text", (german, "Fußzeile"));

        var usage = await WithLanguageService(s => s.GetLanguageUsagesAsync(new GetLanguageUsagesParameters
        {
            LanguageIds = [english.Id, german.Id, french.Id, Guid.NewGuid()]
        }, Ct));

        Assert.Equal(3, usage.Count);
        Assert.Equal((true, 0, 0, 0, 1), Counts(usage[english.Id]));
        Assert.Equal((false, 3, 1, 1, 2), Counts(usage[german.Id]));
        Assert.Equal((false, 0, 0, 1, 0), Counts(usage[french.Id]));
        // The counts only: the delete's check names them
        Assert.Empty(usage[german.Id].Pages);
        Assert.Empty(usage[german.Id].DomainUrls);
        Assert.Empty(await WithLanguageService(s => s.GetLanguageUsagesAsync(new GetLanguageUsagesParameters(), Ct)));

        // Global Settings' default wins over the configured one
        using (var scope = _site.CreateScope())
        {
            var dataService = scope.ServiceProvider.GetRequiredService<IDataService>();
            var settings = await dataService.GetGlobalSettings();
            settings.DefaultLanguage = "de-DE";
            Assert.True(await dataService.SaveGlobalSettings(settings));
        }

        var withDefault = await WithLanguageService(s => s.GetLanguageUsagesAsync(new GetLanguageUsagesParameters
        {
            LanguageIds = [english.Id, german.Id]
        }, Ct));
        Assert.False(withDefault[english.Id].IsDefaultLanguage);
        Assert.True(withDefault[german.Id].IsDefaultLanguage);
    }

    private static (bool Default, int Pages, int InRecycleBin, int Domains, int Texts) Counts(LanguageUsage usage) =>
        (usage.IsDefaultLanguage, usage.PageCount, usage.RecycleBinPageCount, usage.DomainCount, usage.DictionaryTextCount);

    private async Task<Language> LanguageAsync(string culture)
    {
        var saved = await WithLanguageService(s => s.SaveLanguageAsync(
            new SaveLanguageParameters { CultureInfo = new CultureInfo(culture) }, Ct));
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

        var saved = await WithLanguageService(s => s.SaveLanguageDictionaryAsync(
            new SaveLanguageDictionaryParameters { LanguageDictionary = item }, Ct));
        Assert.True(saved.Success, TestSite.Describe(saved.Messages));
    }

    private Task<HandlerResult<Language?>> DeleteLanguageAsync(Language language) =>
        WithLanguageService(s => s.DeleteLanguageAsync(new DeleteLanguageParameters { Id = language.Id }, Ct));

    private async Task<ContentItem> LoadAsync(Guid id) =>
        await WithContentService(s => s.GetContentAsync(
            new GetContentParameters { Id = id, IncludeUnpublished = true, Cached = false }, Ct))
        ?? throw new InvalidOperationException("Content not found.");

    private static PropertyType BlockList(string alias) => new()
    {
        Alias = alias, Name = alias,
        ComponentAlias = BlockListNestedContentReferenceProvider.BlockListEditorAlias,
        Component = "ZauberCMS.Components.Editors.BlockListEditorProperty"
    };

    private static PropertyType TextBox(string alias) => new()
    {
        Alias = alias, Name = alias, ComponentAlias = "ZauberCMS.Textbox",
        Component = "ZauberCMS.Components.Editors.TextBox"
    };

    private async Task<ContentType> CreateTypeAsync(string alias, bool isElementType, params PropertyType[] properties)
    {
        var result = await WithContentService(s => s.SaveContentTypeAsync(new SaveContentTypeParameters
        {
            ContentType = new ContentType
            {
                Name = alias, Alias = alias, AllowAtRoot = !isElementType, IsElementType = isElementType,
                ContentProperties = [.. properties]
            }
        }));
        Assert.True(result.Success, TestSite.Describe(result.Messages));
        return result.Entity!;
    }

    private static void AddValue(ContentItem content, ContentType type, string alias, string value) =>
        content.PropertyData.Add(new ContentPropertyValue
        {
            ContentId = content.Id, Alias = alias, Value = value,
            ContentTypePropertyId = type.ContentProperties.Single(p => p.Alias == alias).Id
        });

    private async Task<T> WithContentService<T>(Func<IContentService, Task<T>> call)
    {
        using var scope = _site.CreateScope();
        return await call(scope.ServiceProvider.GetRequiredService<IContentService>());
    }

    private async Task<T> WithVersioningService<T>(Func<IContentVersioningService, Task<T>> call)
    {
        using var scope = _site.CreateScope();
        return await call(scope.ServiceProvider.GetRequiredService<IContentVersioningService>());
    }

    private async Task<T> WithLanguageService<T>(Func<ILanguageService, Task<T>> call)
    {
        using var scope = _site.CreateScope();
        return await call(scope.ServiceProvider.GetRequiredService<ILanguageService>());
    }
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class ContentLanguageTestsOnPostgreSql : ContentLanguageTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class ContentLanguageTestsOnSqlServer : ContentLanguageTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
