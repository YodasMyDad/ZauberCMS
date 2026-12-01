using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Languages.Models;
using ZauberCMS.Core.Seo.Interfaces;
using ZauberCMS.Core.Seo.Models;
using ZauberCMS.Core.Seo.Parameters;
using ZauberCMS.Core.Tests.Infrastructure;

namespace ZauberCMS.Core.Tests.Seo;

/// <summary>
/// Roadmap R3.10 (RV-142), the Info view's Links: <see cref="QueryRedirectsParameters.ContentId"/> gives the SEO
/// redirects that send visitors to a page, matched on its address as the front end looks a page up (letter case,
/// slashes, the query string and a fragment aside), on this site only. Runs on SQLite here and on PostgreSQL and SQL
/// Server in the classes at the end.
/// </summary>
public class RedirectsToContentTests : IAsyncLifetime
{
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static readonly DateTime Start = new(2026, 11, 1, 9, 0, 0, DateTimeKind.Utc);

    private TestSite _site = null!;
    private ContentType _pageType = null!;
    private int _created;

    public async ValueTask InitializeAsync()
    {
        _site = await TestSite.CreateAsync(new Dictionary<string, string?> { ["Zauber:SiteUrl"] = "https://site.test/base" },
            DatabaseProvider);
        _pageType = await _site.CreateContentTypeAsync("page");
    }

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task Redirects_that_point_to_a_page_are_found_newest_first()
    {
        var home = await _site.CreateContentAsync(_pageType, "Home");
        var post = await _site.CreateContentAsync(_pageType, "Retrofit first", home.Id);
        var other = await _site.CreateContentAsync(_pageType, "Planning", home.Id);
        await AddDomainAsync("example.test");
        var url = post.Url!;

        var exact = await SaveAsync("/old-post", "/" + url);
        var spelling = await SaveAsync("/OLD-post-2", "/" + url.ToUpperInvariant() + "/?utm_source=x#top", permanent: false);
        var onDomain = await SaveAsync("/old-post-3", "https://example.test/" + url);
        var underBase = await SaveAsync("/old-post-4", "https://SITE.test/base/" + url);
        var fixedRegex = await SaveAsync("^/archive/.*", "/" + url, isRegex: true);
        // Not this page: another site, the host outside the site's path base, a pattern's own address, another page
        await SaveAsync("/elsewhere", "https://other.test/" + url);
        await SaveAsync("/outside-base", "https://site.test/" + url);
        await SaveAsync("^/news/(.*)", "/" + url + "/$1", isRegex: true);
        await SaveAsync("/planning-old", "/" + other.Url);
        await SaveAsync("/longer", "/" + url + "-2");

        var found = await QueryAsync(post.Id);

        Assert.Equal([fixedRegex.Id, underBase.Id, onDomain.Id, spelling.Id, exact.Id], found.Select(r => r.Id));
        Assert.False(found.Single(r => r.Id == spelling.Id).IsPermanent);
        Assert.Equal([fixedRegex.Id, underBase.Id],
            (await QueryAsync(post.Id, amount: 2)).Select(r => r.Id));
    }

    [Fact]
    public async Task The_site_root_is_the_page_it_shows()
    {
        var home = await _site.CreateContentAsync(_pageType, "Home");
        var domain = await AddDomainAsync("example.test");
        await _site.CreateContentAsync(_pageType, "About", home.Id);

        var toRoot = await SaveAsync("/start", "/");
        var toDomainRoot = await SaveAsync("/fr-start", "/", domainId: domain.Id);
        var toDomainAddress = await SaveAsync("/home-page", "https://example.test/");

        Assert.Equal([toRoot.Id], (await QueryAsync(home.Id)).Select(r => r.Id));
        Assert.Equal([toDomainAddress.Id, toDomainRoot.Id], (await QueryAsync(domain.ContentId)).Select(r => r.Id));
    }

    [Fact]
    public async Task A_page_with_none_or_an_item_that_is_no_page_has_none()
    {
        var home = await _site.CreateContentAsync(_pageType, "Home");
        await SaveAsync("/old", "/somewhere-else");

        Assert.Empty(await QueryAsync(home.Id));
        Assert.Empty(await QueryAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task Without_a_content_id_the_list_is_as_before()
    {
        var home = await _site.CreateContentAsync(_pageType, "Home");
        await SaveAsync("/a", "/" + home.Url);
        await SaveAsync("/b", "/nowhere");

        using var scope = _site.CreateScope();
        var all = await scope.ServiceProvider.GetRequiredService<ISeoService>()
            .QueryRedirectsAsync(new QueryRedirectsParameters { Cached = false }, Ct);

        Assert.Equal(2, all.Count);
    }

    private async Task<List<SeoRedirect>> QueryAsync(Guid contentId, int amount = 5000)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ISeoService>().QueryRedirectsAsync(
            new QueryRedirectsParameters
            {
                ContentId = contentId, OrderBy = GetSeoRedirectOrderBy.DateCreatedDescending, Amount = amount
            }, Ct);
    }

    private async Task<SeoRedirect> SaveAsync(string fromUrl, string toUrl, bool isRegex = false,
        bool permanent = true, Guid? domainId = null)
    {
        var redirect = new SeoRedirect
        {
            FromUrl = fromUrl, ToUrl = toUrl, IsRegex = isRegex, IsPermanent = permanent, DomainId = domainId,
            // One a day, so "newest first" is a fixed order on every provider
            DateCreated = Start.AddDays(_created++)
        };
        using var scope = _site.CreateScope();
        var saved = await scope.ServiceProvider.GetRequiredService<ISeoService>()
            .SaveRedirectAsync(new SaveRedirectParameters { Redirect = redirect }, Ct);
        Assert.True(saved.Success, TestSite.Describe(saved.Messages));
        return saved.Entity!;
    }

    private async Task<Domain> AddDomainAsync(string url)
    {
        var root = await _site.CreateContentAsync(_pageType, $"Root {url}");
        var languageId = await _site.QueryDatabaseAsync(async db =>
        {
            var language = new Language { LanguageIsoCode = "en-GB", LanguageCultureName = "English" };
            db.Languages.Add(language);
            await db.SaveChangesAsync(Ct);
            return language.Id;
        });

        var domain = new Domain { Url = url, ContentId = root.Id, LanguageId = languageId };
        using var scope = _site.CreateScope();
        var saved = await scope.ServiceProvider.GetRequiredService<IContentService>()
            .SaveDomainAsync(new SaveDomainParameters { Domain = domain }, Ct);
        Assert.True(saved.Success, TestSite.Describe(saved.Messages));
        return domain;
    }
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class RedirectsToContentTestsOnPostgreSql : RedirectsToContentTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class RedirectsToContentTestsOnSqlServer : RedirectsToContentTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
