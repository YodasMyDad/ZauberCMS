using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;

namespace ZauberCMS.Admin.E2E.BlockLists;

/// <summary>
/// A Block List's rules in the editor (UI redesign R4.7; bl-01, bl-00b "List full", "Type not allowed"): the count above
/// the blocks says "{n} of {max} blocks"; at the maximum Add and the insert points are left out, not disabled, and
/// "Maximum of {max} blocks reached" says why; a block of a type the list no longer allows says "Not allowed" on its row
/// and why under the list. The tests make their own types and pages under Legal.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public partial class BlockListTests(AdminSite site)
{
    // Add block and the places between blocks (the merged list: p4b's rows, p4a's limits)
    private const string AddButton = ".block-list-add .rz-button";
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
            await Assertions.Expect(list.Locator(".block-list-count")).ToHaveTextAsync("2 of 2 blocks");
            await Assertions.Expect(list.Locator(".block-list-count b")).ToHaveTextAsync("2");
            var limit = list.GetByRole(AriaRole.Status).Filter(new() { HasText = "Maximum of 2 blocks reached" });
            await Assertions.Expect(limit).ToBeVisibleAsync();
            await Assertions.Expect(list.Locator(AddButton)).ToHaveCountAsync(0);
            await Assertions.Expect(list.Locator(InsertPoint)).ToHaveCountAsync(0);
            await AdminPage.AssertNoErrorAsync(page);

            // Under it: Add and the insert point, no such line
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{room.Id}");
            await AdminPage.WaitForLoadedAsync(page);
            list = page.Locator(".block-list-editor").First;
            await Assertions.Expect(list.Locator(".block-list-count")).ToHaveTextAsync("1 of 2 blocks");
            await Assertions.Expect(list.Locator(AddButton)).ToHaveCountAsync(1);
            await Assertions.Expect(list.Locator(InsertPoint)).Not.ToHaveCountAsync(0);
            await Assertions.Expect(list.Locator(".block-list-max")).ToHaveCountAsync(0);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }

    [Fact]
    public async Task Not_allowed_block_says_so_on_its_row_and_why_under_the_list()
    {
        var samples = new BlockListSamples(site);
        try
        {
            var card = await samples.ElementTypeAsync("Card");
            var video = await samples.ElementTypeAsync("Video");
            var pageType = await samples.PageTypeAsync("Mixed page", null);
            var tour = BlockListSamples.Block(video, "Studio tour");
            var first = BlockListSamples.Block(card, "First card");
            var mixed = await samples.PageAsync(pageType, "Mixed", [tour, first], tour, first);

            // The list's types are set after the page was made: Card only
            await samples.SetListSettingsAsync(pageType, "blocks", new { Blocks = new[] { new { ElementTypeId = card.Id } } });

            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{mixed.Id}");
            await AdminPage.WaitForLoadedAsync(page);
            var list = page.Locator(".block-list-editor").First;

            var tourRow = list.GetByRole(AriaRole.Group, new() { Name = "Studio tour", Exact = true });
            await Assertions.Expect(tourRow).ToHaveClassAsync(new System.Text.RegularExpressions.Regex(@"\bis-error\b"));
            await Assertions.Expect(tourRow.Locator(".block-list-item-error span")).ToHaveTextAsync("Not allowed");
            var cardRow = list.GetByRole(AriaRole.Group, new() { Name = "First card", Exact = true });
            await Assertions.Expect(cardRow.Locator(".block-list-item-error")).ToHaveCountAsync(0);
            await Assertions.Expect(list.Locator(".block-list-error span")).ToHaveTextAsync(
                $"{video.Name} isn't allowed in Blocks. Delete this block before you change the list.");
            // The block still opens and deletes
            await Assertions.Expect(tourRow.GetByRole(AriaRole.Button, new() { Name = "Edit Studio tour", Exact = true })).ToBeVisibleAsync();
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }

    [Fact]
    public async Task Empty_list_shows_empty_box_and_binned_empty_list_shows_read_only_text()
    {
        var samples = new BlockListSamples(site);
        try
        {
            var pageType = await samples.PageTypeAsync("Empty blocks page", null);
            var editable = await samples.PageAsync(pageType, "Empty editable", []);
            var binned = await samples.PageAsync(pageType, "Empty binned", []);
            await samples.SetListSettingsAsync(pageType, "blocks", new { MinBlocks = 1, MaxBlocks = 8 });
            await RecycleBin.BinPage.BinAsync(site, binned.Id);

            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();

            // Editable empty list: no "0 of 8 blocks" bar, dashed empty box with heading, minimum line and outlined Add
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{editable.Id}");
            await AdminPage.WaitForLoadedAsync(page);
            var list = page.Locator(".block-list-editor").First;
            await Assertions.Expect(list.Locator(".block-list-bar")).ToHaveCountAsync(0);
            var empty = list.Locator(".block-list-empty");
            await Assertions.Expect(empty).ToBeVisibleAsync();
            await Assertions.Expect(empty.Locator(".block-list-empty-title")).ToHaveTextAsync("No blocks yet");
            await Assertions.Expect(empty.Locator(".block-list-empty-text")).ToHaveTextAsync("Add at least 1 block.");
            await Assertions.Expect(empty.Locator(AddButton)).ToHaveCountAsync(1);
            await AdminPage.AssertNoErrorAsync(page);

            // Binned (read-only) empty list: quiet .zauber-ro text instead of a blank void
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{binned.Id}");
            await AdminPage.WaitForLoadedAsync(page);
            list = page.Locator(".block-list-editor").First;
            await Assertions.Expect(list.Locator(".block-list-bar")).ToHaveCountAsync(0);
            await Assertions.Expect(list.Locator(".block-list-empty")).ToHaveCountAsync(0);
            await Assertions.Expect(list.Locator(".zauber-ro")).ToHaveTextAsync("No blocks yet");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }
}
