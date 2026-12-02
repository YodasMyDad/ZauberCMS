using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;

namespace ZauberCMS.Admin.E2E.RecycleBin;

/// <summary>
/// Roadmap R3.16's C14 (guide §7.5; mock-ups <c>admin/p08-a</c>, <c>p08-b</c>): a page in the recycle bin opens with the
/// notice "This item is in the recycle bin" and Restore; Restore puts it back where it was while its parent is live,
/// and asks where (Restore to a chosen place) when its parent is in the bin. The tests bin pages of their own, so they
/// run alone (TreeDataChangesCollection).
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class ContentRestoreFlowTests(AdminSite site)
{
    [Fact]
    public async Task Restore_puts_the_page_back_where_it_was()
    {
        var item = await BinPage.BinnedPageAsync(site, "Lime plaster, explained", site.Data.LegalId);
        try
        {
            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{item.Id}");

            // The notice: the bin's icon, the title and its line, and Restore inside it (p08-a)
            var notice = page.Locator(".zauber-recycled-notice");
            await Assertions.Expect(notice).ToHaveAttributeAsync("role", "status");
            await Assertions.Expect(notice.Locator(".zauber-alert-icon")).ToHaveTextAsync("delete");
            await Assertions.Expect(notice.Locator(".zauber-alert-title")).ToHaveTextAsync("This item is in the recycle bin");
            await Assertions.Expect(notice.Locator(".zauber-alert-text")).ToHaveTextAsync(
                "It can't be changed here. Restore it to edit it again.");
            Assert.Contains("zauber-alert-warning", await notice.GetAttributeAsync("class") ?? "");
            await RecycleBinPageTests.AssertNoAxeViolationsAsync(notice);
            // The page is the bin's while it is in it: the link at the sidebar's foot is current
            await Assertions.Expect(BinPage.Link(page)).ToHaveAttributeAsync("aria-current", "page");

            // Its parent is live: no question, it goes back under Legal
            await notice.Locator("button").Filter(new LocatorFilterOptions { HasText = "Restore" }).ClickAsync();
            await Assertions.Expect(notice).ToHaveCountAsync(0);
            await BinPage.WaitUntilAsync(async () => await BinPage.StoredAsync(site, item.Id) is { Deleted: false } live &&
                                                     live.ParentId == site.Data.LegalId, "The page was not restored where it was");
            await Assertions.Expect(page.Locator(".zauber-side-panel, [data-zauber-panel]")).ToHaveCountAsync(0);
            await Assertions.Expect(BinPage.Link(page)).Not.ToHaveAttributeAsync("aria-current", "page");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await BinPage.DeleteAsync(site, item.Id);
        }
    }

    [Fact]
    public async Task Restore_asks_where_when_the_old_parent_is_in_the_bin()
    {
        var materials = await site.Data.CreatePageAsync("Materials", site.Data.LegalId);
        var article = await site.Data.CreatePageAsync("Hempcrete in practice", materials.Id);
        await BinPage.BinAsync(site, materials.Id);
        try
        {
            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{article.Id}");
            var notice = page.Locator(".zauber-recycled-notice");
            await notice.Locator("button").Filter(new LocatorFilterOptions { HasText = "Restore" }).ClickAsync();

            // Restore to a chosen place (p08-b): the title with Restore's icon, where it was with the names in bold,
            // the top level and the tree in a box, and Restore only once a place is chosen
            var panel = await SidebarTree.PanelAsync(page);
            await Assertions.Expect(panel.GetByRole(AriaRole.Heading, new() { Name = "Restore Hempcrete in practice" })).ToHaveCountAsync(1);
            var lede = panel.Locator(".zauber-restore-lede");
            await Assertions.Expect(lede).ToHaveTextAsync(
                "Hempcrete in practice was in Materials, which is in the recycle bin. Choose where to restore it.");
            await Assertions.Expect(lede.Locator("strong")).ToHaveTextAsync(["Hempcrete in practice", "Materials"]);
            await Assertions.Expect(panel.Locator(".zauber-restore-status")).ToHaveAttributeAsync("role", "status");
            await RecycleBinPageTests.AssertNoAxeViolationsAsync(panel);
            await RecycleBinPageTests.RestoreToLegalAsync(page, panel);

            await BinPage.WaitUntilAsync(async () => await BinPage.StoredAsync(site, article.Id) is { Deleted: false } live &&
                                                     live.ParentId == site.Data.LegalId, "The page was not restored under Legal");
            // Its old parent stays in the bin
            Assert.True((await BinPage.StoredAsync(site, materials.Id))!.Deleted);
            await Assertions.Expect(notice).ToHaveCountAsync(0);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await BinPage.DeleteAsync(site, article.Id);
            await BinPage.DeleteAsync(site, materials.Id);
        }
    }
}
