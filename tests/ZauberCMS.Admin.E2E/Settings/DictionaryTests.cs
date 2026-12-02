using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.RecycleBin;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Core.Languages.Interfaces;
using ZauberCMS.Core.Languages.Parameters;

namespace ZauberCMS.Admin.E2E.Settings;

/// <summary>
/// Roadmap R7.3 (guide §7.10 H04; mock-ups <c>admin/p03-d</c>, <c>p03-e</c>, <c>p03-f</c>, <c>p20-e</c>; RV-43): the
/// dictionary on the list pattern (a toolbar filter on the key, server-side; Key, then a column per language with a check
/// or an alert icon; a row "…" with Delete), and the item's panel (the Key, then one row per language, each required,
/// an empty one saying what being empty does). The test adds an item and a language and takes them away again, so it
/// runs alone (TreeDataChangesCollection).
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class DictionaryTests(AdminSite site)
{
    private const string Path = "/admin/settings/languagedictionaries";
    private const string Key = "E2e.Greeting";

    private static ILocator Table(IPage page) => page.Locator("table.zauber-list-table");

    private static ILocator Row(IPage page, string key) =>
        Table(page).Locator("tbody tr").Filter(new LocatorFilterOptions { HasText = key });

    private static ILocator Panel(IPage page) => page.Locator("[data-zauber-panel]").Last;

    [Fact]
    public async Task Add_item_with_two_languages()
    {
        var languages = new LanguagesTests(site);
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, Path);

            // The header band, the filter, then Key and a column per language, by key
            await Assertions.Expect(page.Locator(".zauber-ws-head h1")).ToHaveTextAsync("Dictionary");
            var filter = page.GetByRole(AriaRole.Textbox, new PageGetByRoleOptions { Name = "Filter dictionary items by key" });
            await Assertions.Expect(filter).ToHaveAttributeAsync("placeholder", "Filter by key");
            await Assertions.Expect(Table(page).Locator("thead th")).ToHaveTextAsync(
                [new Regex("^Key"), new Regex("^English \\(United States\\)$"), new Regex("^German \\(Germany\\)$"), new Regex("^Actions$")]);
            await Assertions.Expect(Table(page).Locator("tbody tr td:first-child")).ToHaveTextAsync(
                ["Footer.Copyright", "Form.Required", "Form.Submit", "Navigation.Home", "Navigation.Skip"]);
            await Assertions.Expect(Row(page, "Navigation.Home").Locator("td").Nth(2)).ToContainTextAsync("Text in German (Germany)");
            await RecycleBinPageTests.AssertNoAxeViolationsAsync(page);

            // The filter, on the server, any case; one that matches nothing says so, with Clear filter
            await filter.FillAsync("NAVIGATION");
            await Assertions.Expect(Table(page).Locator("tbody tr td:first-child")).ToHaveTextAsync(["Navigation.Home", "Navigation.Skip"]);
            await filter.FillAsync("no such key");
            await Assertions.Expect(page.Locator(".zauber-empty")).ToContainTextAsync("No dictionary items match “no such key”");
            await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Clear filter" }).ClickAsync();
            await Assertions.Expect(Table(page).Locator("tbody tr")).ToHaveCountAsync(5);
            await Assertions.Expect(filter).ToHaveValueAsync(string.Empty);

            // Create dictionary item: the Key, then a row per language, each required, empty ones saying what that does
            await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Create dictionary item" }).ClickAsync();
            var panel = Panel(page);
            await Assertions.Expect(panel.Locator(".zauber-panel-title h2")).ToHaveTextAsync("Create dictionary item");
            await Assertions.Expect(panel.Locator("h3")).ToHaveTextAsync("Values");
            await Assertions.Expect(panel.Locator(".zauber-box-head .zauber-help")).ToHaveTextAsync("Set the value for each language");
            var english = panel.GetByRole(AriaRole.Textbox, new LocatorGetByRoleOptions { Name = "English (United States)" });
            var german = panel.GetByRole(AriaRole.Textbox, new LocatorGetByRoleOptions { Name = "German (Germany)" });
            await Assertions.Expect(german).ToHaveAttributeAsync("placeholder", "No text yet: pages in this language show nothing");
            await RecycleBinPageTests.AssertNoAxeViolationsAsync(panel);
            await panel.Locator("input[name=languageDictionaryKey]").FillAsync(Key);
            await english.FillAsync("Hello");

            // A language with no text is refused under its box (every language needs one, ValidateLanguageDictionary)
            var save = panel.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Save", Exact = true });
            await save.ClickAsync();
            await Assertions.Expect(german).ToHaveAttributeAsync("aria-invalid", "true");
            await Assertions.Expect(panel.Locator(".zauber-field-message")).ToHaveCountAsync(1);
            await german.FillAsync("Hallo");
            await save.ClickAsync();
            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);

            // In the list, a check in both languages
            await Assertions.Expect(Row(page, Key).Locator("td").Nth(1)).ToContainTextAsync("Text in English (United States)");
            await Assertions.Expect(Row(page, Key).Locator("td").Nth(2)).ToContainTextAsync("Text in German (Germany)");
            var stored = await site.Data.AsAdministratorAsync(async sp =>
                (await sp.GetRequiredService<ILanguageService>().GetDataGridLanguageDictionaryAsync(
                    new DataGridLanguageDictionaryParameters { Take = 100 })).Items.Single(i => i.Key == Key));
            Assert.Equal(["Hallo", "Hello"], stored.Texts.Select(t => t.Value).Order().ToList());

            // A language added since has no text in any item: the alert in its column, and the item's panel says why
            // a save now asks for one (the placeholder)
            await languages.CreateLanguageAsync("nl-NL");
            await page.ReloadAsync();
            await AdminPage.WaitForShellAsync(page);
            // (Dutch is the first language column: the columns are in name order)
            await Assertions.Expect(Row(page, Key).Locator("td").Nth(1)).ToContainTextAsync("No text in Dutch (Netherlands)");
            await Assertions.Expect(Row(page, Key).Locator(".zauber-dictionary-missing")).ToHaveCountAsync(1);

            // Its key opens Edit dictionary item, with the key as sub-title (p03-e)
            await Row(page, Key).GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = Key, Exact = true }).ClickAsync();
            panel = Panel(page);
            await Assertions.Expect(panel.Locator(".zauber-panel-title h2")).ToHaveTextAsync("Edit dictionary item");
            await Assertions.Expect(panel.Locator(".zauber-panel-subtitle")).ToHaveTextAsync(Key);
            await Assertions.Expect(panel.GetByRole(AriaRole.Textbox, new LocatorGetByRoleOptions { Name = "English (United States)" })).ToHaveValueAsync("Hello");
            var dutch = panel.GetByRole(AriaRole.Textbox, new LocatorGetByRoleOptions { Name = "Dutch (Netherlands)" });
            await Assertions.Expect(dutch).ToHaveValueAsync(string.Empty);
            await Assertions.Expect(dutch).ToHaveAttributeAsync("placeholder", "No text yet: pages in this language show nothing");
            await panel.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Cancel" }).ClickAsync();
            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);

            // At 390: stacked rows, the languages an item has no text in (p03-f)
            await page.SetViewportSizeAsync(390, 844);
            var stack = page.Locator("ul.zauber-list-stack li").Filter(new LocatorFilterOptions { HasText = Key });
            await Assertions.Expect(stack.Locator(".zauber-list-meta")).ToHaveTextAsync("No text in Dutch (Netherlands)");
            await RecycleBinPageTests.AssertNoAxeViolationsAsync(page);
            await page.SetViewportSizeAsync(1440, 900);

            // The row's "…": Delete, asked first ("Delete 'E2e.Greeting'?", a red Delete)
            await Row(page, Key).GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = $"Actions for {Key}" }).ClickAsync();
            await SidebarTree.Menu(page).Locator(".zauber-menu-item--danger").ClickAsync();
            var confirm = page.Locator(".rz-dialog.zauber-dlg");
            await Assertions.Expect(confirm.Locator("h2")).ToHaveTextAsync($"Delete '{Key}'?");
            await Assertions.Expect(confirm.Locator(".zauber-dlg-btns button").First).ToBeFocusedAsync();
            await confirm.Locator(".zauber-dlg-btns button").Nth(1).ClickAsync();
            await Assertions.Expect(Row(page, Key)).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator(".zauber-toasts .zauber-toast-title").Last).ToHaveTextAsync($"'{Key}' deleted");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await languages.DeleteDictionaryItemsAsync([Key]);
            await languages.DeleteLanguageAsync("nl-NL");
        }
    }
}
