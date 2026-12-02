using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;

namespace ZauberCMS.Admin.E2E.BlockLists;

/// <summary>
/// The block catalogue (UI redesign R4.3; guide §8.5; mock-ups blocklist/bl-02, bl-13, bl-14, bl-15; RV-35): its own
/// side panel, "Add block" with where the block goes; the search focused, over names and descriptions; the arrows move
/// between the cards and Enter chooses one; the panel closes and the new block opens in its own, "Add {type}", its first
/// field focused; Done puts it where it was asked for, not at the end. The tests make their own types and page.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class BlockCatalogueTests(AdminSite site)
{
    private const string Panels = "[data-zauber-panel]";

    private sealed record Sample(BlockListSamples Samples, Core.Content.Models.Content Page, string Quote);

    // A page whose list allows three types (so the catalogue opens), holding two cards
    private static async Task<Sample> PageAsync(BlockListSamples samples)
    {
        var card = await samples.ElementTypeAsync("Card");
        var faq = await samples.ElementTypeAsync("Faq");
        var quote = await samples.ElementTypeAsync("Quote");
        var pageType = await samples.PageTypeAsync("Catalogue page", new
        {
            Blocks = new[] { new { ElementTypeId = card.Id }, new { ElementTypeId = faq.Id }, new { ElementTypeId = quote.Id } }
        });
        var first = BlockListSamples.Block(card, "First card");
        var second = BlockListSamples.Block(card, "Second card");
        var page = await samples.PageAsync(pageType, "Catalogue", [first, second], first, second);
        return new Sample(samples, page, quote.Name!);
    }

    [Fact]
    public async Task Search_and_pick_with_keyboard()
    {
        var samples = new BlockListSamples(site);
        try
        {
            var sample = await PageAsync(samples);
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{sample.Page.Id}");
            await AdminPage.WaitForLoadedAsync(page);
            var list = page.Locator(".block-list-editor").First;

            // The insert point before the second card, from the keyboard: the catalogue opens in its own panel
            await list.GetByRole(AriaRole.Button, new() { Name = "Add a block before Second card", Exact = true }).FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            var catalogue = page.Locator(Panels).Last;
            await Assertions.Expect(catalogue.Locator(".bm-title")).ToHaveTextAsync("Add block");
            await Assertions.Expect(catalogue.Locator(".zauber-panel-subtitle"))
                .ToHaveTextAsync("To Blocks, after “First card” (position 2 of 3)");

            // The search has the focus and says how many types it searches
            var search = catalogue.GetByRole(AriaRole.Searchbox, new() { Name = "Search block types", Exact = true });
            await Assertions.Expect(search).ToBeFocusedAsync();
            await Assertions.Expect(search).ToHaveAttributeAsync("placeholder", "Search 3 block types");
            await Assertions.Expect(catalogue.Locator(".zauber-catalogue-card")).ToHaveCountAsync(3);

            // Typed with zero delay (ZA-1350): every character is preserved over InteractiveServer, no dropped keys
            await search.PressSequentiallyAsync("quote", new() { Delay = 0 });
            await Assertions.Expect(search).ToHaveValueAsync("quote");
            await Assertions.Expect(catalogue.Locator(".zauber-catalogue-card")).ToHaveCountAsync(1);
            await search.FillAsync(string.Empty);
            await Assertions.Expect(catalogue.Locator(".zauber-catalogue-card")).ToHaveCountAsync(3);

            // Typed: only the types whose name or description has it; Down to the first card, Enter chooses it
            await page.Keyboard.TypeAsync("quo", new() { Delay = 0 });
            await Assertions.Expect(search).ToHaveValueAsync("quo");
            await Assertions.Expect(catalogue.Locator(".zauber-catalogue-card")).ToHaveCountAsync(1);
            await page.Keyboard.PressAsync("ArrowDown");
            await Assertions.Expect(catalogue.Locator(".zauber-catalogue-card").First).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Enter");

            // The catalogue is gone and the new block's panel is open on that type, its first field focused
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(1);
            var panel = page.Locator(Panels).Last;
            await Assertions.Expect(panel.Locator(".bm-title")).ToHaveTextAsync($"Add {sample.Quote}");
            await Assertions.Expect(panel.Locator(".zauber-panel-subtitle"))
                .ToHaveTextAsync($"{sample.Quote} · new, block 2 of 3 in Blocks");
            var title = panel.GetByRole(AriaRole.Textbox, new() { Name = "Title", Exact = true });
            await Assertions.Expect(title).ToBeFocusedAsync();
            await page.Keyboard.TypeAsync("Words to live by");

            // Done: the block is where it was asked for, between the two cards
            await panel.GetByRole(AriaRole.Button, new() { Name = "Done", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);
            await Assertions.Expect(list.Locator(".block-list-item")).ToHaveCountAsync(3);
            var names = await list.Locator(".block-list-item-name").AllTextContentsAsync();
            Assert.Equal(["First card", "Block two", "Second card"], names.Select(n => n.Trim()));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }

    [Fact]
    public async Task Close_adds_nothing_and_no_match_says_so()
    {
        var samples = new BlockListSamples(site);
        try
        {
            var sample = await PageAsync(samples);
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{sample.Page.Id}");
            await AdminPage.WaitForLoadedAsync(page);
            var list = page.Locator(".block-list-editor").First;

            await list.Locator(".block-list-add .rz-button").ClickAsync();
            var catalogue = page.Locator(Panels).Last;
            await Assertions.Expect(catalogue.Locator(".zauber-panel-subtitle"))
                .ToHaveTextAsync("To Blocks, at the end (position 3 of 3)");

            // bl-15: no match is a status with the search's words, how the search works, and Clear search
            await catalogue.GetByRole(AriaRole.Searchbox).FillAsync("video");
            var results = catalogue.Locator(".zauber-catalogue-results");
            await Assertions.Expect(results).ToHaveAttributeAsync("role", "status");
            await Assertions.Expect(results.Locator("h3")).ToHaveTextAsync("No block types match “video”");
            await catalogue.GetByRole(AriaRole.Button, new() { Name = "Clear search", Exact = true }).ClickAsync();
            await Assertions.Expect(catalogue.Locator(".zauber-catalogue-card")).ToHaveCountAsync(3);
            await Assertions.Expect(catalogue.GetByRole(AriaRole.Searchbox)).ToBeFocusedAsync();

            // Close: nothing is added, and the focus is back on Add
            await catalogue.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Close", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);
            await Assertions.Expect(list.Locator(".block-list-item")).ToHaveCountAsync(2);
            await Assertions.Expect(list.Locator(".block-list-add .rz-button")).ToBeFocusedAsync();
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }

    [Theory]
    [InlineData(1440, false)]
    [InlineData(1440, true)]
    [InlineData(390, false)]
    public async Task Axe_finds_nothing_in_the_catalogue(int width, bool dark)
    {
        var samples = new BlockListSamples(site);
        try
        {
            var sample = await PageAsync(samples);
            await using var context = await site.NewContextAsync(width, width == 390 ? 844 : 900, dark: dark);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{sample.Page.Id}");
            await AdminPage.WaitForLoadedAsync(page);
            await page.Locator(".block-list-editor").First.Locator(".block-list-add .rz-button").ClickAsync();
            var catalogue = page.Locator(Panels).Last;
            await Assertions.Expect(catalogue.Locator(".zauber-catalogue-card")).ToHaveCountAsync(3);
            // The panel's slide-in is over
            await page.WaitForFunctionAsync("() => !document.querySelector('.zauber-panel-sheet')?.getAnimations?.().some(a => a.playState === 'running')");

            var cards = await AxeReport.RunAsync(page);
            Assert.True(cards.Count == 0, "The catalogue:\n" + Describe(cards));

            await catalogue.GetByRole(AriaRole.Searchbox).FillAsync("video");
            await Assertions.Expect(catalogue.Locator(".zauber-catalogue-results h3")).ToBeVisibleAsync();
            var none = await AxeReport.RunAsync(page);
            Assert.True(none.Count == 0, "No match:\n" + Describe(none));
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }

    private static string Describe(List<AxeViolation> violations) => string.Join("\n", violations.Select(v =>
        $"{v.Rule} ({v.Impact}): {v.Help}\n  " + string.Join("\n  ", v.Nodes.Select(n => $"{n.Target}: {n.Html}"))));
}
