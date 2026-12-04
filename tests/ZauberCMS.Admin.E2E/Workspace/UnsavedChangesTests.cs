using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;

namespace ZauberCMS.Admin.E2E.Workspace;

/// <summary>
/// Leaving the content workspace with unsaved changes (R3.9; UI-UX guide §7.3 C05; mock-up screens-05-12/s12-a, RV-32):
/// our confirm asks "Discard unsaved changes?", "Keep editing" first and focused, a red "Discard". Keep editing and
/// Escape stay with the edits; Discard leaves and saves nothing.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class UnsavedChangesTests(AdminSite site)
{
    [Fact]
    public async Task Leaving_with_changes_prompts_and_keep_editing_keeps_edits()
    {
        const string stored = "Unsaved prompt";
        var created = await site.Data.CreatePageAsync(stored, site.Data.LegalId);
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            var address = $"/admin/content/updatecontent/{created.Id}";
            await AdminPage.GotoAsync(page, address);
            var name = page.Locator(".zauber-ws-head input.zauber-name-input");
            await name.WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
            await name.FillAsync(stored + ", edited");
            await name.PressAsync("Tab");

            // Another section: the prompt, its lead in the warning tone, Keep editing first with the focus, Discard red
            await AdminPage.ClickSectionAsync(page, 1);
            var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = "Discard unsaved changes?" });
            await Assertions.Expect(dialog).ToBeVisibleAsync();
            await Assertions.Expect(dialog).ToContainTextAsync("You have unsaved changes. If you leave now, they will be lost.");
            await Assertions.Expect(dialog.Locator(".zauber-dlg-lead.is-warning")).ToBeVisibleAsync();
            var buttons = dialog.Locator(".zauber-dlg-btns .rz-button");
            await Assertions.Expect(buttons).ToHaveTextAsync(["Keep editing", "Discard"]);
            await Assertions.Expect(buttons.First).ToBeFocusedAsync();
            await Assertions.Expect(buttons.Nth(1)).ToHaveClassAsync(new Regex("rz-danger"));

            // Keep editing: the page stays, with the edit and its Unsaved changes
            await buttons.First.ClickAsync();
            await Assertions.Expect(dialog).ToHaveCountAsync(0);
            Assert.EndsWith(address, page.Url, StringComparison.Ordinal);
            await Assertions.Expect(name).ToHaveValueAsync(stored + ", edited");
            await Assertions.Expect(page.Locator(".zauber-ws-head .zauber-unsaved-status")).ToHaveTextAsync("Unsaved changes");

            // Escape keeps editing too
            await AdminPage.ClickSectionAsync(page, 1);
            await Assertions.Expect(dialog).ToBeVisibleAsync();
            await Assertions.Expect(buttons.First).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(dialog).ToHaveCountAsync(0);
            Assert.EndsWith(address, page.Url, StringComparison.Ordinal);
            await Assertions.Expect(name).ToHaveValueAsync(stored + ", edited");

            // Discard: the page is left, nothing saved
            await AdminPage.ClickSectionAsync(page, 1);
            await dialog.GetByRole(AriaRole.Button, new() { Name = "Discard", Exact = true }).ClickAsync();
            await AdminPage.WaitForUrlAsync(page, url => url.Contains("/admin/media", StringComparison.Ordinal));
            Assert.Equal(stored, (await site.Data.GetPageAsync(created.Id))!.Name);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(created.Id);
        }
    }
}
