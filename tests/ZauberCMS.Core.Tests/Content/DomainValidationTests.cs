using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Languages.Models;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tests.Infrastructure;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// ZP-072 (Roadmap D274): a domain is checked when it is saved, as Umbraco's "Culture and hostnames" checks it, and each
/// reason names its field, so Culture and domains shows it under the domain's row. A domain with no address, one no
/// request could match, one longer than its column or with no language failed in the database or was saved to match
/// nothing; one another page had was saved twice, and a request found only one of them.
/// </summary>
public class DomainValidationTests : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private TestSite _site = null!;
    private ContentType _pageType = null!;

    public async ValueTask InitializeAsync()
    {
        _site = await TestSite.CreateAsync();
        _pageType = await _site.CreateContentTypeAsync("page");
    }

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Theory]
    [InlineData("example.com", true)]
    [InlineData("https://Example.com/", true)]
    [InlineData("example.com:8080/en", true)]
    [InlineData("localhost", true)]
    [InlineData("127.0.0.1:5000", true)]
    [InlineData("[::1]:8080", true)]
    [InlineData("bücher.example", true)]
    [InlineData("exa mple.com", false)]
    [InlineData("example.com/en us", false)]
    [InlineData("example.com:port", false)]
    [InlineData("example.com:70000", false)]
    [InlineData("*.example.com", false)]
    [InlineData("https://", false)]
    [InlineData("", false)]
    public void A_domain_is_a_host_name_with_a_port_or_path_if_given(string url, bool valid)
    {
        Assert.Equal(valid, DomainMatching.IsValid(url));
    }

    [Fact]
    public async Task A_domain_without_an_address_or_language_is_refused_under_each_box()
    {
        var root = await _site.CreateContentAsync(_pageType, "Home");

        var saved = await SaveAsync(new Domain { ContentId = root.Id, Url = "  " });

        Assert.False(saved.Success);
        Assert.Equal([(nameof(Domain.Url), "Enter a domain."), (nameof(Domain.LanguageId), "Choose a language.")],
            saved.Messages.Select(m => (m.Field!, m.Message)));
        Assert.Equal(0, await _site.QueryDatabaseAsync(db => db.Domains.CountAsync(Ct)));
    }

    [Fact]
    public async Task A_domain_no_request_could_match_or_longer_than_its_column_is_refused_under_its_box()
    {
        var root = await _site.CreateContentAsync(_pageType, "Home");
        var languageId = await AddLanguageAsync("en-GB");

        var invalid = await SaveAsync(new Domain { ContentId = root.Id, LanguageId = languageId, Url = "my site.com" });
        var tooLong = await SaveAsync(new Domain
        {
            ContentId = root.Id, LanguageId = languageId, Url = "example.com/" + new string('a', 350)
        });

        Assert.Equal(nameof(Domain.Url), Assert.Single(invalid.Messages).Field);
        Assert.Contains("my site.com is not a domain", invalid.Messages[0].Message);
        Assert.Equal(nameof(Domain.Url), Assert.Single(tooLong.Messages).Field);
        Assert.Equal(0, await _site.QueryDatabaseAsync(db => db.Domains.CountAsync(Ct)));
    }

    [Fact]
    public async Task A_domain_another_row_has_is_refused_whatever_its_spelling()
    {
        var home = await _site.CreateContentAsync(_pageType, "Home");
        var other = await _site.CreateContentAsync(_pageType, "Other site");
        var languageId = await AddLanguageAsync("en-GB");
        var first = await SaveAsync(new Domain { ContentId = home.Id, LanguageId = languageId, Url = "example.com/en" });
        Assert.True(first.Success, TestSite.Describe(first.Messages));

        // As requests match it: the scheme, letter case and slashes do not make another domain
        var taken = await SaveAsync(new Domain { ContentId = other.Id, LanguageId = languageId, Url = "HTTPS://Example.com/EN/" });
        // Another path or port is another domain; the domain itself saved again is not taken by itself
        var otherPath = await SaveAsync(new Domain { ContentId = other.Id, LanguageId = languageId, Url = "example.com/fr" });
        var otherPort = await SaveAsync(new Domain { ContentId = other.Id, LanguageId = languageId, Url = "example.com:8080/en" });
        first.Entity!.Url = "example.com/en";
        var again = await SaveAsync(first.Entity);

        var message = Assert.Single(taken.Messages);
        Assert.Equal((nameof(Domain.Url), "HTTPS://Example.com/EN/ is already assigned. A domain can belong to one page and language only."),
            (message.Field!, message.Message));
        Assert.True(otherPath.Success, TestSite.Describe(otherPath.Messages));
        Assert.True(otherPort.Success, TestSite.Describe(otherPort.Messages));
        Assert.True(again.Success, TestSite.Describe(again.Messages));
        Assert.Equal(3, await _site.QueryDatabaseAsync(db => db.Domains.CountAsync(Ct)));
    }

    [Fact]
    public async Task A_domain_whose_language_is_not_the_sites_is_refused_under_its_language()
    {
        var root = await _site.CreateContentAsync(_pageType, "Home");

        var saved = await SaveAsync(new Domain { ContentId = root.Id, LanguageId = Guid.NewGuid(), Url = "example.com" });

        var message = Assert.Single(saved.Messages);
        Assert.Equal((nameof(Domain.LanguageId), "Choose a language."), (message.Field!, message.Message));
    }

    [Fact]
    public async Task ZA428_an_international_domain_is_one_domain_in_either_spelling()
    {
        var root = await _site.CreateContentAsync(_pageType, "Home");
        var other = await _site.CreateContentAsync(_pageType, "Other");
        var languageId = await AddLanguageAsync("de-DE");
        var unicode = await SaveAsync(new Domain { ContentId = root.Id, LanguageId = languageId, Url = "bücher.example" });
        Assert.True(unicode.Success, TestSite.Describe(unicode.Messages));

        var punycode = await SaveAsync(new Domain { ContentId = other.Id, LanguageId = languageId, Url = "xn--bcher-kva.example" });

        Assert.Equal(nameof(Domain.Url), Assert.Single(punycode.Messages).Field);
        // A domain saved either way matches a request either way
        Assert.True(DomainMatching.Matches("xn--bcher-kva.example", "bücher.example", "/"));
        Assert.True(DomainMatching.Matches("bücher.example", "xn--bcher-kva.example", "/"));
        Assert.False(DomainMatching.Matches("xn--bcher-kva.example", "example.com", "/"));
    }

    [Fact]
    public async Task A_domain_is_saved_without_the_spaces_round_it()
    {
        var root = await _site.CreateContentAsync(_pageType, "Home");
        var languageId = await AddLanguageAsync("en-GB");

        var saved = await SaveAsync(new Domain { ContentId = root.Id, LanguageId = languageId, Url = "  example.com  " });

        Assert.True(saved.Success, TestSite.Describe(saved.Messages));
        Assert.Equal("example.com", await _site.QueryDatabaseAsync(db => db.Domains.Select(x => x.Url).SingleAsync(Ct)));
    }

    private async Task<HandlerResult<Domain>> SaveAsync(Domain domain)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IContentService>()
            .SaveDomainAsync(new SaveDomainParameters { Domain = domain }, Ct);
    }

    private Task<Guid> AddLanguageAsync(string isoCode) =>
        _site.QueryDatabaseAsync(async db =>
        {
            var language = new Language { LanguageIsoCode = isoCode, LanguageCultureName = isoCode };
            db.Languages.Add(language);
            await db.SaveChangesAsync(Ct);
            return language.Id;
        });
}
