using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;

namespace ZauberCMS.Admin.E2E;

/// <summary>The harness itself (UI redesign R0.1): the sample site starts, the administrator signs in, every section opens.</summary>
public class SmokeTests(AdminSite site)
{
    // The built-in sections in the header's order, where each lands (Settings goes on to Global Settings) and the
    // title of the page it lands on
    private static readonly (string Name, string Path, string Title)[] Sections =
    [
        ("Content", "/admin/content", "Content"),
        ("Media", "/admin/media", "Media"),
        ("Settings", "/admin/settings/globalsettings", "Global Settings"),
        ("Structure", "/admin/structure", "Structure"),
        ("Users", "/admin/users", "Users")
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

        foreach (var (name, path, title) in Sections)
        {
            var link = page.Locator("nav[aria-label=\"Sections\"]").GetByRole(AriaRole.Button, new() { Name = name, Exact = true });
            await link.ClickAsync();
            await page.WaitForURLAsync(url => new Uri(url).AbsolutePath == path);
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

    [Fact]
    public async Task The_sample_site_is_seeded()
    {
        await using var context = await site.NewContextAsync();
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{site.Data.HomeId}");

        // Home holds its blocks three levels deep: section > section > text
        await Assertions.Expect(page.Locator(".block-list-item[aria-label=\"Welcome\"]")).ToBeVisibleAsync();
        Assert.True(site.Data.PageCount is >= 38 and <= 45, $"{site.Data.PageCount} pages");
    }
}
