using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.RecycleBin;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Data.Interfaces;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Languages.Interfaces;
using ZauberCMS.Core.Languages.Models;
using ZauberCMS.Core.Languages.Parameters;

namespace ZauberCMS.Admin.E2E.Settings;

/// <summary>
/// Roadmap R7.2 (guide §7.10 H03; mock-ups <c>admin/p03-a</c>, <c>p03-b</c>, <c>p03-c</c>, <c>p20-a</c>…<c>p20-d</c>;
/// RV-43, RV-46): the languages list on the list pattern (Name and ISO code, by name first; Default; Used by; a row "…"
/// with Delete, none on the default), the Create and Edit language panel (the Language row with its help, the ISO code
/// as a read-only row), the confirm that counts the texts that go, and the dialog that says why a language in use can't
/// go. The tests add languages and change the default language, and put them back, so they run alone
/// (TreeDataChangesCollection).
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class LanguagesTests(AdminSite site)
{
    private const string Path = "/admin/settings/languages";

    private static ILocator Table(IPage page) => page.Locator("table.zauber-list-table");

    private static ILocator Row(IPage page, string name) =>
        Table(page).Locator("tbody tr").Filter(new LocatorFilterOptions { HasText = name });

    private static ILocator Panel(IPage page) => page.Locator("[data-zauber-panel]").Last;

    private static ILocator Confirm(IPage page) => page.Locator(".rz-dialog.zauber-dlg");

    // Radzen's dialog opens with an animation, and axe measures the colours as they are drawn at that moment: a button's
    // text half faded in failed color-contrast now and then (ZA-1207). Waits for every timed animation to end (not a
    // spinner's, which runs for ever, nor the workspace band's, which follows the scroll)
    private static Task DialogSettledAsync(IPage page) => page.WaitForFunctionAsync(
        "() => !!document.querySelector('.rz-dialog.zauber-dlg') && !document.getAnimations().some(a => " +
        "a.playState === 'running' && a.timeline === document.timeline && " +
        "a.effect?.getComputedTiming().iterations !== Infinity)");

    [Fact]
    public async Task Add_language_and_set_default()
    {
        var before = await DefaultLanguageAsync();
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, Path);

            // The header band: the title and Create language; the list by name, Name sorted
            await Assertions.Expect(page.Locator(".zauber-ws-head h1")).ToHaveTextAsync("Languages");
            // (a sorting header's text after its icon's name, which is the icon font's ligature)
            await Assertions.Expect(Table(page).Locator("thead th")).ToHaveTextAsync(
                [new Regex("^Name"), new Regex("^ISO code"), new Regex("^Default$"), new Regex("^Used by$"), new Regex("^Actions$")]);
            await Assertions.Expect(Table(page).Locator("thead th").First).ToHaveAttributeAsync("aria-sort", "ascending");
            await Assertions.Expect(Table(page).Locator("tbody tr td:first-child")).ToHaveTextAsync(["English (United States)", "German (Germany)"]);
            await Assertions.Expect(Row(page, "English (United States)").Locator("td").Nth(2)).ToContainTextAsync("The default language");
            await RecycleBinPageTests.AssertNoAxeViolationsAsync(page);

            // Create language: the Language row with its help, the ISO code as text that follows the choice (p03-b)
            await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Create language" }).ClickAsync();
            var panel = Panel(page);
            await Assertions.Expect(panel.Locator(".zauber-panel-title h2")).ToHaveTextAsync("Create language");
            await Assertions.Expect(panel.Locator(".zauber-prop-label").First).ToContainTextAsync("Language");
            await Assertions.Expect(panel.Locator(".zauber-prop-label").First).ToContainTextAsync("Every culture .NET knows. Type in the open list to filter it.");
            await Assertions.Expect(panel.Locator(".zauber-prop-label").Nth(1)).ToHaveTextAsync("ISO code");
            await ChooseCultureAsync(page, panel, "French (France)");
            await Assertions.Expect(panel.Locator(".zauber-ro[aria-readonly=true]")).ToHaveTextAsync("fr-FR");
            await RecycleBinPageTests.AssertNoAxeViolationsAsync(panel);
            await panel.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Save", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);
            await Assertions.Expect(Table(page).Locator("tbody tr td:first-child"))
                .ToHaveTextAsync(["English (United States)", "French (France)", "German (Germany)"]);
            // Not the default: it has its "…"; the default has none (RV-43)
            await Assertions.Expect(Row(page, "French (France)").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Actions for French (France)" })).ToHaveCountAsync(1);
            await Assertions.Expect(Row(page, "English (United States)").Locator(".zauber-list-actions button")).ToHaveCountAsync(0);

            // The default language is chosen in Global settings: French made the default there
            await AdminPage.GotoAsync(page, "/admin/settings/globalsettings");
            await page.Locator("input[name=globalSettingsDefaultLanguage]").FillAsync("fr-FR");
            await page.Locator(".zauber-footer-actions [data-zauber-save]").ClickAsync();
            await Assertions.Expect(page.Locator(".zauber-toasts .zauber-toast-title").Filter(new LocatorFilterOptions { HasText = "Global settings saved" })).ToBeVisibleAsync();

            // Back on the list: French has the check and no "…", English has its "…" now
            await AdminPage.GotoAsync(page, Path);
            await Assertions.Expect(Row(page, "French (France)").Locator("td").Nth(2)).ToContainTextAsync("The default language");
            await Assertions.Expect(Row(page, "French (France)").Locator("td").Nth(3)).ToContainTextAsync("Pages with no other language");
            await Assertions.Expect(Row(page, "French (France)").Locator(".zauber-list-actions button")).ToHaveCountAsync(0);
            await Assertions.Expect(Row(page, "English (United States)").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Actions for English (United States)" })).ToHaveCountAsync(1);

            // ISO code sorts too
            await Table(page).Locator("thead th").Nth(1).Locator("button").ClickAsync();
            await Assertions.Expect(Table(page).Locator("thead th").Nth(1)).ToHaveAttributeAsync("aria-sort", "ascending");
            await Assertions.Expect(Table(page).Locator("tbody tr td:nth-child(2)")).ToHaveTextAsync(["de-DE", "en-US", "fr-FR"]);

            // A row's name opens Edit language: the language as sub-title, the help for a change (p20-b)
            await Row(page, "French (France)").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "French (France)", Exact = true }).ClickAsync();
            panel = Panel(page);
            await Assertions.Expect(panel.Locator(".zauber-panel-title h2")).ToHaveTextAsync("Edit language");
            await Assertions.Expect(panel.Locator(".zauber-panel-subtitle")).ToHaveTextAsync("French (France)");
            await Assertions.Expect(panel.Locator(".zauber-prop-label").First).ToContainTextAsync(
                "Pages, domains and dictionary texts in this language stay with it when you choose another.");
            await Assertions.Expect(panel.Locator(".zauber-ro[aria-readonly=true]")).ToHaveTextAsync("fr-FR");
            await panel.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Cancel" }).ClickAsync();
            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await SetDefaultLanguageAsync(before);
            await DeleteLanguageAsync("fr-FR");
        }
    }

    [Fact]
    public async Task Default_has_no_delete_and_used_language_says_why()
    {
        var welsh = await CreateLanguageAsync("cy-GB");
        var item = await site.Data.CreatePageAsync("Croeso", site.Data.LegalId);
        await SetPageLanguageAsync(item.Id, welsh.Id);
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, Path);

            // The default language has no "…" (RV-43)
            await Assertions.Expect(Row(page, "English (United States)").Locator(".zauber-list-actions button")).ToHaveCountAsync(0);
            await Assertions.Expect(Row(page, "Welsh (United Kingdom)").Locator("td").Nth(3)).ToHaveTextAsync("1 page");

            // A language in use: its "…" (pressed while open) has Delete in red, after the title row (p20-c)
            var more = Row(page, "Welsh (United Kingdom)").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Actions for Welsh (United Kingdom)" });
            await more.ClickAsync();
            var menu = SidebarTree.Menu(page);
            await Assertions.Expect(menu.Locator(".zauber-menu-title")).ToHaveTextAsync("Welsh (United Kingdom)");
            await Assertions.Expect(menu.Locator(".zauber-menu-item--danger")).ToContainTextAsync("Delete");
            await Assertions.Expect(more).ToHaveAttributeAsync("aria-expanded", "true");
            await menu.Locator(".zauber-menu-item--danger").ClickAsync();

            // Says why, in a dialog that only tells: the service's reason, Close its one button and focused (p20-a)
            var dialog = Confirm(page);
            await Assertions.Expect(dialog.Locator("h2")).ToHaveTextAsync("Welsh (United Kingdom) can't be deleted");
            await Assertions.Expect(dialog.Locator(".zauber-dlg-text")).ToContainTextAsync("Croeso");
            await Assertions.Expect(dialog.Locator(".zauber-dlg-text")).ToContainTextAsync("Choose another language in Culture and hostnames first.");
            await Assertions.Expect(dialog.Locator(".zauber-dlg-btns button")).ToHaveTextAsync(["Close"]);
            await Assertions.Expect(dialog.Locator(".zauber-dlg-btns button")).ToBeFocusedAsync();
            Assert.Contains("rz-primary", await dialog.Locator(".zauber-dlg-btns button").GetAttributeAsync("class") ?? "");
            await DialogSettledAsync(page);
            await RecycleBinPageTests.AssertNoAxeViolationsAsync(page);
            await dialog.Locator(".zauber-dlg-btns button").ClickAsync();
            await Assertions.Expect(Confirm(page)).ToHaveCountAsync(0);

            // Nothing was deleted, and no toast said anything
            await Assertions.Expect(Row(page, "Welsh (United Kingdom)")).ToHaveCountAsync(1);
            await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast")).ToHaveCountAsync(0);

            // At 390: stacked rows, the "…" on the rows that have one only (p20-d)
            await page.SetViewportSizeAsync(390, 844);
            var stack = page.Locator("ul.zauber-list-stack li");
            await Assertions.Expect(stack).ToHaveCountAsync(3);
            await Assertions.Expect(stack.Filter(new LocatorFilterOptions { HasText = "English (United States)" }).Locator(".zauber-list-meta"))
                .ToHaveTextAsync("en-US · Default · Pages with no other language, 5 dictionary texts");
            await Assertions.Expect(stack.Filter(new LocatorFilterOptions { HasText = "English (United States)" }).Locator("button[aria-haspopup=menu]")).ToHaveCountAsync(0);
            await Assertions.Expect(stack.Filter(new LocatorFilterOptions { HasText = "Welsh (United Kingdom)" }).Locator("button[aria-haspopup=menu]")).ToHaveCountAsync(1);
            await RecycleBinPageTests.AssertNoAxeViolationsAsync(page);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(item.Id);
            await DeleteLanguageAsync("cy-GB");
        }
    }

    [Fact]
    public async Task Delete_language_with_texts_asks_with_count()
    {
        var dutch = await CreateLanguageAsync("nl-NL");
        var items = new[] { "E2e.Hello", "E2e.Goodbye" };
        foreach (var key in items)
        {
            await CreateDictionaryItemAsync(key, dutch.Id);
        }

        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, Path);
            await Assertions.Expect(Row(page, "Dutch (Netherlands)").Locator("td").Nth(3)).ToHaveTextAsync("2 dictionary texts");

            // The confirm: "Delete '…'?", the texts that go with it counted, Cancel focused, a red Delete (p03-c)
            var more = Row(page, "Dutch (Netherlands)").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Actions for Dutch (Netherlands)" });
            await more.ClickAsync();
            await SidebarTree.Menu(page).Locator(".zauber-menu-item--danger").ClickAsync();
            var confirm = Confirm(page);
            await Assertions.Expect(confirm.Locator("h2")).ToHaveTextAsync("Delete 'Dutch (Netherlands)'?");
            await Assertions.Expect(confirm.Locator(".zauber-dlg-text")).ToHaveTextAsync(
                "Delete the language Dutch (Netherlands) and its texts in 2 dictionary items? The items keep their other languages. This can't be undone.");
            var buttons = confirm.Locator(".zauber-dlg-btns button");
            await Assertions.Expect(buttons).ToHaveTextAsync(["Cancel", "Delete"]);
            await Assertions.Expect(buttons.First).ToBeFocusedAsync();
            Assert.Contains("rz-danger", await buttons.Nth(1).GetAttributeAsync("class") ?? "");
            await DialogSettledAsync(page);
            await RecycleBinPageTests.AssertNoAxeViolationsAsync(page);

            // Cancel keeps it
            await buttons.First.ClickAsync();
            await Assertions.Expect(Confirm(page)).ToHaveCountAsync(0);
            await Assertions.Expect(Row(page, "Dutch (Netherlands)")).ToHaveCountAsync(1);

            // Delete: gone, with its texts; the items keep their other languages; the focus stays in the list
            await more.ClickAsync();
            await SidebarTree.Menu(page).Locator(".zauber-menu-item--danger").ClickAsync();
            await Confirm(page).Locator(".zauber-dlg-btns button").Nth(1).ClickAsync();
            await Assertions.Expect(Row(page, "Dutch (Netherlands)")).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator(".zauber-toasts .zauber-toast-title").Last).ToHaveTextAsync("'Dutch (Netherlands)' deleted");
            // The focus goes to the next row's "…" (English, the default, has none): German's
            await Assertions.Expect(Row(page, "German (Germany)").GetByRole(AriaRole.Button,
                new LocatorGetByRoleOptions { Name = "Actions for German (Germany)" })).ToBeFocusedAsync();
            Assert.Null(await LanguageAsync("nl-NL"));
            var left = await site.Data.AsAdministratorAsync(async sp =>
                (await sp.GetRequiredService<ILanguageService>().GetDataGridLanguageDictionaryAsync(
                    new DataGridLanguageDictionaryParameters { Take = 100 })).Items.Where(i => items.Contains(i.Key)).ToList());
            Assert.All(left, i => Assert.Equal(2, i.Texts.Count));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteDictionaryItemsAsync(items);
            await DeleteLanguageAsync("nl-NL");
        }
    }

    // In a culture drop-down (Radzen's, filtered by typing): opens it, types the name, picks the item
    internal static async Task ChooseCultureAsync(IPage page, ILocator panel, string name)
    {
        await panel.Locator(".rz-dropdown").ClickAsync();
        var filter = page.Locator(".rz-dropdown-filter:visible, .rz-dropdown-panel:visible input").First;
        await filter.FillAsync(name);
        await page.Locator(".rz-dropdown-item:visible").Filter(new LocatorFilterOptions { HasText = name }).First.ClickAsync();
        await Assertions.Expect(panel.Locator(".rz-dropdown .rz-dropdown-label, .rz-dropdown .rz-inputtext").First).ToContainTextAsync(name);
    }

    private Task<Language?> LanguageAsync(string iso) =>
        site.Data.AsAdministratorAsync(async sp =>
            (await sp.GetRequiredService<ILanguageService>().QueryLanguageAsync(new QueryLanguageParameters { AmountPerPage = 100 }))
            .Items.FirstOrDefault(l => l.LanguageIsoCode == iso));

    internal Task<Language> CreateLanguageAsync(string iso) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            var saved = await sp.GetRequiredService<ILanguageService>().SaveLanguageAsync(
                new SaveLanguageParameters { CultureInfo = new CultureInfo(iso) });
            Assert.True(saved.Success, string.Join("; ", saved.Messages.Select(m => m.Message)));
            return saved.Entity!;
        });

    internal Task DeleteLanguageAsync(string iso) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            var languages = sp.GetRequiredService<ILanguageService>();
            var language = (await languages.QueryLanguageAsync(new QueryLanguageParameters { AmountPerPage = 100 }))
                .Items.FirstOrDefault(l => l.LanguageIsoCode == iso);
            if (language != null)
            {
                await languages.DeleteLanguageAsync(new DeleteLanguageParameters { Id = language.Id });
            }

            return true;
        });

    // A dictionary item of the test's own, with a text in every language there is now
    private Task CreateDictionaryItemAsync(string key, Guid languageId) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            var service = sp.GetRequiredService<ILanguageService>();
            var languages = (await service.QueryLanguageAsync(new QueryLanguageParameters { AmountPerPage = 100 })).Items;
            var item = new LanguageDictionary { Key = key };
            foreach (var language in languages)
            {
                item.Texts.Add(new LanguageText { LanguageDictionaryId = item.Id, LanguageId = language.Id, Value = $"{key} {language.LanguageIsoCode}" });
            }

            Assert.Contains(item.Texts, t => t.LanguageId == languageId);
            var saved = await service.SaveLanguageDictionaryAsync(new SaveLanguageDictionaryParameters { LanguageDictionary = item });
            Assert.True(saved.Success, string.Join("; ", saved.Messages.Select(m => m.Message)));
            return true;
        });

    internal Task DeleteDictionaryItemsAsync(IEnumerable<string> keys) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            var service = sp.GetRequiredService<ILanguageService>();
            var all = (await service.GetDataGridLanguageDictionaryAsync(new DataGridLanguageDictionaryParameters { Take = 500 })).Items;
            foreach (var item in all.Where(i => keys.Contains(i.Key)))
            {
                await service.DeleteLanguageDictionaryAsync(new DeleteLanguageDictionaryParameters { Id = item.Id });
            }

            return true;
        });

    // A page in a language of its own, as Culture and hostnames sets it (straight in the database: the test's setup)
    private Task SetPageLanguageAsync(Guid pageId, Guid languageId) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            var db = sp.GetRequiredService<IZauberDbContext>();
            var content = await db.Contents.SingleAsync(x => x.Id == pageId);
            content.LanguageId = languageId;
            return await db.SaveChangesAsync();
        });

    private Task<string?> DefaultLanguageAsync() =>
        site.Data.AsAdministratorAsync(async sp => (await sp.GetRequiredService<IDataService>().GetGlobalSettings()).DefaultLanguage);

    private Task SetDefaultLanguageAsync(string? culture) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            var data = sp.GetRequiredService<IDataService>();
            var settings = await data.GetGlobalSettings();
            settings.DefaultLanguage = culture;
            return await data.SaveGlobalSettings(settings);
        });
}
