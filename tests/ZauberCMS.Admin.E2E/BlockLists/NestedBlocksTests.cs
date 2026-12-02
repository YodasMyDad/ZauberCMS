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

            // A new Services block: its own list of tabs is empty, under its minimum of 1
            await page.Locator(".block-list-editor").First.Locator(AddButton).ClickAsync();
            var panel = page.Locator("[data-zauber-panel]").Last;
            await Assertions.Expect(panel.Locator(".block-list-min")).ToHaveTextAsync("At least 1");
            await panel.GetByRole(AriaRole.Button, new() { NameRegex = new System.Text.RegularExpressions.Regex("^(Save|Done)$") })
                .ClickAsync();
            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);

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
