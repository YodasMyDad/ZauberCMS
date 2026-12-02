using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;

namespace ZauberCMS.Admin.E2E.Workspace;

/// <summary>
/// The content workspace (UI redesign P3). This part: the ▾'s Unpublish (ZA-902, RV-235) takes the stored page off the
/// site, as Umbraco's does: no field is validated and nothing typed is saved; the edits stay in the editor, still
/// unsaved, and the page shows its new status. It adds a page of its own (under Legal), so it runs with the tree tests
/// that do (TreeDataChangesCollection, declared with the primary constructor in ContentWorkspaceHeaderTests.cs).
/// </summary>
public partial class ContentWorkspaceTests
{
    [Fact]
    public async Task ZA902_an_edited_invalid_page_unpublishes_and_keeps_its_edits_unsaved()
    {
        const string name = "Unpublish edited";
        var created = await site.Data.CreatePageAsync(name, site.Data.LegalId);
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await OpenAsync(context, created.Id);
            var nameBox = page.Locator($"{Head} input.zauber-name-input");

            // Edited, and invalid: the required Heading emptied
            await nameBox.FillAsync(name + ", not saved");
            await Heading(page).FillAsync(string.Empty);
            await Heading(page).PressAsync("Tab");
            await Assertions.Expect(page.Locator($"{Head} .zauber-unsaved-status")).ToHaveTextAsync("Unsaved changes");

            await page.Locator(MenuToggle).ClickAsync();
            await page.Locator(Menu).GetByRole(AriaRole.Menuitem, new() { Name = "Unpublish" }).ClickAsync();

            // Off the site: the toast names the page as stored, the status is the new one, and the ▾ has no Unpublish;
            // no field was checked, so no summary
            var toast = page.Locator(".zauber-toasts > .zauber-toast");
            await Assertions.Expect(toast).ToHaveCountAsync(1);
            await Assertions.Expect(toast.Locator(".zauber-toast-title")).ToHaveTextAsync($"'{name}' unpublished");
            await Assertions.Expect(page.Locator(Badge)).ToHaveTextAsync("Not published");
            await Assertions.Expect(page.Locator(Summary)).ToHaveCountAsync(0);
            await page.Locator(MenuToggle).ClickAsync();
            await Assertions.Expect(page.Locator(MenuItemTexts)).ToHaveTextAsync([PublishWithDescendants]);

            // One toast, the success above: the page's own reload says nothing about a change made elsewhere (ZA-725).
            // The new status is the reload's render and the ▾ drawn open a round trip after it, so a warning the reload
            // raised is on the page by now, and a warning stays until it is closed (ZA-989; the success closes by itself
            // after 6 s, so it isn't counted again here)
            await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast:not(.ok)")).ToHaveCountAsync(0);
            await page.Keyboard.PressAsync("Escape");

            // The edits are still in the editor, unsaved
            await Assertions.Expect(nameBox).ToHaveValueAsync(name + ", not saved");
            await Assertions.Expect(Heading(page)).ToHaveValueAsync(string.Empty);
            await Assertions.Expect(page.Locator($"{Head} .zauber-unsaved-status")).ToHaveTextAsync("Unsaved changes");

            // And not stored: the page as it was, only no longer published, with no draft
            var stored = await site.Data.GetPageAsync(created.Id);
            Assert.False(stored!.Published);
            Assert.Equal(name, stored.Name);
            Assert.Equal(name, Value(stored, "heading"));
            Assert.Null(stored.UnpublishedContent);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(created.Id);
        }
    }
}
