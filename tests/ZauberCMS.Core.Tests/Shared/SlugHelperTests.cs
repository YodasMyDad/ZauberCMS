using ZauberCMS.Core.Extensions;

namespace ZauberCMS.Core.Tests.Shared;

/// <summary>
/// The alias a type or a property gets from its name (the type workspace's SlugHelper, UseCamelCase): Umbraco's
/// toCamelCase, as the type mock-ups draw it (types/t20-b, t20-c, t30-a, t30-c, t30-f; ZA-1060).
/// </summary>
public class SlugHelperTests
{
    private static readonly SlugHelper Alias = new(new SlugHelper.Config
    {
        CharacterReplacements = new Dictionary<string, string> { { " ", "" } },
        UseCamelCase = true
    });

    [Theory]
    [InlineData("Event", "event")]
    [InlineData("Social sharing", "socialSharing")]
    [InlineData("Image credit", "imageCredit")]
    [InlineData("Copy of Article", "copyOfArticle")]
    [InlineData("Journal  article", "journalArticle")]
    [InlineData(" Hero image ", "heroImage")]
    [InlineData("Café menu", "cafeMenu")]
    [InlineData("SEO title", "sEOTitle")]
    [InlineData("Meta title!", "metaTitle")]
    [InlineData("contentPage", "contentPage")]
    [InlineData("my (new) field", "myNewField")]
    [InlineData("meta_title", "metaTitle")]
    public void ZA1060_Camel_case_makes_an_alias_as_Umbraco_does(string name, string alias) =>
        Assert.Equal(alias, Alias.GenerateSlug(name));

    [Fact]
    public void A_slug_without_camel_case_is_unchanged() =>
        Assert.Equal("social-sharing", new SlugHelper().GenerateSlug("Social sharing"));
}
