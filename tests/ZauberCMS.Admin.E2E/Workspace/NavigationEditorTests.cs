using System.Text.Json;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Components.Editors;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Admin.E2E.Workspace;

/// <summary>
/// The navigation editor's Delete in the browser (UI redesign R3.17, E09; mock-up <c>editors/e09-a</c>; RV-34): a row's
/// "…" menu has Delete last, in red, and it asks first, as Umbraco's multi URL picker does
/// (<c>input-multi-url.element.ts:318-327</c>): our confirm, "Delete 'Studio'?", with the focus on Cancel. Cancel keeps
/// the item; Delete takes it and the items under it out, and the page's save stores the value without them. The page
/// and its type are the test's own (<see cref="EditorTestPage"/>), so it runs with the tests that add pages.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class NavigationEditorTests(AdminSite site)
{
    [Fact]
    public async Task Delete_item_asks_first()
    {
        var value = JsonSerializer.Serialize(new List<NavigationItem>
        {
            new() { Name = "Projects", Url = "/projects" },
            new() { Name = "Studio", Url = "/studio", Children = [new() { Name = "Team", Url = "/studio/team" }] },
            new() { Name = "Contact", Url = "/contact" }
        });
        var made = await EditorTestPage.CreateAsync(site, "E09 delete",
            new EditorTestProperty("Main navigation", "mainNavigation", new NavigationProperty(), Value: value));
        IBrowserContext? context = null;
        var passed = false;
        try
        {
            context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, made.EditorUrl);
            await page.Locator("input.zauber-name-field").WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
            var editor = page.Locator("[role=group][aria-label='Main navigation']");
            var rows = editor.Locator(".zauber-navtree .zauber-navtree-name");
            await Assertions.Expect(rows).ToHaveTextAsync(["Projects", "Studio", "Team", "Contact"]);

            // The row's "…": Create…, Sort children… (Studio has an item under it), a line, then Delete in red
            var confirm = await OpenDeleteAsync(page, editor, "Studio");
            Assert.Equal("Delete 'Studio'?", (await confirm.Locator("h2").InnerTextAsync()).Trim());
            Assert.Equal("Delete 'Studio'?", await confirm.GetAttributeAsync("aria-label"));
            Assert.Equal("The item and the items under it are removed from the navigation.",
                (await confirm.Locator(".zauber-dlg-text").InnerTextAsync()).Trim());
            var buttons = confirm.Locator(".zauber-dlg-btns button");
            Assert.Equal(["Cancel", "Delete"], (await buttons.AllInnerTextsAsync()).Select(t => t.Trim()).ToList());
            Assert.Contains("rz-danger", await buttons.Nth(1).GetAttributeAsync("class") ?? "");
            // The focus starts on Cancel (RV-32)
            await Assertions.Expect(buttons.Nth(0)).ToBeFocusedAsync();

            // Cancel keeps the item, and the focus goes back to the tree
            await buttons.Nth(0).ClickAsync();
            await confirm.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
            await Assertions.Expect(rows).ToHaveTextAsync(["Projects", "Studio", "Team", "Contact"]);
            await page.WaitForFunctionAsync("() => !!document.activeElement?.closest('.zauber-navtree')");

            // Delete again, from the keyboard this time (the Menu key or Shift+F10 on the focused row, R2.6), and confirm:
            // Studio goes, with Team under it
            confirm = await OpenDeleteAsync(page, editor, "Studio", keyboard: true);
            await confirm.Locator(".zauber-dlg-btns button").Nth(1).ClickAsync();
            await confirm.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
            await Assertions.Expect(rows).ToHaveTextAsync(["Projects", "Contact"]);
            await page.WaitForFunctionAsync("() => !!document.activeElement?.closest('.zauber-navtree')");

            // Saved: the stored value lacks it
            var footer = page.Locator(".zauber-footer-actions").Last;
            await footer.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast.ok")).ToHaveCountAsync(1);
            var stored = JsonSerializer.Deserialize<List<NavigationItem>>((await made.ValueAsync("mainNavigation"))!)!;
            Assert.Equal(["Projects", "Contact"], stored.Select(i => i.Name));
            await AdminPage.AssertNoErrorAsync(page);
            passed = true;
        }
        finally
        {
            var left = await made.RemoveAsync();
            if (context != null)
            {
                await context.DisposeAsync();
            }

            Assert.True(!passed || left.Count == 0, "The test's data was not all removed: " + string.Join("; ", left));
        }
    }

    /// <summary>Opens the row's "…" menu, checks its items, chooses Delete and returns the confirm it opens.</summary>
    private static async Task<ILocator> OpenDeleteAsync(IPage page, ILocator editor, string name, bool keyboard = false)
    {
        var row = editor.Locator(".rz-treenode-content", new() { Has = editor.Page.Locator($".zauber-navtree-name[title='{name}']") });
        var more = row.GetByRole(AriaRole.Button, new() { Name = $"Actions for {name}" });
        if (keyboard)
        {
            // The tree has the focus (on the row the menu came from): Home, then down to the row
            await page.Keyboard.PressAsync("Home");
            var rows = await editor.Locator(".zauber-navtree-name").AllInnerTextsAsync();
            for (var i = 0; i < rows.ToList().IndexOf(name); i++)
            {
                await page.Keyboard.PressAsync("ArrowDown");
            }

            await Assertions.Expect(row).ToHaveClassAsync(new System.Text.RegularExpressions.Regex("rz-state-focused"));
            await page.Keyboard.PressAsync("Shift+F10");
        }
        else
        {
            await row.HoverAsync();
            await more.ClickAsync();
        }

        await Assertions.Expect(more).ToHaveAttributeAsync("aria-expanded", "true");
        var menu = page.Locator(".rz-context-menu .zauber-action-menu");
        await Assertions.Expect(menu.Locator(".rz-navigation-item-text")).ToHaveTextAsync(["Create…", "Sort children…", "Delete"]);
        await Assertions.Expect(menu.Locator("[role=separator]")).ToHaveCountAsync(1);
        var delete = menu.Locator(".rz-navigation-item", new() { HasText = "Delete" });
        Assert.Contains("zauber-menu-item--danger", await delete.GetAttributeAsync("class") ?? "");
        await delete.ClickAsync();
        var confirm = page.Locator(".rz-dialog.zauber-dlg");
        await confirm.WaitForAsync();
        return confirm;
    }
}
