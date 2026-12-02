using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;

namespace ZauberCMS.Admin.E2E.Shell;

/// <summary>
/// The shell at 768px and below (UI redesign R2.4, A05; guide §10; mock-ups 02c, 02d): the header is the menu button,
/// the logo's star, the section's name and the tools, every target 44px; the navigation is a drawer over the page with
/// a scrim, the sections as tiles at its top. The menu button, the scrim, Escape, Ctrl+[ and going to another page
/// close it.
/// </summary>
public class MobileShellTests(AdminSite site)
{
    private const string Drawer = "#zauber-drawer";

    [Theory]
    [InlineData(390, 844)]
    [InlineData(768, 1024)]
    public async Task Drawer_opens_navigates_and_closes(int width, int height)
    {
        await using var context = await site.NewContextAsync(width, height);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await AdminPage.WaitForLoadedAsync(page);
        var menu = page.Locator(".rz-header .zauber-menu-btn");
        var drawer = page.Locator(Drawer);
        var scrim = page.Locator(".zauber-scrim");
        var main = page.GetByRole(AriaRole.Main);

        // The header: one row (ZA-657), the section's name in the links' place, 44px targets
        Assert.Equal(56, (await page.Locator(".rz-header").BoundingBoxAsync())!.Height);
        await Assertions.Expect(page.Locator(".rz-header nav[aria-label=\"Sections\"]")).ToBeHiddenAsync();
        await Assertions.Expect(page.Locator(".zauber-mobile-section")).ToHaveTextAsync("Content");
        // (The appearance toggle is the account menu's first item here, hidden in the header: R2.10)
        foreach (var button in await page.Locator(".rz-header .rz-button:visible").AllAsync())
        {
            var box = (await button.BoundingBoxAsync())!;
            Assert.True(box.Width >= 44 && box.Height >= 44, $"A header button is {box.Width}x{box.Height}");
        }

        // Closed: out of sight and out of reach
        await Assertions.Expect(menu).ToHaveAttributeAsync("aria-expanded", "false");
        await Assertions.Expect(menu).ToHaveAttributeAsync("aria-label", "Open navigation");
        await Assertions.Expect(drawer).ToBeHiddenAsync();
        await Assertions.Expect(scrim).ToHaveCountAsync(0);

        // Open: the drawer over the page with the scrim behind it, the focus on the current section's tile
        await menu.ClickAsync();
        await WaitForDrawerAsync(page, open: true);
        await Assertions.Expect(menu).ToHaveAttributeAsync("aria-expanded", "true");
        await Assertions.Expect(menu).ToHaveAttributeAsync("aria-label", "Close navigation");
        await Assertions.Expect(scrim).ToBeVisibleAsync();
        await Assertions.Expect(main).ToHaveAttributeAsync("inert", "");
        var box2 = (await drawer.BoundingBoxAsync())!;
        Assert.Equal(56, box2.Y);
        Assert.Equal(Math.Min(336, width * 0.88), box2.Width, 1);
        var tiles = drawer.Locator("nav[aria-label=\"Sections\"] a");
        Assert.Equal(["Content", "Media", "Structure", "Settings", "Users"], (await tiles.AllInnerTextsAsync())
            .Select(t => t.Split('\n').Last().Trim()));
        foreach (var tile in await tiles.AllAsync())
        {
            Assert.True((await tile.BoundingBoxAsync())!.Height >= 44);
        }

        await Assertions.Expect(tiles.Nth(0)).ToHaveAttributeAsync("aria-current", "page");
        await Assertions.Expect(tiles.Nth(0)).ToBeFocusedAsync();

        var violations = (await AxeReport.RunAsync(page.Locator(".rz-header")))
            .Concat(await AxeReport.RunAsync(drawer.Locator(".zauber-drawer-sections"))).ToList();
        Assert.True(violations.Count == 0, string.Join("\n", violations.Select(v =>
            $"{v.Rule}: {string.Join(" | ", v.Nodes.Select(n => n.Html))}")));

        // Escape closes it, and the focus goes back to the menu button
        await page.Keyboard.PressAsync("Escape");
        await WaitForDrawerAsync(page, open: false);
        await Assertions.Expect(menu).ToBeFocusedAsync();
        await Assertions.Expect(main).Not.ToHaveAttributeAsync("inert", "");

        // The scrim closes it
        await menu.ClickAsync();
        await WaitForDrawerAsync(page, open: true);
        await page.Mouse.ClickAsync(width - 8, height / 2f);
        await WaitForDrawerAsync(page, open: false);
        await Assertions.Expect(scrim).ToHaveCountAsync(0);

        // Ctrl+[ opens and closes it
        await page.Keyboard.PressAsync("Control+BracketLeft");
        await WaitForDrawerAsync(page, open: true);
        await page.Keyboard.PressAsync("Control+BracketLeft");
        await WaitForDrawerAsync(page, open: false);

        // A section's tile goes there and closes the drawer; the focus goes to the new page's main region
        await menu.ClickAsync();
        await WaitForDrawerAsync(page, open: true);
        await tiles.Nth(1).ClickAsync();
        await AdminPage.WaitForUrlAsync(page, url => new Uri(url).AbsolutePath == "/admin/media");
        await WaitForDrawerAsync(page, open: false);
        await Assertions.Expect(page.Locator(".zauber-mobile-section")).ToHaveTextAsync("Media");
        await page.WaitForFunctionAsync("() => document.activeElement?.id === 'zauber-main'");

        // So does a page in the tree
        await page.Keyboard.PressAsync("Control+BracketLeft");
        await WaitForDrawerAsync(page, open: true);
        await tiles.Nth(0).ClickAsync();
        await AdminPage.WaitForUrlAsync(page, url => new Uri(url).AbsolutePath == "/admin/content");
        await WaitForDrawerAsync(page, open: false);
        await menu.ClickAsync();
        await WaitForDrawerAsync(page, open: true);
        await drawer.Locator($"[data-zauber-tree-item=\"{site.Data.HomeId}\"]").First.ClickAsync();
        await AdminPage.WaitForUrlAsync(page, url => new Uri(url).AbsolutePath.Contains(site.Data.HomeId.ToString(), StringComparison.OrdinalIgnoreCase));
        await WaitForDrawerAsync(page, open: false);
        await AdminPage.AssertNoErrorAsync(page);
    }

    [Fact]
    public async Task Wider_than_768_there_is_no_drawer_and_an_open_one_closes()
    {
        await using var context = await site.NewContextAsync(390, 844);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await page.Locator(".rz-header .zauber-menu-btn").ClickAsync();
        await WaitForDrawerAsync(page, open: true);

        // The window grows past the breakpoint: the navigation is beside the page, the menu button and scrim gone
        await page.SetViewportSizeAsync(1280, 800);
        await Assertions.Expect(page.Locator(".zauber-scrim")).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(".rz-header .zauber-menu-btn")).ToBeHiddenAsync();
        await Assertions.Expect(page.Locator(".rz-header nav[aria-label=\"Sections\"]")).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByRole(AriaRole.Main)).Not.ToHaveAttributeAsync("inert", "");
        await Assertions.Expect(page.Locator(Drawer + " nav[aria-label=\"Sections\"]")).ToBeHiddenAsync();
        Assert.True(await AdminPage.IsSidebarOpenAsync(page));
    }

    [Theory]
    [InlineData(390, 844)]
    [InlineData(1440, 900)]
    public async Task ZA718_ctrl_bracket_leaves_the_navigation_alone_while_a_side_panel_is_open(int width, int height)
    {
        await using var context = await site.NewContextAsync(width, height);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await AdminPage.WaitForLoadedAsync(page);

        // Your account, a side panel over the page, the focus in it. Each step waits for the one before it to show
        // (ZA-845: under a full run's load the item was chosen before the menu had opened, and the panel never came)
        var avatar = page.Locator(".rz-header [data-zauber-profile]");
        var menu = page.Locator(".rz-context-menu .zauber-account-menu").Locator("visible=true");
        await avatar.ClickAsync();
        await Assertions.Expect(avatar).ToHaveAttributeAsync("aria-expanded", "true");
        await Assertions.Expect(menu).ToBeVisibleAsync();
        // Open and still: Radzen's popup fades and grows in, and is moved under the button once it has its width
        await page.WaitForFunctionAsync(
            "() => { const p = document.querySelector('.zauber-account-menu')?.closest('.rz-popup'); " +
            "return !!p && p.style.visibility !== 'hidden' && !p.getAnimations({ subtree: true }).some(a => a.playState === 'running'); }");
        await menu.Locator(".rz-navigation-item-text").Filter(new() { HasText = "Your account" }).ClickAsync();
        var panel = page.Locator("[data-zauber-panel]");
        await Assertions.Expect(panel.Locator("input[name=CurrentUserName]")).ToBeVisibleAsync();
        var focusInPanel = page.Locator("[data-zauber-panel]:focus-within");
        await Assertions.Expect(focusInPanel).ToHaveCountAsync(1);
        // The drawer's menu button counts its clicks on the page's root, where an Expect can read them
        var root = page.Locator("html");
        await page.EvaluateAsync("() => { const root = document.documentElement; root.dataset.testMenuClicks = '0'; " +
                                 "document.querySelector('.rz-header .zauber-menu-btn').addEventListener('click', " +
                                 "() => root.dataset.testMenuClicks = String(Number(root.dataset.testMenuClicks) + 1), true); }");
        await Assertions.Expect(root).ToHaveAttributeAsync("data-test-menu-clicks", "0");

        await page.Keyboard.PressAsync("Control+BracketLeft");

        // The drawer's menu button was not pressed (at 390 it opened the drawer under the panel), the rail is as it
        // was (wider), and the focus is still in the panel. The shortcut's handler runs in the key press, so these
        // hold at once and an Expect that waits reads them as they stay
        await Assertions.Expect(root).ToHaveAttributeAsync("data-test-menu-clicks", "0");
        await Assertions.Expect(root).Not.ToHaveAttributeAsync("data-zauber-sidebar", new System.Text.RegularExpressions.Regex(".*"));
        await Assertions.Expect(focusInPanel).ToHaveCountAsync(1);
        await Assertions.Expect(page.Locator(".rz-header .zauber-menu-btn")).ToHaveAttributeAsync("aria-expanded", "false");
        await Assertions.Expect(page.Locator(".zauber-scrim")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task ZA727_tab_goes_round_the_open_drawer()
    {
        await using var context = await site.NewContextAsync(390, 844);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await AdminPage.WaitForLoadedAsync(page);
        await page.Locator(".rz-header .zauber-menu-btn").ClickAsync();
        await WaitForDrawerAsync(page, open: true);

        // The drawer's Tab stops, in order: the page behind it is inert, so it is a dialog's trap
        const string stops =
            "() => [...document.querySelectorAll('#zauber-drawer a[href], #zauber-drawer button:not([disabled]), " +
            "#zauber-drawer input:not([disabled]), #zauber-drawer [tabindex]:not([tabindex=\"-1\"])')]" +
            ".filter(e => e.tabIndex >= 0 && e.getClientRects().length > 0 && !e.closest('[inert], [aria-hidden=\"true\"]'))";
        Assert.True(await page.EvaluateAsync<int>($"() => ({stops})().length") > 1);
        const string isStop = "i => { const s = (" + stops + ")(); const e = s.at(i); return document.activeElement === e; }";

        // Tab on the last goes to the first
        await page.EvaluateAsync($"() => ({stops})().at(-1).focus()");
        await page.Keyboard.PressAsync("Tab");
        await page.WaitForFunctionAsync(isStop, 0, new() { Timeout = 5000 });

        // Shift+Tab on the first goes to the last
        await page.Keyboard.PressAsync("Shift+Tab");
        await page.WaitForFunctionAsync(isStop, -1, new() { Timeout = 5000 });

        // The last is the tree: after its arrow keys (which Radzen keeps from the browser) Tab still goes round
        if (await page.EvaluateAsync<bool>($"() => ({stops})().at(-1).matches('[role=tree]')"))
        {
            await page.Keyboard.PressAsync("ArrowDown");
            await page.Keyboard.PressAsync("Tab");
            await page.WaitForFunctionAsync(isStop, 0, new() { Timeout = 5000 });
        }

        await Assertions.Expect(page.Locator(Drawer)).ToHaveClassAsync(new System.Text.RegularExpressions.Regex("zauber-drawer-open"));
    }

    private static async Task WaitForDrawerAsync(IPage page, bool open)
    {
        await page.WaitForFunctionAsync(
            "([selector, open]) => { const d = document.querySelector(selector); if (!d) return false; " +
            "const shown = getComputedStyle(d).visibility === 'visible' && d.getBoundingClientRect().left >= -1; " +
            "return (open ? shown : !shown) && !d.getAnimations().some(a => a.playState === 'running'); }",
            new object[] { Drawer, open });
    }
}
