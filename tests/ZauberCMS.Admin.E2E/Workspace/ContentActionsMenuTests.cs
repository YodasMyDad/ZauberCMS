using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;

namespace ZauberCMS.Admin.E2E.Workspace;

/// <summary>
/// The content page's Actions menu (Roadmap D220-D224): the tree's items for the page, run on the stored page, the
/// editor following what they changed. It adds a page of its own (under Legal), so it runs with the tree tests that do
/// (TreeDataChangesCollection), never beside a test that counts the sample site's pages.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class ContentActionsMenuTests(AdminSite site)
{
    private const string Status = ".zauber-editor-status .zauber-status";

    [Fact]
    public async Task ZA725_publish_and_unpublish_from_the_page_s_actions_are_not_changes_made_elsewhere()
    {
        const string name = "Actions menu publish";
        var created = await site.Data.CreatePageAsync(name, site.Data.LegalId);
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{created.Id}");
            var nameBox = page.Locator("input.zauber-name-field");
            await nameBox.WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
            await Assertions.Expect(page.Locator(Status)).ToHaveClassAsync(new System.Text.RegularExpressions.Regex("zauber-status-success"));

            // Unpublish, nothing edited: the editor shows the page as stored now, and says nothing more
            await ChooseAsync(page, "Unpublish");
            await Toast(page, $"'{name}' unpublished").WaitForAsync();
            await Assertions.Expect(page.Locator(Status)).ToHaveClassAsync(new System.Text.RegularExpressions.Regex("zauber-status-neutral"));
            await NothingSaidElsewhereAsync(page);

            // Publish with an edit not saved (D222: the menu publishes the stored page): the edit stays, unsaved
            await nameBox.FillAsync(name + " edited");
            await ChooseAsync(page, "Publish");
            await Toast(page, $"'{name}' published").WaitForAsync();
            await Assertions.Expect(page.Locator(Status)).ToHaveClassAsync(new System.Text.RegularExpressions.Regex("zauber-status-success"));
            await NothingSaidElsewhereAsync(page);
            await Assertions.Expect(nameBox).ToHaveValueAsync(name + " edited");
            var stored = await site.Data.GetPageAsync(created.Id);
            Assert.True(stored!.Published);
            Assert.Equal(name, stored.Name);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(created.Id);
        }
    }

    private static async Task ChooseAsync(IPage page, string item)
    {
        await page.Locator("[data-zauber-actions]").ClickAsync();
        await page.Locator(".rz-context-menu .rz-navigation-item-text").GetByText(item, new() { Exact = true }).ClickAsync();
    }

    private static ILocator Toast(IPage page, string text) =>
        page.Locator(".rz-notification-item").Filter(new LocatorFilterOptions { HasText = text }).First;

    // The editor's warning comes in the render that shows the reloaded page: a round trip later there is none
    private static async Task NothingSaidElsewhereAsync(IPage page)
    {
        await page.EvaluateAsync("() => new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)))");
        await AdminPage.WaitForLoadedAsync(page);
        Assert.Equal(0, await page.Locator(".rz-notification-item").Filter(new() { HasText = "was changed elsewhere" }).CountAsync());
    }
}
