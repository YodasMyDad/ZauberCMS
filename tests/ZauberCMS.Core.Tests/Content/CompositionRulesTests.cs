using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tests.Infrastructure;
using static ZauberCMS.Core.Tests.Infrastructure.ContentBuilder;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// Roadmap RB.3 (COMP-5, COMP-8, COMP-10): which compositions a type save accepts, and which properties are a type's
/// own, decided by one rule (<see cref="ContentTypeCompositions"/>).
/// </summary>
public class CompositionRulesTests : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private TestSite _site = null!;

    public async ValueTask InitializeAsync() => _site = await TestSite.CreateAsync();

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task Two_compositions_sharing_an_alias_are_refused_on_the_type()
    {
        var seo = await SaveAsync(Composition("seo", TextBox("title")));
        var hero = await SaveAsync(Composition("hero", TextBox("title")));

        var result = await SaveTypeAsync(new ContentType
        {
            Name = "article", Alias = "article", CompositionIds = [seo.Entity!.Id, hero.Entity!.Id]
        });

        Assert.False(result.Success);
        var message = Assert.Single(result.Messages);
        Assert.Contains("'title'", message.Message, StringComparison.Ordinal);
        Assert.Equal(nameof(ContentType.CompositionIds), message.Field);
        Assert.False(await _site.QueryDatabaseAsync(db => db.ContentTypes.AnyAsync(x => x.Alias == "article", Ct)));
    }

    [Fact]
    public async Task Composition_ids_must_be_compositions()
    {
        var page = (await SaveAsync(new ContentType { Name = "page", Alias = "page" })).Entity!;
        var article = (await SaveAsync(new ContentType { Name = "article", Alias = "article" })).Entity!;

        var missing = await SaveTypeAsync(Reload(article, [Guid.NewGuid()]));
        var pageType = await SaveTypeAsync(Reload(article, [page.Id]));
        var itself = await SaveTypeAsync(Reload(article, [article.Id]));

        Assert.False(missing.Success);
        Assert.False(pageType.Success);
        Assert.Contains("'page'", Assert.Single(pageType.Messages).Message, StringComparison.Ordinal);
        Assert.False(itself.Success);
        Assert.All([missing, pageType, itself],
            r => Assert.Equal(nameof(ContentType.CompositionIds), Assert.Single(r.Messages).Field));
        Assert.Empty((await StoredAsync(article.Id)).CompositionIds);
    }

    [Fact]
    public async Task A_composition_cannot_have_compositions()
    {
        var seo = (await SaveAsync(Composition("seo", TextBox("title")))).Entity!;

        var result = await SaveTypeAsync(new ContentType
        {
            Name = "hero", Alias = "hero", IsComposition = true, CompositionIds = [seo.Id]
        });

        Assert.False(result.Success);
        Assert.Equal(nameof(ContentType.CompositionIds), Assert.Single(result.Messages).Field);
    }

    [Fact]
    public async Task Server_marks_composition_properties()
    {
        // A composition saved by code without the flag gets it on every property
        var seoTitle = TextBox("seoTitle");
        seoTitle.IsFromComposition = false;
        var seo = (await SaveAsync(Composition("seo", seoTitle))).Entity!;
        Assert.All((await StoredAsync(seo.Id)).ContentProperties, p => Assert.True(p.IsFromComposition));

        // A type sent with a copy of its composition's property (and its own flagged wrongly) keeps only its own
        var heading = TextBox("heading");
        heading.IsFromComposition = true;
        var copy = TextBox("seoTitle");
        copy.Id = seoTitle.Id;
        var article = (await SaveAsync(new ContentType
        {
            Name = "article", Alias = "article", CompositionIds = [seo.Id], ContentProperties = [heading, copy]
        })).Entity!;

        var stored = await StoredAsync(article.Id);
        var own = Assert.Single(stored.ContentProperties);
        Assert.Equal("heading", own.Alias);
        Assert.False(own.IsFromComposition);

        // The page has both, once each
        var properties = ContentTypeCompositions.PropertiesOf(stored, [await StoredAsync(seo.Id)]);
        Assert.Equal(["heading", "seoTitle"], properties.Select(p => p.Alias));
    }

    [Fact]
    public async Task A_composition_id_no_longer_a_composition_is_dropped_on_the_next_save()
    {
        var seo = (await SaveAsync(Composition("seo", TextBox("seoTitle")))).Entity!;
        var article = (await SaveAsync(new ContentType
        {
            Name = "article", Alias = "article", CompositionIds = [seo.Id]
        })).Entity!;
        // Stored before the rule: the composition was made a page type since
        await _site.QueryDatabaseAsync(async db =>
        {
            var stored = await db.ContentTypes.SingleAsync(x => x.Id == seo.Id, Ct);
            stored.IsComposition = false;
            return await db.SaveChangesAsync(Ct);
        });

        var result = await SaveTypeAsync(await StoredAsync(article.Id));

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        Assert.Empty((await StoredAsync(article.Id)).CompositionIds);
    }

    // Found in the PB review: with RB.5, a used composition turned into a plain type would delete every using type's
    // values of its properties
    [Fact]
    public async Task ZA_TBD_a_used_composition_cannot_stop_being_one()
    {
        var seo = (await SaveAsync(Composition("seo", TextBox("metaTitle")))).Entity!;
        await SaveAsync(new ContentType { Name = "article", Alias = "article", CompositionIds = [seo.Id] });
        var notAComposition = await StoredAsync(seo.Id);
        notAComposition.IsComposition = false;

        var result = await SaveTypeAsync(notAComposition);

        Assert.False(result.Success);
        Assert.Equal(nameof(ContentType.CompositionIds), Assert.Single(result.Messages).Field);
        Assert.True((await StoredAsync(seo.Id)).IsComposition);
    }

    // Found in review: turning a type with compositions into a composition dropped them, and RB.5 then deleted the
    // values its pages had of their properties
    [Fact]
    public async Task ZA_TBD_a_type_with_compositions_or_content_cannot_become_a_composition()
    {
        var build = new ContentBuilder(_site);
        var hero = await build.TypeAsync("hero", isComposition: true, properties: [TextBox("heroTitle")]);
        var withComposition = await build.TypeAsync("article", compositions: [hero]);
        var withPage = await build.TypeAsync("news", properties: [TextBox("title")]);
        var page = await build.NewAsync(withComposition, "Home", ("heroTitle", "Hero"));
        await build.SaveTreeOkAsync(page);
        await build.SaveTreeOkAsync(await build.NewAsync(withPage, "News", ("title", "Title")));

        var first = await StoredAsync(withComposition.Id);
        first.IsComposition = true;
        var second = await StoredAsync(withPage.Id);
        second.IsComposition = true;
        var results = new[] { await SaveTypeAsync(first), await SaveTypeAsync(second) };

        Assert.All(results, r => Assert.False(r.Success));
        Assert.Equal([hero.Id], (await StoredAsync(withComposition.Id)).CompositionIds);
        Assert.Contains(await build.StoredValuesAsync(page.Id), v => v.Alias == "heroTitle");
    }

    // Found in review (a regression of ZA-TBD): the save left out a type's own property whenever any composition on the
    // site had a property with its id, and RB.5 then deleted its values; a copy made before ZA-454 is the type's own
    [Fact]
    public async Task ZA_TBD_an_own_property_sharing_an_id_with_an_unrelated_composition_survives_a_save()
    {
        var build = new ContentBuilder(_site);
        var article = await build.TypeAsync("article", properties: [TextBox("title")]);
        var titleId = (await build.StoredTypeAsync(article.Id)).ContentProperties.Single().Id;
        var legacyTitle = TextBox("title");
        legacyTitle.Id = titleId;
        await build.TypeAsync("legacy", isComposition: true, properties: [legacyTitle]);
        var page = await build.NewAsync(article, "Home", ("title", "Hello"));
        await build.SaveTreeOkAsync(page);

        var again = await build.StoredTypeAsync(article.Id);
        again.Name = "Article renamed";
        var result = await build.SaveTypeAsync(again);

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        Assert.Contains(await build.StoredValuesAsync(page.Id), v => v.Alias == "title");
        Assert.Single((await build.StoredTypeAsync(article.Id)).ContentProperties);
    }

    // ---- helpers ----

    private static ContentType Composition(string alias, params PropertyType[] properties) => new()
    {
        Name = alias, Alias = alias, IsComposition = true, ContentProperties = [.. properties]
    };

    private static PropertyType TextBox(string alias) => new()
    {
        Alias = alias, Name = alias, ComponentAlias = "ZauberCMS.Textbox", Component = "ZauberCMS.Components.Editors.TextBox"
    };

    private static ContentType Reload(ContentType type, List<Guid> compositionIds) => new()
    {
        Id = type.Id, Name = type.Name, Alias = type.Alias, CompositionIds = compositionIds,
        ContentProperties = [.. type.ContentProperties], Tabs = [.. type.Tabs]
    };

    private async Task<HandlerResult<ContentType>> SaveAsync(ContentType type)
    {
        var result = await SaveTypeAsync(type);
        Assert.True(result.Success, TestSite.Describe(result.Messages));
        return result;
    }

    private async Task<HandlerResult<ContentType>> SaveTypeAsync(ContentType type)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IContentService>()
            .SaveContentTypeAsync(new SaveContentTypeParameters { ContentType = type }, Ct);
    }

    private Task<ContentType> StoredAsync(Guid id) =>
        _site.QueryDatabaseAsync(db => db.ContentTypes.AsNoTracking().SingleAsync(x => x.Id == id, Ct));
}
