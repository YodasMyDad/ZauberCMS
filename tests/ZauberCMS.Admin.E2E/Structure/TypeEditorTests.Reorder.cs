using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Components.Editors;

namespace ZauberCMS.Admin.E2E.Structure;

/// <summary>
/// R5.3, Reorder mode (mock-ups screens-05-12/s06-b, types/t38-a): the tab row holds only "Done reordering", the hint is
/// an info notice, the rows have their icons, Up is off on the first row and Down on the last, and a move is saved.
/// </summary>
public partial class TypeEditorTests
{
    private const string Reorder = ".zauber-reorder";

    [Fact]
    public async Task Reorder_properties_persists()
    {
        var type = await CreateTypeAsync("Reorder rows", "reorderRows", t =>
        {
            AddProperty(t, "Alpha", "alpha", new TextProperty());
            AddProperty(t, "Bravo", "bravo", new TextProperty());
            AddProperty(t, "Charlie", "charlie", new TextAreaProperty());
        });
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);

            await page.Locator($"{Head} .zauber-ws-tools").GetByRole(AriaRole.Button, new() { Name = "Reorder", Exact = true }).ClickAsync();

            // Only "Done reordering" in the tab row, no tab strip; the hint as a notice; each row with its icon
            var tools = page.Locator($"{Head} .zauber-ws-tools .rz-button");
            await Assertions.Expect(tools).ToHaveCountAsync(1);
            await Assertions.Expect(tools.First).ToHaveTextAsync("swap_vertDone reordering");
            await Assertions.Expect(page.Locator($"{Head} [role=tablist]")).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator($"{Reorder} .zauber-alert-info[role=note]")).ToBeVisibleAsync();
            var rows = page.Locator($"{Reorder} .zauber-reorder-properties > .zauber-reorder-row");
            await Assertions.Expect(rows.Locator(".zauber-reorder-label")).ToHaveTextAsync(["Alpha", "Bravo", "Charlie"]);
            await Assertions.Expect(rows.Locator(".zauber-reorder-icon")).ToHaveCountAsync(3);
            await Assertions.Expect(rows.First.Locator(".zauber-reorder-handle")).ToHaveAttributeAsync("aria-hidden", "true");

            // The first row can't go up, the last can't go down
            await Assertions.Expect(page.GetByRole(AriaRole.Button, new() { Name = "Move Alpha up" })).ToBeDisabledAsync();
            await Assertions.Expect(page.GetByRole(AriaRole.Button, new() { Name = "Move Charlie down" })).ToBeDisabledAsync();
            await Assertions.Expect(page.GetByRole(AriaRole.Button, new() { Name = "Move Bravo up" })).ToBeEnabledAsync();

            // Charlie up: it goes before Bravo, the focus stays on its button
            var charlieUp = page.GetByRole(AriaRole.Button, new() { Name = "Move Charlie up" });
            await charlieUp.ClickAsync();
            await Assertions.Expect(rows.Locator(".zauber-reorder-label")).ToHaveTextAsync(["Alpha", "Charlie", "Bravo"]);
            await Assertions.Expect(charlieUp).ToBeFocusedAsync();
            // Up again: it is first, its Up off, and the focus on its Down
            await charlieUp.ClickAsync();
            await Assertions.Expect(rows.Locator(".zauber-reorder-label")).ToHaveTextAsync(["Charlie", "Alpha", "Bravo"]);
            await Assertions.Expect(charlieUp).ToBeDisabledAsync();
            await Assertions.Expect(page.GetByRole(AriaRole.Button, new() { Name = "Move Charlie down" })).ToBeFocusedAsync();

            // Done reordering: the Design view in the new order; saved, it is the stored order
            await tools.First.ClickAsync();
            var shownNames = page.Locator($"{Shown} .zauber-type-prop input.zauber-type-prop-name");
            await Assertions.Expect(shownNames.Nth(0)).ToHaveValueAsync("Charlie");
            await Assertions.Expect(shownNames.Nth(2)).ToHaveValueAsync("Bravo");
            await page.Locator("[data-zauber-save]").ClickAsync();
            await WaitForStoredAsync(type.Id, t =>
                t.ContentProperties.OrderBy(p => p.SortOrder).Select(p => p.Alias).SequenceEqual(["charlie", "alpha", "bravo"]));

            // Opened again, the order holds
            await OpenAsync(page, type.Id);
            var names = page.Locator($"{Shown} .zauber-type-prop input.zauber-type-prop-name");
            await Assertions.Expect(names.Nth(0)).ToHaveValueAsync("Charlie");
            await Assertions.Expect(names.Nth(1)).ToHaveValueAsync("Alpha");
            await Assertions.Expect(names.Nth(2)).ToHaveValueAsync("Bravo");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteTypeAsync(type.Id);
        }
    }
}
