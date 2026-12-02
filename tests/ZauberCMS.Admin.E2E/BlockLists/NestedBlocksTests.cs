using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;

namespace ZauberCMS.Admin.E2E.BlockLists;

/// <summary>
/// Nested blocks (UI redesign R4.4, R4.7, R4.12, R4.14). A list inside a block that breaks its minimum, on the page's
/// save (bl-27, bl-29): the save is refused, and the list's problem joins the page's summary, headed by its block and
/// list, not the "Not saved" toast. The tests make their own types and pages under Legal.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public partial class NestedBlocksTests(AdminSite site)
{
    private const string AddButton = ".block-list-add .rz-button";

    [Fact]
    public async Task Nested_list_under_min_joins_page_summary()
    {
        var samples = new BlockListSamples(site);
        try
        {
            var tab = await samples.ElementTypeAsync("Tab");
            var services = await samples.ElementTypeAsync("Services",
                ("children", new { Blocks = new[] { new { ElementTypeId = tab.Id } }, MinBlocks = 1 }));
            var pageType = await samples.PageTypeAsync("Services page", new { Blocks = new[] { new { ElementTypeId = services.Id } } });
            var child = BlockListSamples.Block(tab, "Planning");
            var block = BlockListSamples.Block(services, "Our services", ("children", [child]));
            var stored = await samples.PageAsync(pageType, "Studio", [block], block, child);

            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{stored.Id}");
            await AdminPage.WaitForLoadedAsync(page);

            // A new Services block: its own list of tabs is empty, under its minimum of 1 (bl-09 / RV-475)
            await page.Locator(".block-list-editor").First.Locator(AddButton).ClickAsync();
            var panel = page.Locator("[data-zauber-panel]").Last;
            await Assertions.Expect(panel.Locator(".block-list-empty-text")).ToHaveTextAsync("Add at least 1 block.");
            await panel.GetByRole(AriaRole.Textbox, new() { Name = "Title", Exact = true }).FillAsync("Our new services");

            // Done checks the block's own list in the browser (R4.6, bl-29): it stays open, the count under the list, the
            // tab counting it
            await panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Done", Exact = true })
                .ClickAsync();
            await Assertions.Expect(panel.Locator(".zauber-field-message"))
                .ToContainTextAsync("This list needs at least 1 block. Add 1 more.");
            await Assertions.Expect(panel.Locator(".zauber-block-tabs .zauber-field-error-count")).ToHaveTextAsync("1");
            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(1);

            // Kept with its problem (Close all's Keep, R4.12): its row says so
            await panel.Locator(".bm-close").ClickAsync();
            await page.Locator(".rz-dialog").GetByRole(AriaRole.Button, new() { Name = "Keep changes", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator(".zauber-ws .block-list-item-row > .block-list-item-error span").First)
                .ToHaveTextAsync("1 problem");

            // The page's Save is refused: the nested list's problem is in the summary, no toast
            await page.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true })
                .ClickAsync();
            var summary = page.Locator(".zauber-form-errors");
            await Assertions.Expect(summary).ToContainTextAsync("Fix 1 problem before this page can be saved");
            await Assertions.Expect(summary).ToContainTextAsync("› Children: This list needs at least 1 block. Add 1 more.");
            await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast")).ToHaveCountAsync(0);
            await AdminPage.AssertNoErrorAsync(page);

            // Nothing was saved
            var after = await site.Data.GetPageAsync(stored.Id);
            Assert.Null(after!.UnpublishedContentId);
            Assert.Contains(block.Id.ToString(), after.PropertyData.Single(p => p.Alias == "blocks").Value);
            Assert.DoesNotContain(",", after.PropertyData.Single(p => p.Alias == "blocks").Value);
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }
}
