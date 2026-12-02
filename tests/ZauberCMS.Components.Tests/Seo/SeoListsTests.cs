using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using ZauberCMS.Components.Seo;
using ZauberCMS.Components.Seo.Dialogs;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Seo.Models;

namespace ZauberCMS.Components.Tests.Seo;

/// <summary>
/// UI redesign R7.5: the redirects list's filter, order and dates (admin/p24-a; RV-390, RV-391) and the sitemap
/// panel's content types (ZA-1183).
/// </summary>
public class SeoListsTests
{
    private static readonly ServiceProvider TextServices = AdminRenderer.CreateServices(_ => { });
    private static IStringLocalizer<ZauberText> Text => TextServices.GetRequiredService<IStringLocalizer<ZauberText>>();

    private static readonly Guid Welsh = Guid.NewGuid();

    private static readonly SeoRedirect[] Redirects =
    [
        new() { FromUrl = "/old-about", ToUrl = "/about-us", IsPermanent = true, DateUpdated = new DateTime(2026, 11, 3, 9, 0, 0, DateTimeKind.Utc) },
        new() { FromUrl = "/Blog", ToUrl = "/news", IsPermanent = false, DateUpdated = new DateTime(2026, 11, 29, 9, 0, 0, DateTimeKind.Utc) },
        new() { FromUrl = "/cy/amdanom", ToUrl = "/cy/stiwdio", DomainId = Welsh, DateUpdated = new DateTime(2026, 11, 12, 9, 0, 0, DateTimeKind.Utc) }
    ];

    private static readonly Dictionary<Guid, string> Domains = new() { [Welsh] = "fenwickhale.co.uk/cy" };

    [Fact]
    public void Redirects_are_newest_first_and_the_filter_reads_the_from_url_in_any_letter_case()
    {
        var newest = SeoRedirects.Arrange(Redirects, null, SeoRedirects.RedirectOrder.Updated, true, Domains, "Any");
        Assert.Equal(["/Blog", "/cy/amdanom", "/old-about"], newest.Select(r => r.FromUrl));

        // From URL only: "news" is a To URL, so nothing matches it
        Assert.Equal(["/Blog"], SeoRedirects.Arrange(Redirects, " blog ", SeoRedirects.RedirectOrder.Updated, true, Domains, "Any")
            .Select(r => r.FromUrl));
        Assert.Empty(SeoRedirects.Arrange(Redirects, "news", SeoRedirects.RedirectOrder.Updated, true, Domains, "Any"));
    }

    [Fact]
    public void Redirects_sort_by_their_column_text_and_a_domain_by_its_address()
    {
        Assert.Equal(["/Blog", "/cy/amdanom", "/old-about"],
            SeoRedirects.Arrange(Redirects, null, SeoRedirects.RedirectOrder.From, false, Domains, "Any").Select(r => r.FromUrl));
        Assert.Equal(["/about-us", "/cy/stiwdio", "/news"],
            SeoRedirects.Arrange(Redirects, null, SeoRedirects.RedirectOrder.To, false, Domains, "Any").Select(r => r.ToUrl));
        // "Any" before the Welsh domain's address
        Assert.Equal("/cy/amdanom",
            SeoRedirects.Arrange(Redirects, null, SeoRedirects.RedirectOrder.Domain, true, Domains, "Any")[0].FromUrl);
        // Temporary (false) before permanent (true)
        Assert.Equal("/Blog",
            SeoRedirects.Arrange(Redirects, null, SeoRedirects.RedirectOrder.Type, false, Domains, "Any")[0].FromUrl);
    }

    [Fact]
    public void Last_updated_reads_today_yesterday_or_the_date_with_its_time()
    {
        // In the server's time, as the column shows it (the stored date is UTC)
        var now = new DateTime(2026, 12, 2, 15, 0, 0, DateTimeKind.Local);
        DateTime Utc(DateTime local) => DateTime.SpecifyKind(local, DateTimeKind.Local).ToUniversalTime();

        Assert.Equal("Today, 08:57", SeoRedirects.When(Text, Utc(new DateTime(2026, 12, 2, 8, 57, 0)), now));
        Assert.Equal("Yesterday, 17:40", SeoRedirects.When(Text, Utc(new DateTime(2026, 12, 1, 17, 40, 0)), now));
        Assert.Equal(new DateTime(2026, 11, 29, 14, 2, 0).ToString("d MMM yyyy, HH:mm", System.Globalization.CultureInfo.CurrentCulture),
            SeoRedirects.When(Text, Utc(new DateTime(2026, 11, 29, 14, 2, 0)), now));
    }

    [Fact]
    public void ZA1183_a_sitemap_lists_page_types_only()
    {
        ContentType[] types =
        [
            new() { Name = "Article" },
            new() { Name = "Text block", IsElementType = true },
            new() { Name = "SEO", IsComposition = true },
            new() { Name = "Landing pages", IsFolder = true },
            new() { Name = "Home page" }
        ];

        // Element types (blocks), compositions and folders have no address a sitemap could list
        Assert.Equal(["Article", "Home page"], NewSitemap.PageTypes(types).Select(t => t.Name));
    }
}
