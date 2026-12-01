using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;

namespace ZauberCMS.Admin.E2E.Trees;

/// <summary>
/// ZA-651 (WCAG 2.1.2): Tab could not leave a tree after its arrow keys were used. Radzen's tree (13.4) prevents a
/// key's default by a flag its arrow, Home, End, Enter and Space keys set and the next other key clears on the server,
/// after the browser has applied it, so the Tab after an arrow key did nothing. <c>admin-accessibility.js</c> moves the
/// focus on, as it does for a data grid (ZA-652). Both ways, one press each.
/// </summary>
public class TreeTabTests(AdminSite site)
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

    [Fact]
    public async Task ZA651_tab_and_shift_tab_leave_the_tree_after_its_arrow_keys()
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await SidebarTree.Row(page, site.Data.HomeId).WaitForAsync();
        await page.EvaluateAsync(Helpers);

        foreach (var key in new[] { "Tab", "Shift+Tab" })
        {
            await page.EvaluateAsync("() => __e2eTree.tree().focus()");
            await page.Keyboard.PressAsync("ArrowDown");
            await page.Keyboard.PressAsync("ArrowDown");
            await page.WaitForTimeoutAsync(300); // the server's render of the node it focused
            await page.Keyboard.PressAsync(key);
            try
            {
                await page.WaitForFunctionAsync("() => __e2eTree.where() !== 'in'", null,
                    new PageWaitForFunctionOptions { Timeout = 2000 });
            }
            catch (TimeoutException)
            {
                Assert.Fail($"{key} after the arrow keys left the focus on the tree (ZA-651)");
            }

            Assert.Equal(key == "Tab" ? "after" : "before", await page.EvaluateAsync<string>("() => __e2eTree.where()"));
        }
    }
}
