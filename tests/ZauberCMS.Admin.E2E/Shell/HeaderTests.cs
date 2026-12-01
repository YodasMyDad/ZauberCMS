using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;

namespace ZauberCMS.Admin.E2E.Shell;

/// <summary>
/// The admin's header (UI redesign R2.1, A02; guide §6.9, §7.1): the header's ink (the page background with a hairline
/// in dark), the logo, the sections as real links with <c>aria-current</c> and a 3px bar, then the appearance toggle
/// and the account menu only.
/// </summary>
public class HeaderTests(AdminSite site)
{
    // The built-in sections in the header's order, and each one's address
    private static readonly (string Name, string Path)[] Sections =
    [
        ("Content", "/admin/content"),
        ("Media", "/admin/media"),
        ("Structure", "/admin/structure"),
        ("Settings", "/admin/settings"),
        ("Users", "/admin/users")
    ];

    [Fact]
    public async Task Section_links_are_links_and_navigate()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");

        var nav = page.Locator(".rz-header nav[aria-label=\"Sections\"]");
        Assert.Equal(0, await nav.Locator("button").CountAsync());
        var links = nav.GetByRole(AriaRole.Link);
        Assert.Equal(Sections.Select(s => s.Name), (await links.AllInnerTextsAsync()).Select(t => t.Trim()));
        Assert.Equal(Sections.Select(s => s.Path),
            await links.EvaluateAllAsync<string[]>("links => links.map(a => a.getAttribute('href'))"));

        // The current section: aria-current and its 3px bar; the others neither
        var content = links.Nth(0);
        var media = links.Nth(1);
        await Assertions.Expect(content).ToHaveAttributeAsync("aria-current", "page");
        Assert.Equal("3px", await content.EvaluateAsync<string>("a => getComputedStyle(a, '::after').height"));
        Assert.Null(await media.GetAttributeAsync("aria-current"));
        Assert.Equal("none", await media.EvaluateAsync<string>("a => getComputedStyle(a, '::after').content"));

        // A click goes to the section inside the admin, without loading the page again
        await page.EvaluateAsync("() => { window.zauberHeaderTestMark = true; }");
        await media.ClickAsync();
        await page.WaitForURLAsync(url => new Uri(url).AbsolutePath == "/admin/media");
        await Assertions.Expect(media).ToHaveAttributeAsync("aria-current", "page");
        await Assertions.Expect(content).Not.ToHaveAttributeAsync("aria-current", "page");
        Assert.True(await page.EvaluateAsync<bool>("() => window.zauberHeaderTestMark === true"), "The link reloaded the page");
        await AdminPage.WaitForLoadedAsync(page);
        await AdminPage.AssertNoErrorAsync(page);

        // A real link: Ctrl+click opens the section in a new tab and this one stays where it is
        var opened = context.WaitForPageAsync();
        await links.Nth(2).ClickAsync(new LocatorClickOptions { Modifiers = [KeyboardModifier.ControlOrMeta] });
        var tab = await opened;
        await tab.WaitForURLAsync(url => new Uri(url).AbsolutePath == "/admin/structure");
        Assert.Equal("/admin/media", new Uri(page.Url).AbsolutePath);

        // The logo goes to the admin's start, the user's first section
        await page.Locator(".rz-header a.zauber-brand").ClickAsync();
        await page.WaitForURLAsync(url => new Uri(url).AbsolutePath == "/admin/content");
    }

    [Theory]
    [InlineData(false, "rgb(18, 21, 39)")]
    [InlineData(true, "rgb(9, 9, 11)")]
    public async Task The_header_is_the_ink_with_the_appearance_toggle_and_account_menu_only(bool dark, string ink)
    {
        await using var context = await site.NewContextAsync(1440, 900, dark: dark);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await AdminPage.WaitForLoadedAsync(page);

        var header = page.Locator(".rz-header");
        var box = await header.BoundingBoxAsync();
        Assert.Equal(56, box!.Height);
        Assert.Equal(ink, await header.EvaluateAsync<string>("h => getComputedStyle(h).backgroundColor"));
        // In dark the header is the page background, so a hairline marks its edge; light has none (L-7)
        var border = await header.EvaluateAsync<string>("h => getComputedStyle(h).borderBottomWidth");
        Assert.Equal(dark ? "1px" : "0px", border);

        // The tools: the appearance toggle, then the account menu; no Search, no Help (SB5, SB10)
        var tools = header.Locator(".zauber-header-tools .rz-button");
        Assert.Equal(2, await tools.CountAsync());
        Assert.Contains(dark ? "light_mode" : "dark_mode", await tools.Nth(0).InnerTextAsync(), StringComparison.Ordinal);
        await Assertions.Expect(tools.Nth(1)).ToHaveAttributeAsync("aria-haspopup", "menu");
        // The avatar: the user's initials (Ada Admin)
        Assert.Equal("AA", (await tools.Nth(1).Locator(".zauber-avatar").InnerTextAsync()).Trim());
        foreach (var missing in new[] { "Search", "Help" })
        {
            Assert.Equal(0, await header.GetByRole(AriaRole.Button, new() { Name = missing }).CountAsync());
            Assert.Equal(0, await header.GetByRole(AriaRole.Link, new() { Name = missing }).CountAsync());
        }

        var violations = await AxeReport.RunAsync(header);
        Assert.True(violations.Count == 0, string.Join("\n", violations.Select(v =>
            $"{v.Rule}: {string.Join(" | ", v.Nodes.Select(n => n.Html))}")));
    }
}
