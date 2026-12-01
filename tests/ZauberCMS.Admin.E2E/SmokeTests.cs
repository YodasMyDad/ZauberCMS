using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Localization;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Admin.E2E;

/// <summary>The harness itself (UI redesign R0.1): the sample site starts, the administrator signs in, every section opens.</summary>
public class SmokeTests(AdminSite site)
{
    // The built-in sections in the header's order (guide §7.1: Content, Media, Structure, Settings, Users), where each
    // lands (Settings goes on to Global settings) and the text key of the title of the page it lands on, read through
    // the site's own text so a copy change can't break it
    private static readonly (string Name, string Path, string TitleKey)[] Sections =
    [
        ("Content", "/admin/content", "sections_content"),
        ("Media", "/admin/media", "sections_media"),
        ("Structure", "/admin/structure", "sections_structure"),
        ("Settings", "/admin/settings/globalsettings", "settings_globalSettings"),
        ("Users", "/admin/users", "sections_users")
    ];

    [Fact]
    public async Task Admin_signs_in_and_opens_every_section()
    {
        var logMark = SiteLog.Instance.Mark();
        await using var context = await site.NewContextAsync(signedIn: false);
        var page = await context.NewPageAsync();
        var errors = new List<string>();
        page.PageError += (_, error) => errors.Add(error);

        await AdminPage.SignInAsync(page, SampleSite.AdminEmail, SampleSite.Password);
        Assert.Equal("/admin/content", new Uri(page.Url).AbsolutePath);

        var links = page.Locator(AdminPage.SectionLinks);
        Assert.Equal(Sections.Select(s => s.Name), (await links.AllTextContentsAsync()).Select(t => t.Trim()));

        var text = site.Services.GetRequiredService<IStringLocalizer<ZauberText>>();
        foreach (var (name, path, titleKey) in Sections)
        {
            var title = text[titleKey].Value;
            var link = page.Locator(".rz-header nav[aria-label=\"Sections\"]").GetByRole(AriaRole.Link, new() { Name = name, Exact = true });
            await link.ClickAsync();
            await AdminPage.WaitForUrlAsync(page, url => new Uri(url).AbsolutePath == path);
            await Assertions.Expect(link).ToHaveAttributeAsync("aria-current", "page");
            // The section's own page, drawn and loaded, before looking for an error
            await Assertions.Expect(page.Locator("h1.zauber-page-title")).ToHaveTextAsync(title);
            await AdminPage.WaitForLoadedAsync(page);
            await AdminPage.AssertNoErrorAsync(page);
        }

        Assert.True(errors.Count == 0, "Script errors on the page:\n" + string.Join("\n", errors));
        var logged = SiteLog.Instance.ErrorsSince(logMark);
        Assert.True(logged.Count == 0, "The site logged errors:\n" + string.Join("\n", logged));
    }

    // ZA-739: a navigation that lands just as the wait for it starts, as one the server makes after a click does (and a
    // link clicked before the router was ready, ZA-732). Playwright's WaitForURLAsync missed about one in three of these
    // (it reads the address, then listens) and waited out its 20s on a page already there
    [Fact]
    public async Task Waiting_for_an_address_sees_a_navigation_that_lands_as_it_starts()
    {
        await using var context = await site.NewContextAsync();
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");

        for (var i = 0; i < 60; i++)
        {
            var mark = $"za739={i}";
            // The page's own timer: the address changes after the call that asked for it has returned
            await page.EvaluateAsync("([mark, delay]) => setTimeout(() => history.pushState(null, '', '/admin/content?' + mark), delay)",
                new object[] { mark, i % 2 });
            await AdminPage.WaitForUrlAsync(page, url => url.EndsWith(mark, StringComparison.Ordinal),
                new PageWaitForURLOptions { WaitUntil = WaitUntilState.Commit, Timeout = 2_000 });
        }
    }

    [Fact]
    public async Task The_sample_site_is_seeded()
    {
        using var scope = site.Services.CreateScope();
        var content = scope.ServiceProvider.GetRequiredService<IContentService>();
        var ct = TestContext.Current.CancellationToken;

        // The pages, as the service has them: not blocks (its default), not in the recycle bin, drafts included
        var pages = await content.QueryContentAsync(new QueryContentParameters
        {
            IncludeUnpublished = true, AmountPerPage = 500, NestedFilter = BaseQueryContentParameters.NestedContentFilter.Exclude
        }, ct);
        Assert.Equal(SampleSite.Pages, pages.Items.Count());
        Assert.DoesNotContain(pages.Items, p => p.Deleted || p.IsNestedContent);

        // Home's blocks three levels deep: Welcome (section) > Our approach (section) > Level three text (text)
        var home = await GetAsync(content, site.Data.HomeId, ct);
        var welcome = await BlockAsync(content, home, "blocks", "Welcome", ct);
        var approach = await BlockAsync(content, welcome, "blocks", "Our approach", ct);
        var level3 = await BlockAsync(content, approach, "blocks", "Level three text", ct);
        Assert.True(level3.IsNestedContent);
        Assert.Equal("textBlock", level3.ContentTypeAlias);

        // A Features block's heading is a property the Block heading composition gives its type, not the type's own
        var features = await GetAsync(content, site.Data.FeaturesId, ct);
        var feature = await BlockAsync(content, features, "blocks", "Easy editing", ct);
        var featureType = await content.GetContentTypeAsync(new GetContentTypeParameters { Id = feature.ContentTypeId }, ct);
        Assert.NotNull(featureType);
        Assert.DoesNotContain(featureType.ContentProperties, p => p.Alias == "heading");
        var composition = Assert.Single(featureType.CompositionIds);
        var compositionType = await content.GetContentTypeAsync(new GetContentTypeParameters { Id = composition }, ct);
        Assert.NotNull(compositionType);
        Assert.True(compositionType.IsComposition);
        var heading = feature.PropertyData.Single(p => p.Alias == "heading");
        Assert.Equal(compositionType.ContentProperties.Single(p => p.Alias == "heading").Id, heading.ContentTypePropertyId);
        Assert.Equal("Easy editing", heading.Value);
    }

    private static async Task<ContentItem> GetAsync(IContentService content, Guid id, CancellationToken ct) =>
        await content.GetContentAsync(new GetContentParameters { Id = id, IncludeUnpublished = true, Cached = false }, ct)
        ?? throw new InvalidOperationException($"Content {id} not found.");

    /// <summary>The block named <paramref name="name"/> in <paramref name="owner"/>'s block list <paramref name="alias"/>.</summary>
    private static async Task<ContentItem> BlockAsync(IContentService content, ContentItem owner, string alias, string name,
        CancellationToken ct)
    {
        var ids = JsonSerializer.Deserialize<List<Guid>>(owner.PropertyData.Single(p => p.Alias == alias).Value) ?? [];
        foreach (var id in ids)
        {
            var block = await GetAsync(content, id, ct);
            if (block.Name == name)
            {
                return block;
            }
        }

        throw new InvalidOperationException($"No block \"{name}\" in {owner.Name}'s {alias}.");
    }
}
