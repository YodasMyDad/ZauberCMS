using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Components.Editors;

namespace ZauberCMS.Admin.E2E.PropertySettings;

/// <summary>
/// The type editor's editor picker (UI redesign R5.4, R5.14; mock-ups <c>types/t02-a</c>, <c>t02-b</c>; RV-10, RV-38),
/// end to end: Add property opens the panel with its sub line, the search box has the focus, the editors are in their
/// groups under plain headings, typing filters by name across every group with the status line saying how many match,
/// and an editor chosen by the keyboard is the new property's. The test makes its own content type and deletes it, so
/// it runs with the tests that change the sample data (TreeDataChangesCollection).
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class TypeEditorTests(AdminSite site)
{
    [Fact]
    public async Task Pick_editor_by_search()
    {
        var type = await SettingsTypes.MakeAsync(site, "Picker " + Guid.NewGuid().ToString("N")[..6],
            ("Title", new TextProperty(), null));
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/structure/updatecontentype/{type.Id}");
            await AdminPage.WaitForLoadedAsync(page);

            await page.GetByRole(AriaRole.Button, new() { Name = "Add property", Exact = true }).First.ClickAsync();
            var panel = page.GetByRole(AriaRole.Dialog, new() { Name = "Add property" });
            await Assertions.Expect(panel).ToBeVisibleAsync();
            await Assertions.Expect(panel).ToContainTextAsync("Choose its editor. You name it on the row.");

            // The search has the focus as the panel opens; nothing typed, no count line
            var search = panel.GetByRole(AriaRole.Searchbox, new() { Name = "Search property editors" });
            await Assertions.Expect(search).ToBeFocusedAsync();
            await Assertions.Expect(panel.Locator("[role=status]")).ToHaveTextAsync(string.Empty);
            var headings = panel.Locator("h3.zauber-item-chooser-heading");
            await Assertions.Expect(headings).ToHaveTextAsync(["Common", "Lists", "Media", "Pickers", "Rich content", "Structure"]);

            // "picker" across the groups: the Media picker and the eight pickers, the empty groups gone
            await search.FillAsync("picker");
            await Assertions.Expect(headings).ToHaveTextAsync(["Media", "Pickers"]);
            await Assertions.Expect(panel.Locator("[role=status]")).ToHaveTextAsync("9 items match.");
            var pickers = panel.Locator("section", new() { Has = page.Locator("h3", new() { HasText = "Pickers" }) })
                .Locator(".zauber-item-chooser-name");
            await Assertions.Expect(pickers).ToHaveCountAsync(8);

            // By the keyboard: narrowed to one, Tab to it and Enter chooses it; the panel closes on the new property
            await search.FillAsync("colour theme");
            await Assertions.Expect(panel.Locator(".zauber-item-chooser-name")).ToHaveTextAsync(["Colour theme picker"]);
            await search.PressAsync("Tab");
            await Assertions.Expect(panel.GetByRole(AriaRole.Button, new() { Name = "Colour theme picker" })).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(panel).ToHaveCountAsync(0);
            await Assertions.Expect(page.GetByText("ZauberCMS.ColourThemePicker", new() { Exact = true })).ToBeVisibleAsync();
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await SettingsTypes.DeleteAsync(site, type.Id);
        }
    }
}
