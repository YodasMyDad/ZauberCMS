using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Components.Editors;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Shared.Models;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Admin.E2E.Structure;

/// <summary>
/// R5.2, the Design view (mock-ups types/t01-a, t01-b, t04-a…t04-d, t20-c, t21-a, t33-a, t33-b, t39-a): one card per tab,
/// each property on the shared row with the type editor's actions, the tab panels, the property's alias following its
/// name while it is new, and deletes that ask first.
/// </summary>
public partial class TypeEditorTests
{
    private const string Shown = ".zauber-ws-scroll [role=tabpanel]:visible";
    private const string Panel = "[data-zauber-panel]";
    private const string Confirm = ".rz-dialog.zauber-dlg";

    [Fact]
    public async Task Add_tab_and_property_then_save_and_use_in_content()
    {
        var type = await CreateTypeAsync("Design flow", "designFlow");
        Guid? pageId = null;
        try
        {
            await site.Data.AllowUnderLegalAsync(type.Id);
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);

            // Add tab: the panel's rows and its verb (t04-a); the new tab is shown, empty (t01-b)
            await page.Locator($"{Head} .zauber-ws-tools").GetByRole(AriaRole.Button, new() { Name = "Add tab", Exact = true }).ClickAsync();
            var panel = page.Locator(Panel);
            await panel.Locator("input[name=tabName]").FillAsync("Extras");
            await panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Add tab", Exact = true }).ClickAsync();
            await Assertions.Expect(panel).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator($"{Head} [role=tab][aria-selected=true]")).ToHaveTextAsync("Extras");
            var empty = page.Locator($"{Shown} .zauber-empty");
            await Assertions.Expect(empty).ToContainTextAsync("This tab has no properties.");

            // Add property from the empty tab: the editor picker, then the row, whose alias follows its name (t20-c)
            await empty.GetByRole(AriaRole.Button, new() { Name = "Add property", Exact = true }).ClickAsync();
            await page.Locator(Panel).GetByText("Text box", new() { Exact = true }).First.ClickAsync();
            await Assertions.Expect(page.Locator(Panel)).ToHaveCountAsync(0);
            var row = page.Locator($"{Shown} .zauber-type-prop");
            await Assertions.Expect(row).ToHaveCountAsync(1);
            await row.Locator("input.zauber-type-prop-name").FillAsync("Sub title");
            await Assertions.Expect(row.Locator(".zauber-type-prop-alias")).ToHaveTextAsync("subTitle");
            await Assertions.Expect(row.Locator(".zauber-type-chip-name")).ToHaveTextAsync("Text box");
            await Assertions.Expect(row.Locator(".zauber-type-chip-alias")).ToHaveTextAsync("ZauberCMS.Textbox");

            await page.Locator("[data-zauber-save]").ClickAsync();
            await WaitForStoredAsync(type.Id, t => t.ContentProperties.Any(p => p.Alias == "subTitle" && p.TabAlias == "extras"));
            await AdminPage.AssertNoErrorAsync(page);

            // A page of the type shows the tab and the property
            pageId = await site.Data.AsAdministratorAsync(async sp =>
            {
                var stored = await sp.GetRequiredService<IContentService>().GetContentTypeAsync(new GetContentTypeParameters { Id = type.Id });
                var result = await sp.GetRequiredService<IContentService>().SaveContentAsync(new SaveContentParameters
                {
                    Content = new ContentItem
                    {
                        Name = "Design flow page", ContentTypeId = type.Id, ContentTypeAlias = stored!.Alias,
                        ParentId = site.Data.LegalId, Published = true
                    },
                    Blocks = []
                });
                Assert.True(result.Success, string.Join("; ", result.Messages.Select(m => m.Message)));
                return result.Entity!.Id;
            });
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{pageId}");
            await page.Locator(".zauber-ws-head input.zauber-name-input").WaitForAsync();
            await page.Locator(".zauber-ws-tabs [role=tab]").Filter(new() { HasText = "Extras" }).ClickAsync();
            await Assertions.Expect(page.Locator($"{Shown} .zauber-prop-label")).ToContainTextAsync(["Sub title"]);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            if (pageId is { } id)
            {
                await site.Data.DeletePageAsync(id);
            }

            await DeleteTypeAsync(type.Id);
        }
    }

    [Fact]
    public async Task Renaming_saved_property_keeps_alias()
    {
        var type = await CreateTypeAsync("Alias rows", "aliasRows", t => AddProperty(t, "Teaser", "teaser", new TextProperty()));
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);

            // A saved property: renamed, its alias stays (it changes only through Change alias, which carries values)
            var teaser = page.Locator($"{Shown} .zauber-type-prop").Filter(new() { Has = page.Locator(".zauber-type-prop-alias", new() { HasText = "teaser" }) });
            await teaser.Locator("input.zauber-type-prop-name").FillAsync("Teaser text");
            await Assertions.Expect(teaser.Locator(".zauber-type-prop-alias")).ToHaveTextAsync("teaser");

            // A new one follows its name until the type is saved with it
            await page.Locator($"{Head} .zauber-ws-tools").GetByRole(AriaRole.Button, new() { Name = "Add property", Exact = true }).ClickAsync();
            await page.Locator(Panel).GetByText("Text box", new() { Exact = true }).First.ClickAsync();
            await Assertions.Expect(page.Locator($"{Shown} .zauber-type-prop")).ToHaveCountAsync(2);
            var added = page.Locator($"{Shown} .zauber-type-prop").Last;
            await added.Locator("input.zauber-type-prop-name").FillAsync("Kicker");
            await Assertions.Expect(added.Locator(".zauber-type-prop-alias")).ToHaveTextAsync("kicker");
            await added.Locator("input.zauber-type-prop-name").FillAsync("Kicker line");
            await Assertions.Expect(added.Locator(".zauber-type-prop-alias")).ToHaveTextAsync("kickerLine");

            await page.Locator("[data-zauber-save]").ClickAsync();
            await WaitForStoredAsync(type.Id, t => t.ContentProperties.Any(p => p.Alias == "kickerLine"));
            var stored = (await TypeAsync(type.Id))!;
            Assert.Contains(stored.ContentProperties, p => p is { Alias: "teaser", Name: "Teaser text" });

            // Saved: renaming it keeps its alias too
            await added.Locator("input.zauber-type-prop-name").FillAsync("Kicker headline");
            await Assertions.Expect(added.Locator(".zauber-type-prop-alias")).ToHaveTextAsync("kickerLine");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteTypeAsync(type.Id);
        }
    }

    [Fact]
    public async Task Settings_action_hidden_when_editor_has_none()
    {
        var type = await CreateTypeAsync("Settings slots", "settingsSlots", t =>
        {
            AddProperty(t, "Headline", "headline", new TextProperty());
            AddProperty(t, "Featured", "featured", new SwitchProperty());
            // A second tab: with one, Change tab is left out too (ZA-1296), and this is about Settings' slot
            t.Tabs.Add(new Tab { Name = "SEO", SortOrder = 5 });
        });
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);

            var rows = page.Locator($"{Shown} .zauber-type-prop");
            await Assertions.Expect(rows).ToHaveCountAsync(2);
            // A text box has settings; True/false has none: no Settings button, its slot kept (t21-a)
            await Assertions.Expect(rows.Nth(0).GetByRole(AriaRole.Button, new() { Name = "Edit the settings of Headline" })).ToBeVisibleAsync();
            await Assertions.Expect(rows.Nth(1).GetByRole(AriaRole.Button, new() { Name = "Edit the settings of Featured" })).ToHaveCountAsync(0);
            await Assertions.Expect(rows.Nth(1).Locator(".zauber-type-action-slot")).ToHaveCountAsync(1);

            // So the actions line up: each row's Change tab and Delete at the same place
            foreach (var action in new[] { "Change the tab of", "Delete" })
            {
                var first = (await rows.Nth(0).GetByRole(AriaRole.Button, new() { Name = $"{action} Headline" }).BoundingBoxAsync())!;
                var second = (await rows.Nth(1).GetByRole(AriaRole.Button, new() { Name = $"{action} Featured" }).BoundingBoxAsync())!;
                Assert.Equal(first.X, second.X, 1);
            }

            // The first row can't move up, the last can't move down
            await Assertions.Expect(rows.Nth(0).GetByRole(AriaRole.Button, new() { Name = "Move Headline up" })).ToBeDisabledAsync();
            await Assertions.Expect(rows.Nth(1).GetByRole(AriaRole.Button, new() { Name = "Move Featured down" })).ToBeDisabledAsync();
            await Assertions.Expect(rows.Nth(0).GetByRole(AriaRole.Button, new() { Name = "Move Headline down" })).ToBeEnabledAsync();
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteTypeAsync(type.Id);
        }
    }

    [Fact]
    public async Task Delete_property_asks_first()
    {
        var type = await CreateTypeAsync("Delete asks", "deleteAsks", t => AddProperty(t, "Obsolete", "obsolete", new TextProperty()));
        Guid? pageId = null;
        try
        {
            pageId = await PageWithValueAsync(type, "Delete asks page", "obsolete", "A value");
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);
            var rows = page.Locator($"{Shown} .zauber-type-prop");

            // A saved property with a value: the confirm counts what saving deletes (t39-a); Cancel keeps it
            await rows.First.GetByRole(AriaRole.Button, new() { Name = "Delete Obsolete" }).ClickAsync();
            var confirm = page.Locator(Confirm);
            await Assertions.Expect(confirm.Locator(".zauber-dlg-head")).ToContainTextAsync("Delete Obsolete?");
            await Assertions.Expect(confirm.Locator(".zauber-type-impact li span")).ToHaveTextAsync(["1 value, on 1 page"]);
            await Assertions.Expect(confirm).ToContainTextAsync("This can't be undone.");
            await Assertions.Expect(confirm.GetByRole(AriaRole.Button, new() { Name = "Cancel" })).ToBeFocusedAsync();
            await confirm.GetByRole(AriaRole.Button, new() { Name = "Cancel" }).ClickAsync();
            await Assertions.Expect(confirm).ToHaveCountAsync(0);
            await Assertions.Expect(rows).ToHaveCountAsync(1);

            // A property not saved yet: nothing to count (t33-b)
            await page.Locator($"{Head} .zauber-ws-tools").GetByRole(AriaRole.Button, new() { Name = "Add property", Exact = true }).ClickAsync();
            await page.Locator(Panel).GetByText("Text box", new() { Exact = true }).First.ClickAsync();
            await Assertions.Expect(rows).ToHaveCountAsync(2);
            await rows.Last.Locator("input.zauber-type-prop-name").FillAsync("Fresh");
            await rows.Last.GetByRole(AriaRole.Button, new() { Name = "Delete Fresh" }).ClickAsync();
            await Assertions.Expect(confirm.Locator(".zauber-dlg-text")).ToHaveTextAsync(
                "No page has a value for it yet. It goes from Delete asks when you save.");
            await confirm.GetByRole(AriaRole.Button, new() { Name = "Delete", Exact = true }).ClickAsync();
            await Assertions.Expect(rows).ToHaveCountAsync(1);

            // Deleted, then saved: the property and its value go
            await rows.First.GetByRole(AriaRole.Button, new() { Name = "Delete Obsolete" }).ClickAsync();
            await confirm.GetByRole(AriaRole.Button, new() { Name = "Delete", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator($"{Shown} .zauber-empty")).ToBeVisibleAsync();
            Assert.Contains((await TypeAsync(type.Id))!.ContentProperties, p => p.Alias == "obsolete");
            await page.Locator("[data-zauber-save]").ClickAsync();
            await WaitForStoredAsync(type.Id, t => t.ContentProperties.All(p => p.Alias != "obsolete"));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            if (pageId is { } id)
            {
                await site.Data.DeletePageAsync(id);
            }

            await DeleteTypeAsync(type.Id);
        }
    }

    // A property on the type's first own tab, as the type editor adds one
    private static void AddProperty(ContentType type, string name, string alias, ZauberCMS.Core.Content.Interfaces.IContentProperty editor)
    {
        var tab = type.Tabs.First(t => !t.IsSystemTab);
        type.ContentProperties.Add(new PropertyType
        {
            Name = name, Alias = alias, Component = editor.GetType().FullName, ComponentAlias = editor.Alias,
            TabId = tab.Id, TabAlias = tab.Alias, SortOrder = type.ContentProperties.Count + 1, FullWidth = editor.FullWidth
        });
    }

    // A published page of the type under Legal, with a value for one property
    private async Task<Guid> PageWithValueAsync(ContentType type, string name, string alias, string value)
    {
        await site.Data.AllowUnderLegalAsync(type.Id);
        return await site.Data.AsAdministratorAsync(async sp =>
        {
            var content = sp.GetRequiredService<IContentService>();
            var stored = (await content.GetContentTypeAsync(new GetContentTypeParameters { Id = type.Id }))!;
            var property = stored.ContentProperties.First(p => p.Alias == alias);
            var item = new ContentItem
            {
                Name = name, ContentTypeId = type.Id, ContentTypeAlias = stored.Alias, ParentId = site.Data.LegalId,
                Published = true
            };
            item.PropertyData.Add(new ContentPropertyValue
                { ContentId = item.Id, Alias = alias, ContentTypePropertyId = property.Id, Value = value });
            var result = await content.SaveContentAsync(new SaveContentParameters { Content = item, Blocks = [] });
            Assert.True(result.Success, string.Join("; ", result.Messages.Select(m => m.Message)));
            return result.Entity!.Id;
        });
    }
}
