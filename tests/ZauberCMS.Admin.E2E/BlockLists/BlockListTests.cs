using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;

namespace ZauberCMS.Admin.E2E.BlockLists;

/// <summary>
/// A Block List's maximum in the editor (UI redesign R4.7; bl-01, bl-00b "List full"): the count above the blocks says
/// "{n} of {max} blocks"; at the maximum Add and the insert points are left out, not disabled, and "Maximum of {max}
/// blocks reached" says why. The test makes its own types and page under Legal.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class BlockListTests(AdminSite site)
{
    // The Add button and the places between blocks, in the list as it is now and as the block rows' redesign draws it
    private const string AddButton = ".zauber-block-add .rz-button, .block-list-add .rz-button";
    private const string InsertPoint = ".block-drop-zone";

    [Fact]
    public async Task Max_reached_hides_add_and_explains()
    {
        var samples = new BlockListSamples(site);
        try
        {
            var card = await samples.ElementTypeAsync("Card");
            var pageType = await samples.PageTypeAsync("Cards page", new { MaxBlocks = 2 });
            var first = BlockListSamples.Block(card, "First card");
            var second = BlockListSamples.Block(card, "Second card");
            var full = await samples.PageAsync(pageType, "Full cards", [first, second], first, second);
            var one = BlockListSamples.Block(card, "Only card");
            var room = await samples.PageAsync(pageType, "Room for one", [one], one);

            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();

            // At the maximum: no Add, no insert point, the reason in their place
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{full.Id}");
            await AdminPage.WaitForLoadedAsync(page);
            var list = page.Locator(".block-list-editor").First;
            await Assertions.Expect(list.Locator(".zauber-block-count")).ToHaveTextAsync("2 of 2 blocks");
            await Assertions.Expect(list.Locator(".zauber-block-count b")).ToHaveTextAsync("2");
            var limit = list.GetByRole(AriaRole.Status).Filter(new() { HasText = "Maximum of 2 blocks reached" });
            await Assertions.Expect(limit).ToBeVisibleAsync();
            await Assertions.Expect(list.Locator(AddButton)).ToHaveCountAsync(0);
            await Assertions.Expect(list.Locator(InsertPoint)).ToHaveCountAsync(0);
            await AdminPage.AssertNoErrorAsync(page);

            // Under it: Add and the insert point, no such line
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{room.Id}");
            await AdminPage.WaitForLoadedAsync(page);
            list = page.Locator(".block-list-editor").First;
            await Assertions.Expect(list.Locator(".zauber-block-count")).ToHaveTextAsync("1 of 2 blocks");
            await Assertions.Expect(list.Locator(AddButton)).ToHaveCountAsync(1);
            await Assertions.Expect(list.Locator(InsertPoint)).Not.ToHaveCountAsync(0);
            await Assertions.Expect(list.Locator(".zauber-block-limit")).ToHaveCountAsync(0);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }
}
