using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Tests.Infrastructure;
using static ZauberCMS.Core.Tests.Infrastructure.ContentBuilder;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>Roadmap RB.4 (COMP-7): a package with content carries, and an import maps, the compositions' values.</summary>
public class ContentTypeImportExportTests : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private TestSite _site = null!;
    private ContentBuilder _build = null!;

    public async ValueTask InitializeAsync()
    {
        _site = await TestSite.CreateAsync();
        _build = new ContentBuilder(_site);
    }

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task Export_with_content_keeps_composition_values()
    {
        var seo = await _build.TypeAsync("seo", isComposition: true, properties: [TextBox("metaTitle")]);
        var article = await _build.TypeAsync("article", compositions: [seo], properties: [TextBox("heading")]);
        var page = await _build.NewAsync(article, "News", ("heading", "Heading"), ("metaTitle", "Meta"));
        await _build.SaveTreeOkAsync(page);

        var json = await _build.WithContentService(s => s.ExportContentTypeAsync("article", includeContent: true, Ct));

        var package = JsonSerializer.Deserialize<ContentTypePackage>(json!)!;
        var exported = Assert.Single(package.RootContents);
        Assert.Equal("Heading", exported.PropertyData["heading"]);
        Assert.Equal("Meta", exported.PropertyData["metaTitle"]);
        Assert.Equal(["seo"], package.Type.CompositionAliases);
    }

    [Fact]
    public async Task Import_maps_composition_values_by_alias()
    {
        var seo = await _build.TypeAsync("seo", isComposition: true, properties: [TextBox("metaTitle")]);
        await _build.TypeAsync("landing");
        var package = new ContentTypePackage
        {
            Type = new ContentTypeExport
            {
                Name = "article", Alias = "article", AllowAtRoot = true,
                // A page type of that alias is not a composition: left out, with a warning
                CompositionAliases = ["seo", "landing"],
                ContentProperties = [TextBox("heading")]
            },
            RootContents =
            [
                new ContentExport
                {
                    Name = "Imported", Published = true,
                    PropertyData = new Dictionary<string, string> { ["heading"] = "Heading", ["metaTitle"] = "Meta" }
                }
            ]
        };

        var result = await _build.WithContentService(s => s.ImportContentTypeAsync(
            new Core.Content.Parameters.ImportContentTypeParameters { Json = JsonSerializer.Serialize(package), IncludeContent = true }, Ct));

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        Assert.Equal([seo.Id], (await _build.StoredTypeAsync(result.Entity!.Id)).CompositionIds);
        Assert.Contains(result.Messages, m => m.Message.Contains("landing", StringComparison.Ordinal));
        var imported = await _site.QueryDatabaseAsync(db => db.Contents.AsNoTracking()
            .SingleAsync(x => x.Name == "Imported", Ct));
        var values = await _build.StoredValuesAsync(imported.Id);
        var metaTitle = Assert.Single(values, v => v.Value == "Meta");
        Assert.Equal(seo.ContentProperties.Single().Id, metaTitle.ContentTypePropertyId);
        Assert.Equal("metaTitle", metaTitle.Alias);
    }

    // ZA-1150 (R5.18): a file that isn't JSON threw out of the import (JsonSerializer.Deserialize), and the admin's
    // import panel takes any file; JSON of another shape imported a nameless type
    [Theory]
    [InlineData("This is a text file, not a package.")]
    [InlineData("[1, 2, 3]")]
    [InlineData("{}")]
    [InlineData("{\"Type\": null}")]
    // ZA-1282: a tab with no name threw in the import (its alias is made from the name); a property with neither an
    // alias nor a name can't take a value
    [InlineData("{\"Type\": {\"Name\": \"X\", \"Alias\": \"x\", \"Tabs\": [{\"Name\": null}]}}")]
    [InlineData("{\"Type\": {\"Name\": \"X\", \"Alias\": \"x\", \"Tabs\": [{\"Name\": \"  \"}]}}")]
    [InlineData("{\"Type\": {\"Name\": \"X\", \"Alias\": \"x\", \"ContentProperties\": [{\"Name\": null, \"Alias\": \"\"}]}}")]
    public async Task Import_of_a_non_json_file_is_refused(string file)
    {
        var before = await _site.QueryDatabaseAsync(db => db.ContentTypes.CountAsync(Ct));

        var result = await _build.WithContentService(s => s.ImportContentTypeAsync(file, Ct));

        Assert.False(result.Success);
        Assert.Equal("This file isn't a type exported from ZauberCMS.", Assert.Single(result.Messages).Message);
        Assert.Equal(before, await _site.QueryDatabaseAsync(db => db.ContentTypes.CountAsync(Ct)));
    }

    // ZA-1282: System.Text.Json writes an explicit null over a list's initialiser, so these passed Read and then threw a
    // NullReferenceException out of the import. A null list is read as empty, a null in a list left out
    [Theory]
    [InlineData("{\"Type\": {\"Name\": \"X\", \"Alias\": \"x\", \"Tabs\": null, \"ContentProperties\": null, " +
                "\"CompositionAliases\": null, \"AllowedChildContentTypeAliases\": null, \"AvailableContentViews\": null}, " +
                "\"RootContents\": null}")]
    [InlineData("{\"Type\": {\"Name\": \"X\", \"Alias\": \"x\", \"Tabs\": [null], \"ContentProperties\": [null], " +
                "\"CompositionAliases\": [null]}, \"RootContents\": [null, {\"Name\": \"Page\", \"PropertyData\": null, " +
                "\"Children\": null}]}")]
    public async Task ZA1282_a_package_with_null_lists_imports_without_throwing(string file)
    {
        var result = await _build.WithContentService(s => s.ImportContentTypeAsync(
            new Core.Content.Parameters.ImportContentTypeParameters { Json = file, IncludeContent = true }, Ct));

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        var stored = await _build.StoredTypeAsync(result.Entity!.Id);
        Assert.Equal("x", stored.Alias);
        Assert.Empty(stored.ContentProperties);
        Assert.Empty(stored.CompositionIds);
    }

    // ZA-1280 (High): Structure's import panel imported a package's pages too, published as the file said, so a user who
    // may open Structure but not Content put live pages on the site. The import brings in the type alone unless the
    // caller asks (IncludeContent), as Umbraco's document type import brings in no content, and says what it left out
    [Fact]
    public async Task ZA1280_an_import_brings_in_the_type_alone_unless_asked_for_its_pages()
    {
        var package = new ContentTypePackage
        {
            Type = new ContentTypeExport { Name = "Event", Alias = "event", AllowAtRoot = true, ContentProperties = [TextBox("heading")] },
            RootContents =
            [
                new ContentExport
                {
                    Name = "Promo", Url = "/promo", Published = true,
                    PropertyData = new Dictionary<string, string> { ["heading"] = "Live" },
                    Children = [new ContentExport { Name = "Child", Published = true }]
                }
            ]
        };
        var json = JsonSerializer.Serialize(package);

        // The admin's panel and the string overload: the type, no page, and a warning that says so
        foreach (var import in new Func<Task<Core.Shared.Models.HandlerResult<ContentType>>>[]
                 {
                     () => _build.WithContentService(s => s.ImportContentTypeAsync(
                         new Core.Content.Parameters.ImportContentTypeParameters { Json = json }, Ct)),
                     () => _build.WithContentService(s => s.ImportContentTypeAsync(json, Ct))
                 })
        {
            var result = await import();

            Assert.True(result.Success, TestSite.Describe(result.Messages));
            Assert.Equal("The file's 2 pages weren't imported: an import brings in the type alone.",
                Assert.Single(result.Messages, m => m.MessageType == Core.Shared.Models.ResultMessageType.Warning).Message);
            Assert.Equal(0, await _site.QueryDatabaseAsync(db => db.Contents.CountAsync(c => c.ContentTypeId == result.Entity!.Id, Ct)));
            Assert.True((await _build.DeleteTypeAsync(result.Entity!.Id)).Success);
        }

        // Asked for, by code: the pages too
        var withPages = await _build.WithContentService(s => s.ImportContentTypeAsync(
            new Core.Content.Parameters.ImportContentTypeParameters { Json = json, IncludeContent = true }, Ct));
        Assert.True(withPages.Success, TestSite.Describe(withPages.Messages));
        Assert.Equal(["Child", "Promo"], (await _site.QueryDatabaseAsync(db => db.Contents
            .Where(c => c.ContentTypeId == withPages.Entity!.Id).Select(c => c.Name!).ToListAsync(Ct))).Order());
    }

    // ZA-1283: the parent alias matched a type of any kind, so a content type whose folder's alias is an element-type
    // folder's here went into that folder and showed in no Structure tree; allowed children took any kind too
    [Fact]
    public async Task ZA1283_an_import_goes_only_into_a_folder_of_its_own_kind()
    {
        var elementFolder = await SaveFolderAsync("Shared", "shared", isElementType: true);
        var card = await _build.TypeAsync("card", isElementType: true);
        await _build.TypeAsync("textPage");
        var package = new ContentTypePackage
        {
            Type = new ContentTypeExport
            {
                Name = "Event", Alias = "event", ParentAlias = "shared", AllowedChildContentTypeAliases = ["card", "textPage"]
            }
        };

        var result = await _build.WithContentService(s => s.ImportContentTypeAsync(JsonSerializer.Serialize(package), Ct));

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        var stored = await _build.StoredTypeAsync(result.Entity!.Id);
        Assert.Null(stored.ParentId);
        Assert.Contains(result.Messages, m => m.Message == "The folder shared isn't on this site, so Event is at the top level.");
        Assert.DoesNotContain(card.Id, stored.AllowedChildContentTypes);
        Assert.Single(stored.AllowedChildContentTypes);
        Assert.Contains(result.Messages, m => m.Message.Contains("card", StringComparison.Ordinal));

        // A folder of its own kind is taken
        var contentFolder = await SaveFolderAsync("Pages", "pages", isElementType: false);
        package.Type.Alias = "event2";
        package.Type.ParentAlias = "pages";
        var inFolder = await _build.WithContentService(s => s.ImportContentTypeAsync(JsonSerializer.Serialize(package), Ct));
        Assert.Equal(contentFolder.Id, (await _build.StoredTypeAsync(inFolder.Entity!.Id)).ParentId);
        Assert.NotEqual(elementFolder.Id, contentFolder.Id);
    }

    // ZA-1287: an update over an existing alias (UpdateExisting) set IsFolder from the file, so a type with pages became a
    // folder; a type never becomes a folder, nor a folder a type
    [Fact]
    public async Task ZA1287_a_type_never_becomes_a_folder()
    {
        var article = await _build.TypeAsync("article", properties: [TextBox("title")]);
        await _build.SaveTreeOkAsync(await _build.NewAsync(article, "News", ("title", "Title")));
        var package = ContentTypePackage.Read(await _build.WithContentService(s => s.ExportContentTypeAsync("article", false, Ct)))!;
        package.Type.IsFolder = true;

        var refused = await _build.WithContentService(s => s.ImportContentTypeAsync(
            new Core.Content.Parameters.ImportContentTypeParameters { Json = JsonSerializer.Serialize(package), UpdateExisting = true }, Ct));

        Assert.False(refused.Success);
        Assert.Contains(refused.Messages, m => m.Message == "'article' can't change between a folder and a type.");
        Assert.False((await _build.StoredTypeAsync(article.Id)).IsFolder);

        var folder = await SaveFolderAsync("Pages", "pages", isElementType: false);
        folder.IsFolder = false;
        Assert.False((await _build.SaveTypeAsync(folder)).Success);
        Assert.True((await _build.StoredTypeAsync(folder.Id)).IsFolder);
    }

    private async Task<ContentType> SaveFolderAsync(string name, string alias, bool isElementType)
    {
        var result = await _build.SaveTypeAsync(new ContentType { Name = name, Alias = alias, IsFolder = true, IsElementType = isElementType });
        Assert.True(result.Success, TestSite.Describe(result.Messages));
        return await _build.StoredTypeAsync(result.Entity!.Id);
    }

    // R5.18 (types/t36-e, RV-370): a package whose alias a type on the site has is refused, naming the type and where
    // it is, as Umbraco's import of a new type refuses one that exists; asked for, it updates that type
    [Fact]
    public async Task Import_with_existing_alias_is_refused()
    {
        var article = await _build.TypeAsync("article", properties: [TextBox("title")]);
        var card = await _build.TypeAsync("card", isElementType: true, properties: [TextBox("title")]);
        var json = await _build.WithContentService(s => s.ExportContentTypeAsync("article", includeContent: false, Ct));
        var package = ContentTypePackage.Read(json)!;
        package.Type.Name = "Article from another site";

        var refused = await _build.WithContentService(s => s.ImportContentTypeAsync(JsonSerializer.Serialize(package), Ct));

        Assert.False(refused.Success);
        Assert.Equal("Another type on this site already has the alias article: article, in Content types. Delete it, or " +
                     "change its alias, then import again.", Assert.Single(refused.Messages).Message);
        Assert.Equal("article", (await _build.StoredTypeAsync(article.Id)).Name);

        var cardJson = await _build.WithContentService(s => s.ExportContentTypeAsync("card", includeContent: false, Ct));
        var cardRefused = await _build.WithContentService(s => s.ImportContentTypeAsync(cardJson!, Ct));
        Assert.Contains("in Element types.", Assert.Single(cardRefused.Messages).Message, StringComparison.Ordinal);

        var updated = await _build.WithContentService(s => s.ImportContentTypeAsync(
            new Core.Content.Parameters.ImportContentTypeParameters
            {
                Json = JsonSerializer.Serialize(package), UpdateExisting = true
            }, Ct));
        Assert.True(updated.Success, TestSite.Describe(updated.Messages));
        Assert.Equal("Article from another site", (await _build.StoredTypeAsync(article.Id)).Name);
        Assert.NotNull(await _build.StoredTypeAsync(card.Id));
    }

    // Found in review: with RB.5, importing an older package over the site's type deleted the content of every property
    // added (or renamed) on the site since, with no warning
    [Fact]
    public async Task ZA673_an_import_that_would_delete_content_is_refused_unless_allowed()
    {
        var article = await _build.TypeAsync("article", properties: [TextBox("title")]);
        var json = await _build.WithContentService(s => s.ExportContentTypeAsync("article", includeContent: false, Ct));
        var withSubtitle = await _build.StoredTypeAsync(article.Id);
        withSubtitle.ContentProperties.Add(TextBox("subtitle"));
        Assert.True((await _build.SaveTypeAsync(withSubtitle)).Success);
        var page = await _build.NewAsync(article, "News", ("title", "Title"), ("subtitle", "Subtitle"));
        await _build.SaveTreeOkAsync(page);

        // Over the site's own type: asked for (UpdateExisting, R5.18), as an import of a new type refuses it
        var refused = await _build.WithContentService(s => s.ImportContentTypeAsync(
            new Core.Content.Parameters.ImportContentTypeParameters { Json = json!, UpdateExisting = true }, Ct));

        Assert.False(refused.Success);
        Assert.Contains("values: 1", Assert.Single(refused.Messages).Message, StringComparison.Ordinal);
        Assert.Contains(await _build.StoredValuesAsync(page.Id), v => v.Alias == "subtitle");

        var allowed = await _build.WithContentService(s => s.ImportContentTypeAsync(
            new Core.Content.Parameters.ImportContentTypeParameters { Json = json!, UpdateExisting = true, AllowRemovals = true }, Ct));

        Assert.True(allowed.Success, TestSite.Describe(allowed.Messages));
        Assert.Contains(allowed.Messages, m => m.Message.Contains("values: 1", StringComparison.Ordinal));
        Assert.Equal(["title"], (await _build.StoredValuesAsync(page.Id)).Select(v => v.Alias));
    }

    // Found in review: the import checked with a dry run in a scope of its own and then saved, so a value filled in
    // between the two was deleted although removals were not allowed. The save now refuses from what it staged itself
    [Fact]
    public async Task ZA680_the_save_refuses_an_imports_removals_from_what_it_staged()
    {
        var article = await _build.TypeAsync("article", properties: [TextBox("title"), TextBox("subtitle")]);
        var page = await _build.NewAsync(article, "News", ("title", "Title"), ("subtitle", "Filled in"));
        await _build.SaveTreeOkAsync(page);
        var withoutSubtitle = await _build.StoredTypeAsync(article.Id);
        withoutSubtitle.ContentProperties.RemoveAll(p => p.Alias == "subtitle");

        var save = new Core.Content.Parameters.SaveContentTypeParameters
        {
            ContentType = withoutSubtitle, RefuseRemovals = true
        };
        var result = await _build.SaveTypeAsync(save);

        Assert.False(result.Success);
        Assert.Contains("values: 1", Assert.Single(result.Messages).Message, StringComparison.Ordinal);
        Assert.Equal(1, save.RemovalImpact!.Values);
        Assert.Contains(await _build.StoredValuesAsync(page.Id), v => v.Alias == "subtitle");
        Assert.Equal(2, (await _build.StoredTypeAsync(article.Id)).ContentProperties.Count);
    }
}
