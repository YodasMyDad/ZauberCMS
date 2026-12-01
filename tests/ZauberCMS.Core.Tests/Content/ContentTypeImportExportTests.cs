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

        var result = await _build.WithContentService(s => s.ImportContentTypeAsync(JsonSerializer.Serialize(package), Ct));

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

    // Found in review: with RB.5, importing an older package over the site's type deleted the content of every property
    // added (or renamed) on the site since, with no warning
    [Fact]
    public async Task ZA_TBD_an_import_that_would_delete_content_is_refused_unless_allowed()
    {
        var article = await _build.TypeAsync("article", properties: [TextBox("title")]);
        var json = await _build.WithContentService(s => s.ExportContentTypeAsync("article", includeContent: false, Ct));
        var withSubtitle = await _build.StoredTypeAsync(article.Id);
        withSubtitle.ContentProperties.Add(TextBox("subtitle"));
        Assert.True((await _build.SaveTypeAsync(withSubtitle)).Success);
        var page = await _build.NewAsync(article, "News", ("title", "Title"), ("subtitle", "Subtitle"));
        await _build.SaveTreeOkAsync(page);

        var refused = await _build.WithContentService(s => s.ImportContentTypeAsync(json!, Ct));

        Assert.False(refused.Success);
        Assert.Contains("values: 1", Assert.Single(refused.Messages).Message, StringComparison.Ordinal);
        Assert.Contains(await _build.StoredValuesAsync(page.Id), v => v.Alias == "subtitle");

        var allowed = await _build.WithContentService(s => s.ImportContentTypeAsync(
            new Core.Content.Parameters.ImportContentTypeParameters { Json = json!, AllowRemovals = true }, Ct));

        Assert.True(allowed.Success, TestSite.Describe(allowed.Messages));
        Assert.Contains(allowed.Messages, m => m.Message.Contains("values: 1", StringComparison.Ordinal));
        Assert.Equal(["title"], (await _build.StoredValuesAsync(page.Id)).Select(v => v.Alias));
    }

    // Found in review: the import checked with a dry run in a scope of its own and then saved, so a value filled in
    // between the two was deleted although removals were not allowed. The save now refuses from what it staged itself
    [Fact]
    public async Task ZA_TBD_the_save_refuses_an_imports_removals_from_what_it_staged()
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
