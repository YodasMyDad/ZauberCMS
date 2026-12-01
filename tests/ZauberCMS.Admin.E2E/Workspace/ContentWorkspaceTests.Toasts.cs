using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;

namespace ZauberCMS.Admin.E2E.Workspace;

/// <summary>
/// The content workspace (UI redesign P3). This part: the toast a save shows (R3.2, guide §6.7; mock-ups
/// screens-05-12 s12-a, s12-f): AdminToastHost's, bottom right above the footer, said politely, with Close only, gone
/// by itself after six seconds. It adds a page of its own (under Legal), so it runs with the tree tests that do
/// (TreeDataChangesCollection, declared with the primary constructor in ContentWorkspaceHeaderTests.cs), never beside a
/// test that counts the sample site's pages.
/// </summary>
public partial class ContentWorkspaceTests
{
    [Fact]
    public async Task Save_shows_success_toast()
    {
        const string name = "Toast on save";
        var created = await site.Data.CreatePageAsync(name, site.Data.LegalId);
        var deleted = false;
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{created.Id}");
            await page.Locator("input.zauber-name-field").WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);

            // Save (the draft), from the footer
            var footer = page.Locator(".zauber-footer-actions").Last;
            await footer.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();

            // A success toast: its icon, the title that says what happened to what, and Close as its one action
            var toast = page.Locator(".zauber-toasts > .zauber-toast.ok");
            await Assertions.Expect(toast).ToHaveCountAsync(1);
            await Assertions.Expect(toast.Locator(".zauber-toast-title")).ToHaveTextAsync($"'{name}' saved");
            await Assertions.Expect(toast.Locator(".zauber-toast-icon")).ToHaveTextAsync("check_circle");
            var buttons = toast.Locator("button");
            await Assertions.Expect(buttons).ToHaveCountAsync(1);
            await Assertions.Expect(buttons).ToHaveAttributeAsync("aria-label", "Close");
            await Assertions.Expect(page.Locator("section.zauber-toasts")).ToHaveAttributeAsync("aria-label", "Notifications");

            // Said politely, not as an alert
            await Assertions.Expect(page.Locator(".zauber-visually-hidden[role=status][aria-live=polite] p"))
                .ToHaveTextAsync($"'{name}' saved");
            Assert.Equal(0, await page.Locator(".zauber-visually-hidden[role=alert] p").CountAsync());

            // Bottom right: space-4 from the window's edge, size-toast wide, and while the page has a footer its
            // height and space-3 above the window's bottom (900 - 64 - 12), so it covers none of the footer's buttons
            var box = (await toast.BoundingBoxAsync())!;
            Assert.InRange(1440 - (box.X + box.Width), 15, 17);
            Assert.InRange(box.Width, 379, 381);
            Assert.InRange(box.Y + box.Height, 823, 825);

            // Nobody over it: it goes by itself after six seconds
            await page.Mouse.MoveAsync(10, 450);
            await Assertions.Expect(toast).ToHaveCountAsync(0, new() { Timeout = 15000 });
            await Assertions.Expect(page.Locator("section.zauber-toasts")).ToHaveCountAsync(0);
            await AdminPage.AssertNoErrorAsync(page);

            // Deleted while the page is open, so its editor leaves it on a live circuit: one whose browser is closed
            // logs the navigation's JSDisconnectedException in another test's window (ZA-782)
            await site.Data.DeletePageAsync(created.Id);
            deleted = true;
            await AdminPage.WaitForUrlAsync(page, url => !url.Contains(created.Id.ToString(), StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            if (!deleted)
            {
                await site.Data.DeletePageAsync(created.Id);
            }
        }
    }
}
