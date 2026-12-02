using System.Text.Json;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Components.Editors;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Admin.E2E.Workspace;

/// <summary>
/// E09 (UI redesign R3.17; mock-ups <c>editors/e09-a</c> to <c>e09-c</c>; RV-34): the navigation editor built up in the
/// browser (an item linked to a page, a typed link, an item under one with the row's "+", the Sort panel), saved, and
/// shown again after a reload.
/// </summary>
public partial class PropertyEditorsE08E14Tests
{
    [Fact]
    public async Task Navigation_saves_and_reloads()
    {
        var made = await EditorTestPage.CreateAsync(site, "E09 navigation",
            new EditorTestProperty("Main navigation", "mainNavigation", new NavigationProperty()));
        IBrowserContext? context = null;
        var passed = false;
        try
        {
            (context, var page) = await OpenAsync(made);
            var editor = page.Locator("[role=group][aria-label='Main navigation']");
            var rows = editor.Locator(".zauber-navtree .zauber-navtree-name");

            // Nothing yet: Add item only, nothing to sort
            await Assertions.Expect(editor.Locator(".zauber-navtree")).ToHaveCountAsync(0);
            await Assertions.Expect(editor.GetByRole(AriaRole.Button, new() { Name = "Sort items" })).ToHaveCountAsync(0);

            // An item linked to a page: Choose content on the URL row, the page picked in its panel
            await editor.GetByRole(AriaRole.Button, new() { Name = "Add item" }).ClickAsync();
            var panel = page.Locator("[data-zauber-panel]").Last;
            await Assertions.Expect(panel.Locator(".zauber-panel-title, h2").First).ToContainTextAsync("Navigation item");
            await panel.GetByRole(AriaRole.Button, new() { Name = "Choose content" }).ClickAsync();
            var picker = page.Locator("[data-zauber-panel]").Last;
            await picker.Locator(".rz-treenode-content", new() { HasText = "Home" }).First.ClickAsync();
            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(1);
            await Assertions.Expect(panel.GetByRole(AriaRole.Textbox, new() { Name = "Name" })).ToHaveValueAsync("Home");
            await Assertions.Expect(panel.Locator(".zauber-navitem-linked > span"))
                .ToHaveTextAsync("Linked to a page: the URL follows the page when it moves.");
            // Choose content went; Remove the linked page, in its place, has the focus
            await Assertions.Expect(panel.GetByRole(AriaRole.Button, new() { Name = "Remove the linked page" })).ToBeFocusedAsync();
            await panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);

            // A typed link
            await editor.GetByRole(AriaRole.Button, new() { Name = "Add item" }).ClickAsync();
            panel = page.Locator("[data-zauber-panel]").Last;
            await panel.GetByRole(AriaRole.Textbox, new() { Name = "Name" }).FillAsync("Instagram");
            await panel.GetByRole(AriaRole.Textbox, new() { Name = "URL" }).FillAsync("https://www.instagram.com/fenwickhale");
            await panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);
            await Assertions.Expect(rows).ToHaveTextAsync(["Home", "Instagram"]);

            // An item under Home, from the row's "+"
            var home = editor.Locator(".rz-treenode-content", new() { Has = page.Locator(".zauber-navtree-name[title='Home']") });
            await home.HoverAsync();
            await home.GetByRole(AriaRole.Button, new() { Name = "Create under Home" }).ClickAsync();
            panel = page.Locator("[data-zauber-panel]").Last;
            await panel.GetByRole(AriaRole.Textbox, new() { Name = "Name" }).FillAsync("Team");
            await panel.GetByRole(AriaRole.Textbox, new() { Name = "URL" }).FillAsync("/team");
            await panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
            await Assertions.Expect(rows).ToHaveTextAsync(["Home", "Team", "Instagram"]);
            await Assertions.Expect(editor.Locator(".zauber-navtree-url").Nth(1)).ToHaveTextAsync("/team");

            // Sort items: Instagram up, the focus kept on its Up
            await editor.GetByRole(AriaRole.Button, new() { Name = "Sort items" }).ClickAsync();
            panel = page.Locator("[data-zauber-panel]").Last;
            await Assertions.Expect(panel.Locator(".zauber-sort-name")).ToHaveTextAsync(["Home", "Instagram"]);
            var up = panel.GetByRole(AriaRole.Button, new() { Name = "Move Instagram up" });
            await up.ClickAsync();
            await Assertions.Expect(panel.Locator(".zauber-sort-name")).ToHaveTextAsync(["Instagram", "Home"]);
            await Assertions.Expect(up).ToBeFocusedAsync();
            await panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
            await Assertions.Expect(rows).ToHaveTextAsync(["Instagram", "Home", "Team"]);

            await SaveAsync(page);
            var stored = JsonSerializer.Deserialize<List<NavigationItem>>((await made.ValueAsync("mainNavigation"))!)!;
            Assert.Equal(["Instagram", "Home"], stored.Select(i => i.Name));
            Assert.Equal("https://www.instagram.com/fenwickhale", stored[0].Url);
            Assert.Null(stored[0].ContentId);
            Assert.Equal(site.Data.HomeId, stored[1].ContentId);
            // A chosen page is stored as its link, not its stored URL ("home"), which an href reads as relative (ZA-941)
            Assert.Equal("/home", stored[1].Url);
            Assert.Equal(["Team"], stored[1].Children.Select(i => i.Name));

            await ReloadAsync(page);
            await Assertions.Expect(rows).ToHaveTextAsync(["Instagram", "Home", "Team"]);
            await Assertions.Expect(editor.Locator(".zauber-navtree-url").First).ToHaveTextAsync("https://www.instagram.com/fenwickhale");
            await Assertions.Expect(editor.Locator(".zauber-navtree-url").Nth(1)).ToHaveTextAsync("/home");
            // A page's icon and a link's
            await Assertions.Expect(editor.Locator(".rz-treenode-label > .rzi").First).ToHaveTextAsync("link");
            await Assertions.Expect(editor.Locator(".rz-treenode-label > .rzi").Nth(1)).ToHaveTextAsync("description");

            // A row opens its item, named under the panel's title, and opens it again once the panel has closed
            for (var time = 0; time < 2; time++)
            {
                await editor.Locator(".zauber-navtree-name[title='Instagram']").ClickAsync();
                panel = page.Locator("[data-zauber-panel]").Last;
                await Assertions.Expect(panel.Locator(".zauber-panel-subtitle")).ToHaveTextAsync("Instagram");
                await panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Cancel" }).ClickAsync();
                await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);
                // The row is not left selected in a tree that has no selection (ZA-940)
                await Assertions.Expect(editor.Locator("[aria-selected='true']")).ToHaveCountAsync(0);
            }

            await AdminPage.AssertNoErrorAsync(page);
            passed = true;
        }
        finally
        {
            await FinishAsync(made, context, passed);
        }
    }
}
