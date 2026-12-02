using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Validation;
using ZauberCMS.Core.Tests.Infrastructure;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// R5.19 (mock-ups types/t35-a…t35-d): a type save refused for an alias says which alias, and a clash between the type's
/// own property and a composition's names the composition, under the type's own property.
/// </summary>
public class TypeValidationMessageTests : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private TestSite _site = null!;

    public async ValueTask InitializeAsync() => _site = await TestSite.CreateAsync();

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task R519_an_own_property_clashing_with_a_composition_s_names_the_composition_under_the_own_property()
    {
        var seo = await SaveAsync(new ContentType
        {
            Name = "SEO", Alias = "seo", IsComposition = true, ContentProperties = [TextBox("metaTitle", "Meta title")]
        });
        var own = TextBox("metaTitle", "Meta title");

        var result = await SaveTypeAsync(new ContentType
        {
            Name = "Article", Alias = "article", CompositionIds = [seo.Id], ContentProperties = [own]
        });

        Assert.False(result.Success);
        var message = Assert.Single(result.Messages);
        Assert.Equal("'SEO' already has a property with the alias 'metaTitle'. Give this property another alias.", message.Message);
        Assert.Equal(ValidationFields.PropertyName(own.Id), message.Field);
    }

    // ZA-1299 (t35-c): saving a composition whose property clashes with another composition's on a type that uses both
    // says the two-types sentence, naming both and the type, under the saved composition's property
    [Fact]
    public async Task ZA1299_a_clash_between_two_compositions_names_both_and_the_type_they_are_on()
    {
        var pageHeader = await SaveAsync(new ContentType
        {
            Name = "Page header", Alias = "pageHeader", IsComposition = true, ContentProperties = [TextBox("pageHeader", "Page header")]
        });
        var seo = await SaveAsync(new ContentType
        {
            Name = "SEO", Alias = "seo", IsComposition = true, ContentProperties = [TextBox("metaTitle", "Meta title")]
        });
        await SaveAsync(new ContentType { Name = "Article", Alias = "article", CompositionIds = [pageHeader.Id, seo.Id] });

        var clashing = TextBox("pageHeader", "Page header");
        seo.ContentProperties.Add(clashing);
        var result = await SaveTypeAsync(seo);

        Assert.False(result.Success);
        var message = Assert.Single(result.Messages);
        Assert.Equal("The alias 'pageHeader' is used by 'Page header' and 'SEO', which are both on 'Article'. Give each property its own alias.",
            message.Message);
        Assert.Equal(ValidationFields.PropertyName(clashing.Id), message.Field);
    }

    [Fact]
    public async Task R519_a_type_alias_another_type_has_is_named_under_the_name()
    {
        await SaveAsync(new ContentType { Name = "Article", Alias = "article" });

        var result = await SaveTypeAsync(new ContentType { Name = "Article", Alias = "article" });

        Assert.False(result.Success);
        var message = Assert.Single(result.Messages);
        Assert.Equal("Another type already has the alias 'article'. Give this one another name, or unlock the alias and change it.",
            message.Message);
        Assert.Equal(nameof(ContentType.Alias), message.Field);
    }

    [Fact]
    public async Task R519_two_own_properties_sharing_an_alias_keep_their_message()
    {
        var second = TextBox("title", "Title again");

        var result = await SaveTypeAsync(new ContentType
        {
            Name = "Page", Alias = "page", ContentProperties = [TextBox("title", "Title"), second]
        });

        Assert.False(result.Success);
        Assert.Equal("Two properties on 'Page' use the alias 'title'. Give each property its own alias.",
            Assert.Single(result.Messages).Message);
    }

    [Fact]
    public async Task R517_is_element_type_cannot_change_while_the_type_has_content()
    {
        var page = await SaveAsync(new ContentType { Name = "Article", Alias = "article", AllowAtRoot = true });
        var unused = await SaveAsync(new ContentType { Name = "Unused", Alias = "unused" });
        await _site.CreateContentAsync(page, "Hello");

        page.IsElementType = true;
        var refused = await SaveTypeAsync(page);
        unused.IsElementType = true;
        var flipped = await SaveTypeAsync(unused);

        // A type with pages keeps what it is, said under Is element type; one with none changes (Umbraco's rule)
        Assert.False(refused.Success);
        var message = Assert.Single(refused.Messages);
        Assert.Equal("'Article' has content, so it can't change whether it is an element type.", message.Message);
        Assert.Equal(nameof(ContentType.IsElementType), message.Field);
        Assert.True(flipped.Success, TestSite.Describe(flipped.Messages));
    }

    private static PropertyType TextBox(string alias, string name) => new()
    {
        Alias = alias, Name = name, ComponentAlias = "ZauberCMS.Textbox", Component = "ZauberCMS.Components.Editors.TextBox"
    };

    private async Task<ContentType> SaveAsync(ContentType type)
    {
        var result = await SaveTypeAsync(type);
        Assert.True(result.Success, TestSite.Describe(result.Messages));
        return result.Entity!;
    }

    private async Task<HandlerResult<ContentType>> SaveTypeAsync(ContentType type)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IContentService>()
            .SaveContentTypeAsync(new SaveContentTypeParameters { ContentType = type }, Ct);
    }
}
