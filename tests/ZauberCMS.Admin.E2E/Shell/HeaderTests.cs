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
        await AdminPage.WaitForUrlAsync(page, url => new Uri(url).AbsolutePath == "/admin/media");
        await Assertions.Expect(media).ToHaveAttributeAsync("aria-current", "page");
        await Assertions.Expect(content).Not.ToHaveAttributeAsync("aria-current", "page");
        Assert.True(await page.EvaluateAsync<bool>("() => window.zauberHeaderTestMark === true"), "The link reloaded the page");
        await AdminPage.WaitForLoadedAsync(page);
        await AdminPage.AssertNoErrorAsync(page);

        // A real link: Ctrl+click opens the section in a new tab and this one stays where it is
        var opened = context.WaitForPageAsync();
        await links.Nth(2).ClickAsync(new LocatorClickOptions { Modifiers = [KeyboardModifier.ControlOrMeta] });
        var tab = await opened;
        await AdminPage.WaitForUrlAsync(tab, url => new Uri(url).AbsolutePath == "/admin/structure");
        Assert.Equal("/admin/media", new Uri(page.Url).AbsolutePath);

        // The logo goes to the admin's start, the user's first section
        await page.Locator(".rz-header a.zauber-brand").ClickAsync();
        await AdminPage.WaitForUrlAsync(page, url => new Uri(url).AbsolutePath == "/admin/content");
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

    /// <summary>
    /// ZA-710: the header's focus rings were the page's focus colour on the header's ink, about 1.5:1 in light and
    /// 2.0:1 in dark (WCAG 2.4.11, 1.4.11 need 3:1). Every Tab stop in the header (the skip link over it, the menu
    /// button at 390, the logo, the section links, the appearance toggle, the account menu) draws a solid ring of at
    /// least 2px in color-focus-on-dark, at least 3:1 against the header's background, in both themes.
    /// </summary>
    [Theory]
    [InlineData(false, 1440, 900)]
    [InlineData(true, 1440, 900)]
    [InlineData(false, 390, 844)]
    [InlineData(true, 390, 844)]
    public async Task ZA710_the_header_s_focus_rings_are_3_to_1_against_the_header(bool dark, int width, int height)
    {
        await using var context = await site.NewContextAsync(width, height, dark: dark);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{site.Data.AboutId}");
        await page.Locator("input.zauber-name-field").WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
        var background = Rgb(await page.Locator(".rz-header").EvaluateAsync<string>("h => getComputedStyle(h).backgroundColor"));

        var seen = new List<string>();
        var failures = new List<string>();
        for (var i = 0; i < 20; i++)
        {
            await page.Keyboard.PressAsync("Tab");
            var stop = await page.EvaluateAsync<FocusRing?>(
                """
                () => {
                  const el = document.activeElement;
                  if (!el || !(el.closest('.rz-header') || el.matches('.zauber-skip'))) return null;
                  const s = getComputedStyle(el);
                  const name = (el.getAttribute('aria-label') || el.textContent || '').replace(/\s+/g, ' ').trim();
                  return { name, color: s.outlineColor, style: s.outlineStyle, width: parseFloat(s.outlineWidth) };
                }
                """);
            if (stop == null)
            {
                break;
            }

            seen.Add(stop.Name);
            var contrast = Contrast(Rgb(stop.Color), background);
            if (stop.Style != "solid" || stop.Width < 2 || contrast < 3)
            {
                failures.Add($"\"{stop.Name}\": {stop.Style} {stop.Width}px {stop.Color}, {contrast:0.00}:1");
            }
        }

        // The skip link, the logo, the sections (at 390 the menu button instead), the toggle and the account menu; at
        // 768px and below the toggle is the account menu's first item, not in the header (R2.10)
        Assert.True(seen.Count >= (width > 768 ? 9 : 4), "Tab stops in the header: " + string.Join(", ", seen));
        Assert.True(failures.Count == 0, string.Join("\n", failures));
    }

    // Read by Playwright from the page's object: a type it can make and fill
    private sealed class FocusRing
    {
        public string Name { get; set; } = "";
        public string Color { get; set; } = "";
        public string Style { get; set; } = "";
        public double Width { get; set; }
    }

    private static (double R, double G, double B) Rgb(string css)
    {
        var parts = css[(css.IndexOf('(') + 1)..css.IndexOf(')')].Split(',', ' ', '/')
            .Where(p => p.Length > 0).Select(p => double.Parse(p, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        return (parts[0], parts[1], parts[2]);
    }

    private static double Contrast((double R, double G, double B) a, (double R, double G, double B) b)
    {
        static double Channel(double c)
        {
            c /= 255;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        static double Luminance((double R, double G, double B) c) =>
            0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);

        var (high, low) = (Math.Max(Luminance(a), Luminance(b)), Math.Min(Luminance(a), Luminance(b)));
        return (high + 0.05) / (low + 0.05);
    }
}
