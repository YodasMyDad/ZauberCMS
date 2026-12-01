using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;

namespace ZauberCMS.Admin.E2E.Trees;

/// <summary>
/// Guide §9 (WCAG 2.2 AA, zero axe violations) on the sidebar of every section, with its trees, captions, row actions
/// and an open "…" menu (Roadmap P2: "Axe on the trees"), in both themes.
/// </summary>
public class TreeAccessibilityTests(AdminSite site)
{
    public static TheoryData<string, bool> Sidebars => new()
    {
        { "/admin/content", false }, { "/admin/content", true },
        { "/admin/media", false }, { "/admin/media", true },
        { "/admin/structure", false }, { "/admin/structure", true },
        { "/admin/settings/auditlog", false }, { "/admin/settings/auditlog", true },
        { "/admin/users", false }, { "/admin/users", true }
    };

    [Theory]
    [MemberData(nameof(Sidebars))]
    public async Task The_sidebar_has_no_axe_violation_with_its_menu_closed_and_open(string path, bool dark)
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900, dark: dark);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, path);
        await page.Locator(".rz-sidebar [role=tree]").First.WaitForAsync();
        // Once each tree's script is attached: it takes Radzen's aria-hidden="false" off an open level (ZA-311)
        await page.WaitForFunctionAsync("() => !document.querySelector('.rz-sidebar .rz-expander[aria-hidden=\"false\"]')");
        // A row's actions show, as they do on hover
        var row = page.Locator(".rz-sidebar .rz-treenode-content:has([data-zauber-node-action])").First;
        if (await row.CountAsync() > 0)
        {
            await row.HoverAsync();
        }

        await AssertNoViolationsAsync(page, ".rz-sidebar", $"{path} ({(dark ? "dark" : "light")})");

        if (await row.CountAsync() > 0)
        {
            await row.Locator("[data-zauber-node-action=more]").ClickAsync();
            await SidebarTree.Menu(page).WaitForAsync();
            // Once Radzen's popup has finished showing (it fades in)
            await page.WaitForFunctionAsync(
                "() => !document.querySelector('.rz-context-menu')?.closest('.rz-tooltip, [id]')?.getAnimations({ subtree: true }).some(a => a.playState === 'running')");
            await page.WaitForTimeoutAsync(300);
            await AssertNoViolationsAsync(page, ".rz-context-menu", $"{path} menu ({(dark ? "dark" : "light")})");
            await SidebarTree.CloseMenuAsync(page);
        }
    }

    private static async Task AssertNoViolationsAsync(IPage page, string selector, string what)
    {
        var result = await page.Locator(selector).First.RunAxe(new AxeRunOptions
        {
            RunOnly = new RunOnlyOptions { Type = "tag", Values = [.. AxeReport.Tags] },
            ResultTypes = [ResultType.Violations]
        });
        var violations = result.Violations
            .Select(v => $"{v.Id}: {v.Help} [{string.Join(" | ", v.Nodes.Select(n => (n.Html.Length > 160 ? n.Html[..160] : n.Html) + " " + string.Join(";", n.Any.Select(a => a.Message))))}]")
            .ToList();
        Assert.True(violations.Count == 0, $"{what}:\n" + string.Join("\n", violations));
    }
}
