using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;

namespace ZauberCMS.Admin.E2E.BlockLists;

/// <summary>
/// Axe on the block panel stack's own screens (UI redesign R4.4, R4.12; guide §9): three levels at 390 with the folded
/// breadcrumb and its menu of levels open (bl-24, bl-25), and the page's summary of a refused save with a block's
/// problem as a link (bl-27), in light and dark.
/// </summary>
public partial class NestedBlocksTests
{
    [Theory]
    [InlineData(390, false)]
    [InlineData(1440, true)]
    public async Task Axe_finds_nothing_in_the_stack_and_the_refused_summary(int width, bool dark)
    {
        var samples = new BlockListSamples(site);
        try
        {
            var nested = await NestedAsync(samples);
            await using var context = await site.NewContextAsync(width, width < 769 ? 844 : 900, dark: dark);
            var page = await OpenPageAsync(context, nested.Page);
            await OpenAsync(page, -1, "Before you visit", 1);
            await OpenAsync(page, 0, "Is it step-free?", 2);
            var level3 = await OpenAsync(page, 1, "Getting here", 3);
            await Title(level3).FillAsync("");
            await page.WaitForFunctionAsync("() => !document.querySelector('.zauber-panel-sheet')?.getAnimations?.().some(a => a.playState === 'running')");
            var stack = await AxeReport.RunAsync(page);
            Assert.True(stack.Count == 0, "Three levels:\n" + Describe(stack));

            if (width < 769)
            {
                // The folded levels' menu (bl-25)
                await level3.GetByRole(AriaRole.Button, new() { Name = "Show the levels above", Exact = true }).ClickAsync();
                await page.Locator(".zauber-action-menu").WaitForAsync();
                // Once the menu has faded in (its colours are measured as they end)
                await page.WaitForFunctionAsync(
                    "() => !document.querySelector('.rz-context-menu')?.closest('.rz-tooltip, [id]')?.getAnimations({ subtree: true }).some(a => a.playState === 'running')");
                await page.WaitForTimeoutAsync(300);
                var menu = await AxeReport.RunAsync(page);
                Assert.True(menu.Count == 0, "The levels' menu:\n" + Describe(menu));
                await page.Keyboard.PressAsync("Escape");
                await page.Locator(".zauber-action-menu").WaitForAsync(new() { State = WaitForSelectorState.Detached });
            }

            // Kept with its problem, then the page's Save refused (bl-27)
            await level3.Locator(".bm-close").ClickAsync();
            await page.Locator(".rz-dialog").GetByRole(AriaRole.Button, new() { Name = "Keep changes", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);
            await page.Locator(".zauber-ws > .zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true })
                .ClickAsync();
            await page.Locator(".zauber-form-errors a").WaitForAsync();
            var summary = await AxeReport.RunAsync(page);
            Assert.True(summary.Count == 0, "The refused save's summary:\n" + Describe(summary));
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }

    private static string Describe(List<AxeViolation> violations) => string.Join("\n", violations.Select(v =>
        $"{v.Rule} ({v.Impact}): {v.Help}\n  " + string.Join("\n  ", v.Nodes.Select(n => $"{n.Target}: {n.Html}"))));
}
