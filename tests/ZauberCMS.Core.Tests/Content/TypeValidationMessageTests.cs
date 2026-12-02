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
