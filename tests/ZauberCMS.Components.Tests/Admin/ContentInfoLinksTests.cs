using ZauberCMS.Components.Admin.ContentSection;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Languages.Models;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// The Info view's Links (R3.10, RV-216): the addresses the front end finds a page at, by its URL below the site's path
/// base, on the domains of the nearest page at or above it that has some, in their languages; with none, on the site
/// in the page's language, else the nearest above it, else the site's default.
/// </summary>
public class ContentInfoLinksTests
{
    private static readonly Guid Root = Guid.NewGuid();
    private static readonly Guid Parent = Guid.NewGuid();
    private static readonly Guid PageId = Guid.NewGuid();

    private static readonly Dictionary<string, string> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        ["en-GB"] = "English (UK)",
        ["fr-FR"] = "French"
    };

    private static Content Page(string url = "journal/retrofit") =>
        new() { Id = PageId, Url = url, Path = [Root, Parent, PageId] };

    private static Domain Domain(Guid contentId, string url, string iso, string name) =>
        new() { ContentId = contentId, Url = url, Language = new Language { LanguageIsoCode = iso, LanguageCultureName = name } };

    [Fact]
    public void Without_a_domain_the_page_is_on_the_site_in_its_nearest_language()
    {
        var links = ContentInfoLinks.For(Page(), [], new Dictionary<object, string> { [Parent] = "fr-FR" }, Names,
            "en-GB", new Uri("https://localhost:5193/"));

        var link = Assert.Single(links);
        Assert.Equal("https://localhost:5193/journal/retrofit", link.Href);
        Assert.Equal("localhost:5193/journal/retrofit", link.Text);
        Assert.Equal("French", link.Culture);

        // No language on the page or above it: the site's default
        Assert.Equal("English (UK)", Assert.Single(ContentInfoLinks.For(Page(), [], new Dictionary<object, string>(), Names,
            "en-GB", new Uri("https://localhost:5193/"))).Culture);
    }

    [Fact]
    public void On_each_domain_of_the_nearest_page_with_domains_in_its_language()
    {
        Domain[] domains =
        [
            Domain(Root, "example.com", "en-GB", "English (UK)"),
            Domain(Root, "https://example.fr/", "fr-FR", "French")
        ];

        var links = ContentInfoLinks.For(Page(), domains, new Dictionary<object, string>(), Names, "en-GB",
            new Uri("http://localhost/"));

        Assert.Equal(["http://example.com/journal/retrofit", "https://example.fr/journal/retrofit"], links.Select(l => l.Href));
        Assert.Equal(["example.com/journal/retrofit", "example.fr/journal/retrofit"], links.Select(l => l.Text));
        Assert.Equal(["English (UK)", "French"], links.Select(l => l.Culture));
    }

    [Fact]
    public void A_domain_s_path_chooses_the_domain_and_the_site_s_path_base_stays()
    {
        // The page is found by its whole URL below the path base; the domain's path only picks the domain (ZA-190)
        Domain[] domains = [Domain(Root, "example.com:8080/fr", "fr-FR", "French")];

        var link = Assert.Single(ContentInfoLinks.For(Page("fr/about"), domains, new Dictionary<object, string>(), Names,
            "en-GB", new Uri("https://admin.example.com/site/")));

        Assert.Equal("https://example.com:8080/site/fr/about", link.Href);
    }

    [Fact]
    public void A_top_level_page_with_the_domain_is_the_domain_s_home()
    {
        var home = new Content { Id = Root, Url = "home", Path = [Root], IsRootContent = true };
        Domain[] domains = [Domain(Root, "example.com", "en-GB", "English (UK)")];

        var link = Assert.Single(ContentInfoLinks.For(home, domains, new Dictionary<object, string>(), Names, "en-GB",
            new Uri("https://localhost/")));

        Assert.Equal("https://example.com/", link.Href);
        Assert.Equal("example.com", link.Text);
    }
}
