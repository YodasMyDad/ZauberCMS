using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tests.Infrastructure;

namespace ZauberCMS.Core.Tests.Data;

/// <summary>
/// ZA-361: a value longer than its column is refused before anything is written, with a message that names the
/// field, on every provider. SQL Server and PostgreSQL failed the save with a database error, and SQLite stored it.
/// The column lengths come from the model (ContentTypeDbMapping: Name 1000, Description 1500, BlockLabel 1000), and
/// a column with an index of its own holds at most 850 on SQL Server (its 1,700-byte index key).
/// </summary>
public class ColumnLengthTests : IAsyncLifetime
{
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private TestSite _site = null!;

    public async ValueTask InitializeAsync() => _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(nameof(ContentType.Name), 1001)]
    [InlineData(nameof(ContentType.Description), 1501)]
    [InlineData(nameof(ContentType.BlockLabel), 1001)]
    public async Task ZA361_a_content_type_longer_than_its_column_is_refused_naming_the_field(string field, int length)
    {
        var type = new ContentType { Name = "Article", Alias = "za361Article" };
        typeof(ContentType).GetProperty(field)!.SetValue(type, new string('x', length));

        var result = await SaveTypeAsync(type);

        Assert.False(result.Success);
        var message = Assert.Single(result.Messages, m => m.MessageType == ResultMessageType.Error);
        Assert.StartsWith($"ContentType.{field} is {length:N0} characters long; it can be at most ", message.Message,
            StringComparison.Ordinal);
        Assert.Equal(field, message.Field);
        Assert.False(await TypeStoredAsync("za361Article"));
    }

    [Fact]
    public async Task ZA361_values_as_long_as_their_columns_are_saved()
    {
        // A name an index holds on every provider; the description and block label have no index
        var type = new ContentType
        {
            Name = new string('n', ColumnLengths.SqlServerIndexKeyLength), Alias = "za361Full",
            Description = new string('d', 1500), BlockLabel = new string('b', 1000)
        };

        var result = await SaveTypeAsync(type);

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        var stored = await _site.QueryDatabaseAsync(db =>
            db.ContentTypes.AsNoTracking().SingleAsync(x => x.Alias == "za361Full", Ct));
        Assert.Equal(1500, stored.Description!.Length);
        Assert.Equal(1000, stored.BlockLabel!.Length);
    }

    [Fact]
    public async Task ZA361_a_name_longer_than_an_index_holds_is_refused_on_SQL_Server_and_saved_elsewhere()
    {
        var type = new ContentType { Name = new string('n', 900), Alias = "za361Indexed" };

        var result = await SaveTypeAsync(type);

        if (DatabaseProvider == TestSite.SqlServerProvider)
        {
            Assert.False(result.Success);
            Assert.Equal("ContentType.Name is 900 characters long; it can be at most 850.",
                Assert.Single(result.Messages).Message);
        }
        else
        {
            Assert.True(result.Success, TestSite.Describe(result.Messages));
        }
    }

    [Fact]
    public async Task ZA361_a_name_whose_UTF8_is_longer_than_an_index_holds_is_refused_on_PostgreSQL_and_SQL_Server()
    {
        // 1,000 Chinese characters fit the column; their 3,000 bytes do not fit PostgreSQL's 2,704-byte index entry
        // (seen: "index row size 3016 exceeds btree version 4 maximum 2704"). Random, so PostgreSQL cannot compress them.
        var random = new Random(361);
        var name = new string([.. Enumerable.Range(0, 1000).Select(_ => (char)random.Next(0x4E00, 0x9FA5))]);

        var result = await SaveTypeAsync(new ContentType { Name = name, Alias = "za361Chinese" });

        var expected = DatabaseProvider switch
        {
            TestSite.PostgreSqlProvider => "ContentType.Name is 1,000 characters long; it can be at most 896.",
            TestSite.SqlServerProvider => "ContentType.Name is 1,000 characters long; it can be at most 850.",
            _ => null
        };
        Assert.Equal(expected == null, result.Success);
        if (expected != null)
        {
            Assert.Equal(expected, Assert.Single(result.Messages).Message);
        }
    }

    [Fact]
    public async Task ZA361_a_change_that_leaves_an_older_over_long_column_as_it_is_is_saved()
    {
        if (DatabaseProvider != TestSite.SqliteProvider)
        {
            return; // only SQLite can hold a value longer than its column
        }

        // Stored before the check, on SQLite; only the columns a save changes are written, so only they are measured
        Assert.True((await SaveTypeAsync(new ContentType { Name = "Article", Alias = "za361Edit" })).Success);
        await _site.QueryDatabaseAsync(db => db.ContentTypes.Where(x => x.Alias == "za361Edit")
            .ExecuteUpdateAsync(u => u.SetProperty(x => x.Description, new string('d', 1600)), Ct));
        var stored = await _site.QueryDatabaseAsync(db =>
            db.ContentTypes.AsNoTracking().SingleAsync(x => x.Alias == "za361Edit", Ct));

        stored.Name = "Article (edited)";
        var result = await SaveTypeAsync(stored);

        Assert.True(result.Success, TestSite.Describe(result.Messages));
    }

    [Fact]
    public async Task ZA439_a_row_the_save_is_not_about_is_named_in_the_message_and_not_keyed_to_a_field()
    {
        var type = await _site.CreateContentTypeAsync("za439Page");
        using var scope = _site.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
        var tag = new ZauberCMS.Core.Tags.Models.Tag { TagName = "News", Slug = "news" };
        db.Tags.Add(tag);
        db.Contents.Add(new ZauberCMS.Core.Content.Models.Content
        {
            Name = new string('p', 1001), Url = "za439", ContentTypeId = type.Id, ContentTypeAlias = type.Alias,
            IsRootContent = true
        });

        var result = await db.SaveChangesAndLog(tag, new HandlerResult<ZauberCMS.Core.Tags.Models.Tag>(),
            scope.ServiceProvider.GetRequiredService<ZauberCMS.Core.Shared.Services.ICacheService>(),
            scope.ServiceProvider.GetRequiredService<ZauberCMS.Core.Plugins.ExtensionManager>(), Ct);

        Assert.False(result.Success);
        var message = Assert.Single(result.Messages);
        Assert.StartsWith($"Content.Name of “{new string('p', 60)}…” is 1,001 characters long", message.Message,
            StringComparison.Ordinal);
        Assert.Null(message.Field);
        Assert.False(await _site.QueryDatabaseAsync(x => x.Tags.AnyAsync(t => t.Slug == "news", Ct)));
    }

    [Fact]
    public async Task ZA439_a_dictionary_text_longer_than_its_column_is_refused_before_the_item_is_saved()
    {
        using var scope = _site.CreateScope();
        var languages = scope.ServiceProvider.GetRequiredService<ZauberCMS.Core.Languages.Interfaces.ILanguageService>();
        var language = (await languages.SaveLanguageAsync(new ZauberCMS.Core.Languages.Parameters.SaveLanguageParameters
            { CultureInfo = new System.Globalization.CultureInfo("en-GB") }, Ct)).Entity!;
        var item = new ZauberCMS.Core.Languages.Models.LanguageDictionary { Key = "Footer.Legal" };
        item.Texts.Add(new ZauberCMS.Core.Languages.Models.LanguageText
            { LanguageDictionaryId = item.Id, LanguageId = language.Id, Value = new string('t', 1001) });

        var result = await languages.SaveLanguageDictionaryAsync(
            new ZauberCMS.Core.Languages.Parameters.SaveLanguageDictionaryParameters { LanguageDictionary = item }, Ct);

        Assert.False(result.Success);
        Assert.Contains(result.Messages, m =>
            m.Message!.StartsWith("LanguageText.Value is 1,001 characters long", StringComparison.Ordinal) &&
            m.Field == ZauberCMS.Core.Shared.Validation.ValidationFields.DictionaryText(language.Id));
        Assert.False(await _site.QueryDatabaseAsync(db => db.LanguageDictionaries.AnyAsync(Ct)));
    }

    [Fact]
    public async Task ZA439_a_length_over_4000_is_no_limit_on_SQL_Server_where_the_column_is_nvarchar_max()
    {
        // ContentVersion.Snapshot is 5,000: varchar(5000) on PostgreSQL, nvarchar(max) on SQL Server
        var version = new ContentVersion { Snapshot = new ContentSnapshot { Name = new string('s', 6000) } };

        var problem = await _site.QueryDatabaseAsync(db => Task.FromResult(ColumnLengths.Find((DbContext)db, version)));

        if (DatabaseProvider == TestSite.SqlServerProvider)
        {
            Assert.Null(problem);
        }
        else
        {
            Assert.Equal(nameof(ContentVersion.Snapshot), problem?.Property);
        }
    }

    [Fact]
    public async Task ZA439_a_content_type_with_sixty_allowed_child_types_and_forty_tabs_is_saved()
    {
        // The lists held 2,000 and 4,000 characters (51 ids, some 30 tabs); they have no length now (D288)
        var type = new ContentType
        {
            Name = "Section", Alias = "za439Lists",
            AllowedChildContentTypes = [.. Enumerable.Range(0, 60).Select(_ => Guid.NewGuid())],
            Tabs = [.. Enumerable.Range(0, 40).Select(i => new Tab
                { Id = Guid.NewGuid(), Name = $"Tab number {i}", SortOrder = i })]
        };

        var result = await SaveTypeAsync(type);

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        var stored = await _site.QueryDatabaseAsync(db =>
            db.ContentTypes.AsNoTracking().SingleAsync(x => x.Alias == "za439Lists", Ct));
        Assert.Equal(60, stored.AllowedChildContentTypes.Count);
        Assert.Equal(40, stored.Tabs.Count);
    }

    [Fact]
    public async Task ZA436_a_role_icon_from_the_picker_longer_than_20_characters_is_saved()
    {
        using var scope = _site.CreateScope();
        var role = new ZauberCMS.Core.Membership.Models.Role { Name = "Reviewers", Icon = "supervised_user_circle" };

        var result = await scope.ServiceProvider.GetRequiredService<ZauberCMS.Core.Membership.Interfaces.IMembershipService>()
            .SaveRoleAsync(new ZauberCMS.Core.Membership.Parameters.SaveRoleParameters { Role = role }, Ct);

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        Assert.Equal("supervised_user_circle", await _site.QueryDatabaseAsync(db =>
            db.Roles.Where(r => r.Name == "Reviewers").Select(r => r.Icon).SingleAsync(Ct)));
    }

    [Fact]
    public async Task ZA361_a_page_whose_name_is_longer_than_its_column_is_refused()
    {
        var type = await _site.CreateContentTypeAsync("za361Page");
        using var scope = _site.CreateScope();
        var page = new ZauberCMS.Core.Content.Models.Content
        {
            Name = new string('p', 1001), Url = "za361-page", ContentTypeId = type.Id, ContentTypeAlias = type.Alias,
            IsRootContent = true
        };

        var result = await scope.ServiceProvider.GetRequiredService<IContentService>()
            .SaveContentAsync(new SaveContentParameters { Content = page }, Ct);

        Assert.False(result.Success);
        Assert.Contains(result.Messages, m => m.Message!.StartsWith("Content.Name is 1,001 characters long",
            StringComparison.Ordinal) && m.Field == nameof(ZauberCMS.Core.Content.Models.Content.Name));
        Assert.False(await _site.QueryDatabaseAsync(db => db.Contents.AnyAsync(x => x.Id == page.Id, Ct)));
    }

    [Theory]
    [InlineData("BlockLabel")]
    [InlineData("Description")]
    public async Task ZA361_an_import_with_a_type_field_longer_than_its_column_is_refused_before_anything_is_written(
        string field)
    {
        var package = await PackageAsync("za361Source");
        package.Type.Alias = "za361Imported";
        if (field == "BlockLabel")
        {
            package.Type.BlockLabel = new string('b', 1001);
        }
        else
        {
            package.Type.Description = new string('d', 1501);
        }

        var result = await ImportAsync(package);

        Assert.False(result.Success);
        var message = Assert.Single(result.Messages, m => m.MessageType == ResultMessageType.Error).Message!;
        Assert.StartsWith($"The package was not imported: ContentType.{field} of “za361Source” is ", message,
            StringComparison.Ordinal);
        Assert.False(await TypeStoredAsync("za361Imported"));
    }

    [Fact]
    public async Task ZA361_an_import_with_a_page_longer_than_its_column_is_refused_and_the_type_is_not_saved()
    {
        var package = await PackageAsync("za361Source");
        package.Type.Alias = "za361WithContent";
        package.RootContents =
        [
            new ContentExport
            {
                Name = "Home", Url = "home",
                Children = [new ContentExport { Name = "About", Url = new string('u', 1001) }]
            }
        ];

        var result = await ImportAsync(package);

        Assert.False(result.Success);
        Assert.Contains(result.Messages, m =>
            m.Message!.StartsWith("The package was not imported: Content.Url of “About” is 1,001 characters long",
                StringComparison.Ordinal));
        Assert.False(await TypeStoredAsync("za361WithContent"));
        Assert.False(await _site.QueryDatabaseAsync(db => db.Contents.AnyAsync(x => x.Name == "Home", Ct)));
    }

    private async Task<HandlerResult<ContentType>> SaveTypeAsync(ContentType type)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IContentService>()
            .SaveContentTypeAsync(new SaveContentTypeParameters { ContentType = type }, Ct);
    }

    private async Task<ContentTypePackage> PackageAsync(string alias)
    {
        await _site.CreateContentTypeAsync(alias);
        using var scope = _site.CreateScope();
        var json = await scope.ServiceProvider.GetRequiredService<IContentService>()
            .ExportContentTypeAsync(alias, cancellationToken: Ct);
        return JsonSerializer.Deserialize<ContentTypePackage>(json!)!;
    }

    private async Task<HandlerResult<ContentType>> ImportAsync(ContentTypePackage package)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IContentService>()
            .ImportContentTypeAsync(new ZauberCMS.Core.Content.Parameters.ImportContentTypeParameters
            {
                Json = JsonSerializer.Serialize(package), IncludeContent = true
            }, Ct);
    }

    private Task<bool> TypeStoredAsync(string alias) =>
        _site.QueryDatabaseAsync(db => db.ContentTypes.AnyAsync(x => x.Alias == alias, Ct));
}

/// <summary>The same tests on a real PostgreSQL; skipped without Docker.</summary>
public class ColumnLengthTestsOnPostgreSql : ColumnLengthTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class ColumnLengthTestsOnSqlServer : ColumnLengthTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
