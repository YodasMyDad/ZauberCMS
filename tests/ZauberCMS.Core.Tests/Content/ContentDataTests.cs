using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Mapping;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tags.Interfaces;
using ZauberCMS.Core.Tags.Models;
using ZauberCMS.Core.Tags.Parameters;
using ZauberCMS.Core.Tests.Infrastructure;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// Roadmap Phase 10b, content data: tag links written by the page save (ZA-099), a content type import that keeps
/// its property ids (ZA-077), and a restored page's draft that follows its new URL (ZA-144).
/// </summary>
public class ContentDataTests : IAsyncLifetime
{
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private TestSite _site = null!;

    public async ValueTask InitializeAsync() =>
        _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<T> WithContentService<T>(Func<IContentService, Task<T>> call)
    {
        using var scope = _site.CreateScope();
        return await call(scope.ServiceProvider.GetRequiredService<IContentService>());
    }

    private Task<ContentItem> StoredAsync(Guid id) => _site.QueryDatabaseAsync(db => db.Contents.AsNoTracking()
        .Include(x => x.PropertyData).SingleAsync(x => x.Id == id, Ct));

    private Task<List<Guid>> TagLinksAsync(Guid itemId) => _site.QueryDatabaseAsync(db => db.TagItems.AsNoTracking()
        .Where(x => x.ItemId == itemId).Select(x => x.TagId).ToListAsync(Ct));

    private async Task<ContentType> CreateTypeAsync(string alias, params PropertyType[] properties)
    {
        var result = await WithContentService(s => s.SaveContentTypeAsync(new SaveContentTypeParameters
        {
            ContentType = new ContentType
            {
                Name = alias, Alias = alias, AllowAtRoot = true, ContentProperties = [.. properties]
            }
        }, Ct));
        Assert.True(result.Success, TestSite.Describe(result.Messages));
        return result.Entity!;
    }

    private async Task<Tag> CreateTagAsync(string name)
    {
        using var scope = _site.CreateScope();
        var result = await scope.ServiceProvider.GetRequiredService<ITagService>()
            .SaveTagAsync(new SaveTagParameters { TagName = name }, Ct);
        Assert.True(result.Success, TestSite.Describe(result.Messages));
        return result.Entity!;
    }

    private static string TagValue(params Tag[] tags) =>
        System.Text.Json.JsonSerializer.Serialize(tags.Select(t => t.Id).ToList());

    private static PropertyType TagsProperty() => new()
    {
        Alias = "tags", Name = "Tags", ComponentAlias = "ZauberCMS.Tags",
        Component = "ZauberCMS.Components.Editors.TagsProperty"
    };

    private static PropertyType TextBox(string alias) => new()
    {
        Alias = alias, Name = alias, ComponentAlias = "ZauberCMS.Textbox",
        Component = "ZauberCMS.Components.Editors.TextBox"
    };

    private Task<HandlerResult<ContentItem>> SaveAsync(ContentItem content, bool draftOnly = false) =>
        WithContentService(s => s.SaveContentAsync(
            new SaveContentParameters { Content = content, SaveUnpublishedOnly = draftOnly }, Ct));

    [Fact]
    public async Task ZA099_The_page_save_writes_its_tag_links_from_the_published_value_and_a_draft_leaves_them()
    {
        var type = await CreateTypeAsync("post", TagsProperty());
        var news = await CreateTagAsync("News");
        var events = await CreateTagAsync("Events");
        var page = new ContentItem
        {
            Name = "Post", ContentTypeId = type.Id, ContentTypeAlias = type.Alias, IsRootContent = true,
            Published = true
        };
        page.PropertyData.Add(new ContentPropertyValue
        {
            ContentId = page.Id, Alias = "tags", ContentTypePropertyId = type.ContentProperties[0].Id,
            Value = TagValue(news)
        });

        var created = await SaveAsync(page);
        Assert.True(created.Success, TestSite.Describe(created.Messages));
        Assert.Equal([news.Id], await TagLinksAsync(page.Id));

        // "Save only": the live site keeps its tags, as in Umbraco
        var copy = await StoredAsync(page.Id);
        copy.PropertyData.Single().Value = TagValue(news, events);
        var drafted = await SaveAsync(copy, draftOnly: true);
        Assert.True(drafted.Success, TestSite.Describe(drafted.Messages));
        Assert.Equal([news.Id], await TagLinksAsync(page.Id));

        // Published with only the second tag
        copy = await StoredAsync(page.Id);
        copy.PropertyData.Single().Value = TagValue(events);
        var published = await SaveAsync(copy);
        Assert.True(published.Success, TestSite.Describe(published.Messages));
        Assert.Equal([events.Id], await TagLinksAsync(page.Id));
        var tagged = await WithContentService(s => s.QueryContentAsync(new QueryContentParameters
        {
            TagSlugs = [events.Slug], Cached = false
        }, Ct));
        Assert.Contains(tagged.Items, x => x.Id == page.Id);

        // A permanent delete takes the links with it
        var deleted = await WithContentService(s => s.DeleteContentAsync(
            new DeleteContentParameters { ContentId = page.Id, MoveToRecycleBin = false }, Ct));
        Assert.True(deleted.Success, TestSite.Describe(deleted.Messages));
        Assert.Empty(await TagLinksAsync(page.Id));
    }

    [Fact]
    public async Task ZA099_A_block_added_in_a_draft_gets_its_tag_links_when_the_page_is_published()
    {
        var blockType = await CreateTypeAsync("tagged", TagsProperty());
        var blocksProperty = new PropertyType
        {
            Alias = "blocks", Name = "blocks",
            ComponentAlias = ZauberCMS.Core.Content.Services.BlockListNestedContentReferenceProvider.BlockListEditorAlias,
            Component = "ZauberCMS.Components.Editors.BlockListEditorProperty"
        };
        var pageType = await CreateTypeAsync("landing", blocksProperty);
        var news = await CreateTagAsync("News");
        var page = new ContentItem
        {
            Name = "Landing", ContentTypeId = pageType.Id, ContentTypeAlias = pageType.Alias, IsRootContent = true,
            Published = true
        };
        page.PropertyData.Add(new ContentPropertyValue
        {
            ContentId = page.Id, Alias = "blocks", ContentTypePropertyId = pageType.ContentProperties[0].Id,
            Value = "[]"
        });
        Assert.True((await SaveAsync(page)).Success);

        // "Save only" with a new block: the live site has no such block, so no links
        var block = new ContentItem
        {
            Name = "Tagged block", ContentTypeId = blockType.Id, ContentTypeAlias = blockType.Alias,
            IsNestedContent = true, Published = true
        };
        block.PropertyData.Add(new ContentPropertyValue
        {
            ContentId = block.Id, Alias = "tags", ContentTypePropertyId = blockType.ContentProperties[0].Id,
            Value = TagValue(news)
        });
        var draft = await StoredAsync(page.Id);
        draft.PropertyData.Single().Value = $"[\"{block.Id}\"]";
        var drafted = await WithContentService(s => s.SaveContentAsync(new SaveContentParameters
        {
            Content = draft, SaveUnpublishedOnly = true, Blocks = [block]
        }, Ct));
        Assert.True(drafted.Success, TestSite.Describe(drafted.Messages));
        Assert.Empty(await TagLinksAsync(block.Id));

        // Published later without the block being sent again (the editor sends only what it changed)
        var publish = await StoredAsync(page.Id);
        publish.PropertyData.Single().Value = $"[\"{block.Id}\"]";
        var published = await SaveAsync(publish);

        Assert.True(published.Success, TestSite.Describe(published.Messages));
        Assert.Equal([news.Id], await TagLinksAsync(block.Id));
    }

    [Fact]
    public async Task ZA099_A_value_naming_a_deleted_tag_does_not_break_the_save()
    {
        var type = await CreateTypeAsync("post", TagsProperty());
        var page = new ContentItem
        {
            Name = "Post", ContentTypeId = type.Id, ContentTypeAlias = type.Alias, IsRootContent = true,
            Published = true
        };
        page.PropertyData.Add(new ContentPropertyValue
        {
            ContentId = page.Id, Alias = "tags", ContentTypePropertyId = type.ContentProperties[0].Id,
            Value = $"[\"{Guid.NewGuid()}\"]"
        });

        var saved = await SaveAsync(page);

        Assert.True(saved.Success, TestSite.Describe(saved.Messages));
        Assert.Empty(await TagLinksAsync(page.Id));
    }

    [Fact]
    public async Task ZA077_Importing_a_content_type_over_its_alias_keeps_its_property_and_tab_ids()
    {
        var type = await CreateTypeAsync("article", TextBox("title"));
        var page = new ContentItem
        {
            Name = "Article", ContentTypeId = type.Id, ContentTypeAlias = type.Alias, IsRootContent = true,
            Published = true
        };
        page.PropertyData.Add(new ContentPropertyValue
        {
            ContentId = page.Id, Alias = "title", ContentTypePropertyId = type.ContentProperties[0].Id,
            Value = "Hello"
        });
        Assert.True((await SaveAsync(page)).Success);
        var json = await WithContentService(s => s.ExportContentTypeAsync("article"));

        // Over its own alias, as asked for (UpdateExisting: an import of a new type refuses it, R5.18)
        var imported = await WithContentService(s => s.ImportContentTypeAsync(
            new ImportContentTypeParameters { Json = json!, UpdateExisting = true }, Ct));

        Assert.True(imported.Success, TestSite.Describe(imported.Messages));
        var stored = await _site.QueryDatabaseAsync(db =>
            db.ContentTypes.AsNoTracking().SingleAsync(x => x.Alias == "article", Ct));
        Assert.Equal(type.ContentProperties.Select(p => p.Id), stored.ContentProperties.Select(p => p.Id));
        Assert.Equal(type.Tabs.Select(t => t.Id).Order(), stored.Tabs.Select(t => t.Id).Order());

        // The value still belongs to a property of the type, so the next save keeps it
        var copy = await StoredAsync(page.Id);
        copy.Name = "Article (edited)";
        Assert.True((await SaveAsync(copy)).Success);
        Assert.Equal("Hello", (await StoredAsync(page.Id)).PropertyData.Single().Value);
    }

    [Fact]
    public async Task ZA459_An_exported_content_type_lists_its_compositions_in_its_own_order()
    {
        // The order decides between two compositions' properties of one sort order on a shared tab (Roadmap D300)
        var ids = new List<Guid>();
        foreach (var alias in new[] { "seoComposition", "heroComposition" })
        {
            var saved = await WithContentService(s => s.SaveContentTypeAsync(new SaveContentTypeParameters
            {
                ContentType = new ContentType { Name = alias, Alias = alias, IsComposition = true }
            }, Ct));
            Assert.True(saved.Success, TestSite.Describe(saved.Messages));
            ids.Add(saved.Entity!.Id);
        }

        var type = await WithContentService(s => s.SaveContentTypeAsync(new SaveContentTypeParameters
        {
            ContentType = new ContentType { Name = "article", Alias = "article", AllowAtRoot = true, CompositionIds = [ids[1], ids[0]] }
        }, Ct));
        Assert.True(type.Success, TestSite.Describe(type.Messages));

        var json = await WithContentService(s => s.ExportContentTypeAsync("article"));

        var package = JsonSerializer.Deserialize<ContentTypePackage>(json!)!;
        Assert.Equal(["heroComposition", "seoComposition"], package.Type.CompositionAliases);
    }

    // ZP-141 (Roadmap D331): the content type page's Reorder puts the compositions in another order; the save writes
    // it and the next read has it, as the content page reads it to break a tie (a reorder is a change, not the same set)
    [Fact]
    public async Task ZP141_A_content_types_composition_order_is_saved_and_read_back_when_only_the_order_changed()
    {
        var ids = new List<Guid>();
        foreach (var alias in new[] { "seoComposition", "heroComposition" })
        {
            var saved = await WithContentService(s => s.SaveContentTypeAsync(new SaveContentTypeParameters
            {
                ContentType = new ContentType { Name = alias, Alias = alias, IsComposition = true }
            }, Ct));
            Assert.True(saved.Success, TestSite.Describe(saved.Messages));
            ids.Add(saved.Entity!.Id);
        }

        var created = await WithContentService(s => s.SaveContentTypeAsync(new SaveContentTypeParameters
        {
            ContentType = new ContentType { Name = "article", Alias = "article", AllowAtRoot = true, CompositionIds = [ids[0], ids[1]] }
        }, Ct));
        Assert.True(created.Success, TestSite.Describe(created.Messages));

        // As the page edits it: the type read, its list put in the other order, saved
        var type = await WithContentService(s => s.GetContentTypeAsync(new GetContentTypeParameters { Id = created.Entity!.Id }, Ct));
        type!.CompositionIds = [ids[1], ids[0]];
        var reordered = await WithContentService(s => s.SaveContentTypeAsync(new SaveContentTypeParameters { ContentType = type }, Ct));
        Assert.True(reordered.Success, TestSite.Describe(reordered.Messages));

        var stored = await _site.QueryDatabaseAsync(db => db.ContentTypes.AsNoTracking().SingleAsync(x => x.Id == type.Id, Ct));
        Assert.Equal([ids[1], ids[0]], stored.CompositionIds);
        var read = await WithContentService(s => s.GetContentTypeAsync(new GetContentTypeParameters { Id = type.Id }, Ct));
        Assert.Equal([ids[1], ids[0]], read!.CompositionIds);
    }

    [Fact]
    public async Task ZA260_Importing_a_content_type_tells_the_editor_what_the_file_names_but_the_site_lacks()
    {
        await CreateTypeAsync("article", TextBox("title"));
        var json = await WithContentService(s => s.ExportContentTypeAsync("article"));
        var package = JsonSerializer.Deserialize<ContentTypePackage>(json!)!;
        // A new type: the site's own alias is refused (R5.18)
        package.Type.Alias = "importedArticle";
        package.Type.Name = "Imported article";
        package.Type.CompositionAliases = ["seoComposition"];
        package.Type.ParentAlias = "folderType";

        var imported = await WithContentService(s => s.ImportContentTypeAsync(JsonSerializer.Serialize(package)));

        // The type is imported without them, and the result says so (the warnings were dropped before)
        Assert.True(imported.Success, TestSite.Describe(imported.Messages));
        var warnings = imported.Messages.Where(m => m.MessageType == ResultMessageType.Warning)
            .Select(m => m.Message).ToList();
        Assert.Contains("The composition seoComposition isn't on this site, so Imported article doesn't use it.", warnings);
        Assert.Contains("The folder folderType isn't on this site, so Imported article is at the top level.", warnings);
    }

    [Fact]
    public async Task ZA431_Imported_pages_are_at_the_root_below_their_parents_with_unique_urls()
    {
        var type = await _site.CreateContentTypeAsync("za431Source");
        await _site.CreateContentAsync(type, "Home"); // the site has "home"
        var json = await WithContentService(s => s.ExportContentTypeAsync("za431Source"));
        var package = JsonSerializer.Deserialize<ContentTypePackage>(json!)!;
        package.Type.Alias = "za431Imported";
        package.RootContents =
        [
            new ContentExport
            {
                Name = "Home", Url = "/Home/", Published = true,
                Children = [new ContentExport { Name = "About Us", Url = "", Published = true }]
            }
        ];

        var imported = await WithContentService(s => s.ImportContentTypeAsync(new ImportContentTypeParameters { Json = JsonSerializer.Serialize(package), IncludeContent = true }, Ct));

        Assert.True(imported.Success, TestSite.Describe(imported.Messages));
        var pages = await _site.QueryDatabaseAsync(db => db.Contents.AsNoTracking()
            .Where(c => c.ContentTypeAlias == "za431Imported").ToListAsync(Ct));
        var home = Assert.Single(pages, p => p.Name == "Home");
        var about = Assert.Single(pages, p => p.Name == "About Us");
        // In the content tree's root, and each below its parent for a move, a delete or a descendants query
        Assert.True(home.IsRootContent);
        Assert.False(about.IsRootContent);
        Assert.Equal([home.Id], home.Path);
        Assert.Equal([home.Id, about.Id], about.Path);
        // Normalised as the front end looks it up, and not the site's own page's
        Assert.Equal("home-1", home.Url);
        Assert.Equal("about-us", about.Url);
    }

    [Fact]
    public async Task ZA433_An_imported_root_page_comes_after_the_site_s_own_so_it_never_becomes_the_home_page()
    {
        var type = await _site.CreateContentTypeAsync("za433Source");
        var siteHome = await _site.CreateContentAsync(type, "Site home");
        var json = await WithContentService(s => s.ExportContentTypeAsync("za433Source"));
        var package = JsonSerializer.Deserialize<ContentTypePackage>(json!)!;
        package.Type.Alias = "za433Imported";
        // A package root at sort order 0, before the site's home page (1)
        package.RootContents =
        [
            new ContentExport { Name = "Second", Url = "second", Published = true, SortOrder = 5 },
            new ContentExport { Name = "First", Url = "first", Published = true, SortOrder = 0 }
        ];

        var imported = await WithContentService(s => s.ImportContentTypeAsync(new ImportContentTypeParameters { Json = JsonSerializer.Serialize(package), IncludeContent = true }, Ct));

        Assert.True(imported.Success, TestSite.Describe(imported.Messages));
        var roots = await _site.QueryDatabaseAsync(db => db.Contents.AsNoTracking()
            .Where(c => c.IsRootContent).OrderBy(c => c.SortOrder).ThenBy(c => c.Id).Select(c => c.Name).ToListAsync(Ct));
        // The site's home page stays first ("/" shows the first root page), the package's after it in its order
        Assert.Equal([siteHome.Name, "First", "Second"], roots);
    }

    [Fact]
    public async Task ZA434_An_export_with_content_holds_the_type_s_live_pages_with_their_language_not_its_blocks_or_other_types()
    {
        var page = await _site.CreateContentTypeAsync("za434Page");
        var other = await _site.CreateContentTypeAsync("za434Other");
        var root = await _site.CreateContentAsync(page, "Root");
        await _site.CreateContentAsync(page, "Child", root.Id);
        await _site.CreateContentAsync(other, "Other type", root.Id);
        var binned = await _site.CreateContentAsync(page, "Binned");
        Assert.True((await WithContentService(s => s.DeleteContentAsync(
            new DeleteContentParameters { ContentId = binned.Id, MoveToRecycleBin = true }, Ct))).Success);
        var language = await _site.QueryDatabaseAsync(async db =>
        {
            var english = new ZauberCMS.Core.Languages.Models.Language
                { LanguageIsoCode = "en-GB", LanguageCultureName = "English (United Kingdom)" };
            db.Languages.Add(english);
            await db.SaveChangesAsync(Ct);
            await db.Contents.Where(c => c.Id == root.Id)
                .ExecuteUpdateAsync(u => u.SetProperty(c => c.LanguageId, english.Id), Ct);
            return english;
        });

        var json = await WithContentService(s => s.ExportContentTypeAsync("za434Page", includeContent: true, Ct));

        var package = JsonSerializer.Deserialize<ContentTypePackage>(json!)!;
        var exportedRoot = Assert.Single(package.RootContents);
        Assert.Equal("Root", exportedRoot.Name);
        Assert.Equal(language.LanguageIsoCode, exportedRoot.LanguageIsoCode);
        Assert.Equal(["Child"], exportedRoot.Children.Select(c => c.Name));
    }

    [Fact]
    public async Task ZA434_An_imported_type_without_an_alias_gives_its_pages_the_alias_it_is_saved_with()
    {
        await _site.CreateContentTypeAsync("za434Source");
        var json = await WithContentService(s => s.ExportContentTypeAsync("za434Source"));
        var package = JsonSerializer.Deserialize<ContentTypePackage>(json!)!;
        package.Type.Alias = "";
        package.Type.Name = "Imported Article";
        package.RootContents = [new ContentExport { Name = "Article one", Url = "article-one", Published = true }];

        var imported = await WithContentService(s => s.ImportContentTypeAsync(new ImportContentTypeParameters { Json = JsonSerializer.Serialize(package), IncludeContent = true }, Ct));

        Assert.True(imported.Success, TestSite.Describe(imported.Messages));
        var alias = imported.Entity!.Alias;
        Assert.False(string.IsNullOrWhiteSpace(alias));
        Assert.Equal(alias, await _site.QueryDatabaseAsync(db => db.Contents.AsNoTracking()
            .Where(c => c.Name == "Article one").Select(c => c.ContentTypeAlias).SingleAsync(Ct)));
    }

    [Fact]
    public async Task ZA434_An_element_type_package_with_content_imports_the_type_and_not_its_blocks_as_pages()
    {
        await _site.CreateContentTypeAsync("za434Element", isElementType: true);
        var json = await WithContentService(s => s.ExportContentTypeAsync("za434Element"));
        var package = JsonSerializer.Deserialize<ContentTypePackage>(json!)!;
        package.Type.Alias = "za434ElementImported";
        package.RootContents = [new ContentExport { Name = "A block", Url = "", Published = true }];

        var imported = await WithContentService(s => s.ImportContentTypeAsync(new ImportContentTypeParameters { Json = JsonSerializer.Serialize(package), IncludeContent = true }, Ct));

        Assert.True(imported.Success, TestSite.Describe(imported.Messages));
        Assert.Contains(imported.Messages, m => m.MessageType == ResultMessageType.Warning &&
                                                m.Message!.Contains("element type", StringComparison.Ordinal));
        Assert.False(await _site.QueryDatabaseAsync(db => db.Contents.AnyAsync(c => c.Name == "A block", Ct)));
    }

    [Fact]
    public async Task ZA144_A_restore_that_changes_the_url_gives_the_pending_draft_the_new_url_too()
    {
        var type = await _site.CreateContentTypeAsync("page");
        var offers = await _site.CreateContentAsync(type, "Offers");
        var copy = await StoredAsync(offers.Id);
        copy.Name = "Offers (draft)";
        Assert.True((await SaveAsync(copy, draftOnly: true)).Success);
        Assert.True((await WithContentService(s => s.DeleteContentAsync(
            new DeleteContentParameters { ContentId = offers.Id, MoveToRecycleBin = true }, Ct))).Success);
        // Meanwhile another page takes the URL
        await _site.CreateContentAsync(type, "Offers");

        var binned = await StoredAsync(offers.Id);
        binned.Deleted = false;
        var restored = await WithContentService(s => s.SaveContentAsync(
            new SaveContentParameters { Content = binned, ExcludePropertyData = true }, Ct));

        Assert.True(restored.Success, TestSite.Describe(restored.Messages));
        var stored = await StoredAsync(offers.Id);
        Assert.Equal("offers-1", stored.Url);
        var draft = await _site.QueryDatabaseAsync(db => db.UnpublishedContent.AsNoTracking()
            .SingleAsync(x => x.Id == stored.UnpublishedContentId, Ct));
        Assert.Equal("offers-1", draft.JsonContent.Url);
        // So the draft can be published
        var editorCopy = draft.JsonContent.MapDraftTo(stored);
        editorCopy.UnpublishedContentId = stored.UnpublishedContentId;
        var published = await SaveAsync(editorCopy);
        Assert.True(published.Success, TestSite.Describe(published.Messages));
    }
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class ContentDataTestsOnPostgreSql : ContentDataTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class ContentDataTestsOnSqlServer : ContentDataTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}

/// <summary>
/// ZA-146: versions of one page written at the same moment are numbered one after the other and leave one current
/// published version. Only on the server databases: in-memory SQLite refuses a second writer instead of waiting.
/// </summary>
public abstract class ContentVersionRaceTests : IAsyncLifetime
{
    protected abstract string DatabaseProvider { get; }

    private TestSite _site = null!;

    public async ValueTask InitializeAsync() =>
        _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task ZA146_Versions_written_at_the_same_moment_are_all_stored_with_their_own_numbers()
    {
        var ct = TestContext.Current.CancellationToken;
        var type = await _site.CreateContentTypeAsync("page");
        var page = await _site.CreateContentAsync(type, "Busy page");

        var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(async () =>
        {
            using var scope = _site.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<IContentVersioningService>().CreateVersionAsync(
                new CreateContentVersionParameters { Content = page, Status = ContentVersionStatus.Published }, ct);
        }, ct)));

        Assert.All(results, r => Assert.True(r.Success, TestSite.Describe(r.Messages)));
        var versions = await _site.QueryDatabaseAsync(db => db.ContentVersions.AsNoTracking()
            .Where(v => v.ContentId == page.Id).ToListAsync(ct));
        Assert.Equal(5, versions.Count);
        Assert.Equal(Enumerable.Range(1, 5), versions.Select(v => v.VersionNumber).Order());
        Assert.Single(versions, v => v.IsCurrentPublished);
    }
}

public class ContentVersionRaceTestsOnPostgreSql : ContentVersionRaceTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

public class ContentVersionRaceTestsOnSqlServer : ContentVersionRaceTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
