using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;

namespace ZauberCMS.Admin.E2E.Trees;

/// <summary>
/// The trees by keyboard (guide §9, §6.3; Roadmap R2.6, ZA-651). A row's "…" and "+" are out of the Tab order: the
/// Menu key or Shift+F10 on the focused node opens its "…" menu, whose items the arrow keys reach, and Escape gives the
/// focus back to the tree; a node with no items opens nothing (ZA-651's Tab is TreeTabTests).
/// </summary>
public class TreeKeyboardTests(AdminSite site)
{
    private const string Helpers =
        """
        window.__e2eTree ??= {
          tree() { return document.querySelector('.rz-sidebar [role="tree"]'); },
          focused() {
            const tree = this.tree();
            const id = tree.getAttribute('aria-activedescendant');
            const node = id && document.getElementById(id);
            return node ? node.querySelector('.zauber-tree-name')?.getAttribute('title') ?? '' : '';
          },
          inMenu() { return !!document.activeElement?.closest('.rz-context-menu'); },
          onTree() { return document.activeElement === this.tree(); },
          // Where the focus is, against the tree: in it, before it or after it
          where() {
            const tree = this.tree();
            const active = document.activeElement;
            if (!active || active === document.body) return 'none';
            if (tree.contains(active)) return 'in';
            return tree.compareDocumentPosition(active) & Node.DOCUMENT_POSITION_FOLLOWING ? 'after' : 'before';
          }
        };
        """;

    [Theory]
    [InlineData("ContextMenu")]
    [InlineData("Shift+F10")]
    public async Task Menu_key_opens_actions(string key)
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await SidebarTree.Row(page, site.Data.HomeId).WaitForAsync();
        await page.EvaluateAsync(Helpers);
        await page.EvaluateAsync("() => __e2eTree.tree().focus()");
        // The node the arrow key moves to, once the server has drawn it (the tree may name a node before the key)
        var before = await page.EvaluateAsync<string>("() => __e2eTree.focused()");
        await page.Keyboard.PressAsync("ArrowDown");
        await page.WaitForFunctionAsync("b => __e2eTree.focused() !== '' && __e2eTree.focused() !== b", before);
        var focused = await page.EvaluateAsync<string>("() => __e2eTree.focused()");

        await page.Keyboard.PressAsync(key);
        var menu = SidebarTree.Menu(page);
        await menu.WaitForAsync();
        Assert.Equal(focused, (await menu.Locator(".zauber-menu-title").InnerTextAsync()).Trim());
        // The menu has the focus, and its items are reached with the arrow keys
        await page.WaitForFunctionAsync("() => __e2eTree.inMenu()");
        await page.Keyboard.PressAsync("ArrowDown");
        Assert.True(await page.EvaluateAsync<bool>("() => __e2eTree.inMenu()"));

        // Escape closes it, and the focus is back on the tree
        await page.Keyboard.PressAsync("Escape");
        await menu.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
        await page.WaitForFunctionAsync("() => __e2eTree.where() === 'in'");
        await AdminPage.AssertNoErrorAsync(page);
    }

    // ZA-747: the Menu key and Shift+F10 were the tree's script's, which comes an import and a round trip after the
    // tree is drawn: pressed before it came, the key was lost. The script is held here until the menu has opened
    [Theory]
    [InlineData("ContextMenu")]
    [InlineData("Shift+F10")]
    public async Task ZA747_the_menu_key_works_before_the_tree_s_script_came(string key)
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        var script = await HeldScript.HoldAsync(page, "/Trees/BaseTree.");
        try
        {
            await AdminPage.GotoAsync(page, "/admin/content");
            await SidebarTree.Row(page, site.Data.HomeId).WaitForAsync();
            await page.EvaluateAsync(Helpers);
            await page.EvaluateAsync("() => __e2eTree.tree().focus()");
            var before = await page.EvaluateAsync<string>("() => __e2eTree.focused()");
            await page.Keyboard.PressAsync("ArrowDown");
            await page.WaitForFunctionAsync("b => __e2eTree.focused() !== '' && __e2eTree.focused() !== b", before);
            var focused = await page.EvaluateAsync<string>("() => __e2eTree.focused()");

            await page.Keyboard.PressAsync(key);
            var menu = SidebarTree.Menu(page);
            await menu.WaitForAsync(new LocatorWaitForOptions { Timeout = 5_000 });
            Assert.Equal(focused, (await menu.Locator(".zauber-menu-title").InnerTextAsync()).Trim());
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            script.Release();
        }
    }

    // ZA-716: Shift+F10 or a right-click on a node with no menu items opened an empty menu (BaseTree)
    [Fact]
    public async Task The_menu_key_on_a_node_without_items_opens_nothing()
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/settings/auditlog");
        var advanced = page.Locator(".rz-sidebar [role=\"tree\"][aria-label=\"Advanced\"]");
        await advanced.WaitForAsync();
        await advanced.FocusAsync();
        await page.Keyboard.PressAsync("ArrowDown");
        await page.Keyboard.PressAsync("Shift+F10");
        await page.WaitForTimeoutAsync(500);
        Assert.Equal(0, await page.Locator(".rz-context-menu .zauber-action-menu").CountAsync());
        Assert.Equal(0, await page.Locator(".rz-context-menu [role=menu]:visible").CountAsync());
    }

    // R9.6 / ZA-472: RadzenTree loses focus when rebuilt after a redraw; BaseTree.razor.js returns focus to the
    // tree after expand and after a context-menu Refresh rebuild so keyboard navigation keeps working cleanly
    [Fact]
    public async Task Focus_survives_expand_and_refresh()
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        var home = SidebarTree.Row(page, site.Data.HomeId);
        await home.WaitForAsync();
        await page.EvaluateAsync(Helpers);

        // Focus the tree and land on Home (the root node)
        await page.EvaluateAsync("() => __e2eTree.tree().focus()");
        await page.Keyboard.PressAsync("Home");
        await page.WaitForFunctionAsync("() => __e2eTree.focused() === 'Home'");
        Assert.True(await page.EvaluateAsync<bool>("() => __e2eTree.onTree()"));

        // Ensure Home starts expanded (or expand it with ArrowRight), then navigate to a collapsed node with
        // children (Legal) and expand it with ArrowRight so lazy child loading runs under keyboard focus
        if (await home.GetAttributeAsync("aria-expanded") != "true")
        {
            await page.Keyboard.PressAsync("ArrowRight");
            await page.WaitForFunctionAsync(
                "r => r.getAttribute('aria-expanded') === 'true' && !!r.closest('li')?.querySelector('ul .rz-treenode-content')",
                await home.ElementHandleAsync());
        }

        // Collapse Home with ArrowLeft, then expand it again with ArrowRight: focus stays on the tree
        await page.Keyboard.PressAsync("ArrowLeft");
        await page.WaitForFunctionAsync("r => r.getAttribute('aria-expanded') === 'false'", await home.ElementHandleAsync());
        Assert.True(await page.EvaluateAsync<bool>("() => __e2eTree.onTree()"));

        await page.Keyboard.PressAsync("ArrowRight");
        await page.WaitForFunctionAsync(
            "r => r.getAttribute('aria-expanded') === 'true' && !!r.closest('li')?.querySelector('ul .rz-treenode-content')",
            await home.ElementHandleAsync());
        Assert.True(await page.EvaluateAsync<bool>("() => __e2eTree.onTree()"));

        // Walk down to Legal (collapsed, with children) and expand it via ArrowRight
        for (var i = 0; i < 20 && await page.EvaluateAsync<string>("() => __e2eTree.focused()") != "Legal"; i++)
        {
            var prev = await page.EvaluateAsync<string>("() => __e2eTree.focused()");
            await page.Keyboard.PressAsync("ArrowDown");
            await page.WaitForFunctionAsync("p => __e2eTree.focused() !== '' && __e2eTree.focused() !== p", prev);
        }

        Assert.Equal("Legal", await page.EvaluateAsync<string>("() => __e2eTree.focused()"));
        var legal = SidebarTree.Row(page, site.Data.LegalId);
        Assert.Equal("false", await legal.GetAttributeAsync("aria-expanded"));
        await page.Keyboard.PressAsync("ArrowRight");
        await page.WaitForFunctionAsync(
            "r => r.getAttribute('aria-expanded') === 'true' && !!r.closest('li')?.querySelector('ul .rz-treenode-content')",
            await legal.ElementHandleAsync());
        Assert.True(await page.EvaluateAsync<bool>("() => __e2eTree.onTree()"));

        // Navigate into Legal's expanded children and back up with ArrowDown / ArrowUp
        await page.Keyboard.PressAsync("ArrowDown");
        await page.WaitForFunctionAsync("() => { const f = __e2eTree.focused(); return f !== '' && f !== 'Legal'; }");
        var firstChild = await page.EvaluateAsync<string>("() => __e2eTree.focused()");
        Assert.True(await page.EvaluateAsync<bool>("() => __e2eTree.onTree()"));

        await page.Keyboard.PressAsync("ArrowDown");
        await page.WaitForFunctionAsync("prev => { const f = __e2eTree.focused(); return f !== '' && f !== prev; }", firstChild);
        var secondChild = await page.EvaluateAsync<string>("() => __e2eTree.focused()");
        Assert.NotEqual(firstChild, secondChild);
        Assert.True(await page.EvaluateAsync<bool>("() => __e2eTree.onTree()"));

        await page.Keyboard.PressAsync("ArrowUp");
        await page.WaitForFunctionAsync("expected => __e2eTree.focused() === expected", firstChild);
        await page.Keyboard.PressAsync("ArrowUp");
        await page.WaitForFunctionAsync("() => __e2eTree.focused() === 'Legal'");
        Assert.True(await page.EvaluateAsync<bool>("() => __e2eTree.onTree()"));

        // Return to Home (root node, which has Refresh) and open its context menu by keyboard (Shift+F10)
        await page.Keyboard.PressAsync("Home");
        await page.WaitForFunctionAsync("() => __e2eTree.focused() === 'Home'");
        await page.EvaluateAsync("() => { window.__e2eTreeBeforeRefresh = __e2eTree.tree(); }");
        await page.Keyboard.PressAsync("Shift+F10");
        var menu = SidebarTree.Menu(page);
        await menu.WaitForAsync();
        await page.WaitForFunctionAsync("() => __e2eTree.inMenu()");
        Assert.Contains("Refresh", await SidebarTree.MenuItemsAsync(page));
        await SidebarTree.ChooseAsync(page, "Refresh");

        // Wait for the menu to close and the tree to be replaced by its rebuilt RadzenTree,
        // including Home's async child reload so ArrowDown below walks into its rendered children.
        await menu.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
        await page.WaitForFunctionAsync(
            "() => window.__e2eTreeBeforeRefresh && !window.__e2eTreeBeforeRefresh.isConnected && !!__e2eTree.tree()",
            null, new PageWaitForFunctionOptions { Timeout = 5_000 });
        var rebuiltHome = SidebarTree.Row(page, site.Data.HomeId);
        await rebuiltHome.WaitForAsync();
        await page.WaitForFunctionAsync(
            "r => r.getAttribute('aria-expanded') === 'true' && !!r.closest('li')?.querySelector('ul .rz-treenode-content')",
            await rebuiltHome.ElementHandleAsync());

        // Focus returns to the rebuilt tree (BaseTree.razor.js focusTreeIfLost)
        await page.WaitForFunctionAsync("() => __e2eTree.onTree()", null, new PageWaitForFunctionOptions { Timeout = 5_000 });

        // Arrow-key navigation keeps working on the rebuilt tree without losing focus
        var afterRefresh = await page.EvaluateAsync<string>("() => __e2eTree.focused()");
        await page.Keyboard.PressAsync("ArrowDown");
        await page.WaitForFunctionAsync("prev => { const f = __e2eTree.focused(); return f !== '' && f !== prev; }", afterRefresh);
        var moved1 = await page.EvaluateAsync<string>("() => __e2eTree.focused()");
        Assert.True(await page.EvaluateAsync<bool>("() => __e2eTree.onTree()"));

        await page.Keyboard.PressAsync("ArrowDown");
        await page.WaitForFunctionAsync("prev => { const f = __e2eTree.focused(); return f !== '' && f !== prev; }", moved1);
        var moved2 = await page.EvaluateAsync<string>("() => __e2eTree.focused()");
        Assert.NotEqual(moved1, moved2);
        Assert.True(await page.EvaluateAsync<bool>("() => __e2eTree.onTree()"));

        await page.Keyboard.PressAsync("ArrowUp");
        await page.WaitForFunctionAsync("expected => __e2eTree.focused() === expected", moved1);
        Assert.True(await page.EvaluateAsync<bool>("() => __e2eTree.onTree()"));

        await AdminPage.AssertNoErrorAsync(page);
    }
}
