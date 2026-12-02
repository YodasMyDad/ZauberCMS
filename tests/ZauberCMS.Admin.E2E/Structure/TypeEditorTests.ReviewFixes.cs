using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Components.Editors;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tags.Interfaces;
using ZauberCMS.Core.Tags.Parameters;

namespace ZauberCMS.Admin.E2E.Structure;

/// <summary>
/// The P5 review's type workspace findings (lane p5f): Change alias refuses an empty alias and is tested at last
/// (ZA-1289, ZA-1298), and the keyboard's focus after Reorder, Move to another tab, a tab's delete and Enter in the alias
/// box (ZA-1290…ZA-1293), Enter in the Tags settings (ZA-1294), one confirm for a double click (ZA-1295) and no Change
/// tab with one tab (ZA-1296). The focus is read from <c>document.activeElement</c> after a real key press.
/// </summary>
public partial class TypeEditorTests
{
    // The focused element (document.activeElement): its role and its name (its aria-label, else its text without its
    // icons' ligatures)
    private static Task<string> FocusedAsync(IPage page) => page.EvaluateAsync<string>(
        "() => { const e = document.activeElement; if (!e || e === document.body) return 'body'; " +
        "const copy = e.cloneNode(true); copy.querySelectorAll('.rzi, .notranslate').forEach(i => i.remove()); " +
        "return (e.getAttribute('role') ?? e.tagName.toLowerCase()) + ':' + (e.getAttribute('aria-label') ?? copy.textContent).trim(); }");

    // The values of the panel's text boxes (a box's value is a property, not its attribute)
    private static Task<string[]> PanelValuesAsync(IPage page) => page.EvaluateAsync<string[]>(
        "() => Array.from(document.querySelectorAll('[data-zauber-panel] input')).map(i => i.value)");

    private static ILocator PropertyRow(IPage page, string alias) =>
        page.Locator($"{Shown} .zauber-type-prop").Filter(new() { Has = page.Locator(".zauber-type-prop-alias", new() { HasText = alias }) });

    // ZA-1289, ZA-1298: Change alias kept a saved alias as it is, cleans a typed one, and took an empty one (or one that
    // cleans to nothing), leaving the property with no alias and no way to give it one; nothing tested the panel
    [Fact]
    public async Task ZA1289_change_alias_keeps_cleans_and_refuses_an_empty_alias()
    {
        var type = await CreateTypeAsync("Alias changes", "aliasChanges", t =>
        {
            AddProperty(t, "Homepage", "Homepage", new TextProperty());
            // Stored before an empty alias was refused: the service's save takes it
            AddProperty(t, "Teaser", "", new TextProperty());
        });
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);
            var panel = page.Locator(Panel);
            var homepage = PropertyRow(page, "Homepage");

            // Left as it was: kept, its case too (ZA-1061 turned it into "homepage")
            await homepage.Locator(".zauber-type-prop-alias").ClickAsync();
            await panel.Locator("input[name=propertyChangeAlias]").PressAsync("Enter");
            await Assertions.Expect(panel).ToHaveCountAsync(0);
            await Assertions.Expect(homepage.Locator(".zauber-type-prop-alias")).ToHaveTextAsync("Homepage");

            // Typed: spaces and what an alias can't have go, its case kept
            await homepage.Locator(".zauber-type-prop-alias").ClickAsync();
            await panel.Locator("input[name=propertyChangeAlias]").FillAsync("Meta Title");
            await panel.Locator("input[name=propertyChangeAlias]").PressAsync("Enter");
            await Assertions.Expect(panel).ToHaveCountAsync(0);
            var metaTitle = PropertyRow(page, "MetaTitle");
            await Assertions.Expect(metaTitle.Locator(".zauber-type-prop-alias")).ToHaveTextAsync("MetaTitle");

            // Nothing left once cleaned: refused under the box, the panel open
            await metaTitle.Locator(".zauber-type-prop-alias").ClickAsync();
            var box = panel.Locator("input[name=propertyChangeAlias]");
            foreach (var typed in new[] { "!!!", "" })
            {
                await box.FillAsync(typed);
                await box.PressAsync("Enter");
                await Assertions.Expect(panel.Locator(".zauber-field-message")).ToContainTextAsync("Enter an alias for this property");
                await Assertions.Expect(box).ToHaveAttributeAsync("aria-invalid", "true");
                await Assertions.Expect(box).ToBeFocusedAsync();
            }

            await RecycleBin.RecycleBinPageTests.AssertNoAxeViolationsAsync(page);
            await box.FillAsync("MetaTitle");
            await box.PressAsync("Enter");
            await Assertions.Expect(panel).ToHaveCountAsync(0);

            // A property stored with no alias: the type's save refuses it under its name, and its row's button gives it one
            await page.Locator("[data-zauber-save]").ClickAsync();
            // The second row: its button's name changes with the alias
            var teaser = page.Locator($"{Shown} .zauber-type-prop").Nth(1);
            await Assertions.Expect(teaser.Locator("input.zauber-type-prop-name")).ToHaveValueAsync("Teaser");
            await Assertions.Expect(teaser.Locator(".zauber-field-message")).ToContainTextAsync("Enter an alias for this property");
            await teaser.GetByRole(AriaRole.Button, new() { Name = "Change alias", Exact = true }).ClickAsync();
            await box.FillAsync("teaser");
            await box.PressAsync("Enter");
            await Assertions.Expect(teaser.Locator(".zauber-type-prop-alias")).ToHaveTextAsync("teaser");
            await page.Locator("[data-zauber-save]").ClickAsync();
            await WaitForStoredAsync(type.Id, t => t.ContentProperties.Select(p => p.Alias).Order().SequenceEqual(["MetaTitle", "teaser"]));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteTypeAsync(type.Id);
        }
    }

    // ZA-1298: a new property's alias follows its name; Change alias sets it and stops the following (RV-38)
    [Fact]
    public async Task ZA1298_change_alias_on_a_new_property_stops_it_following_its_name()
    {
        var type = await CreateTypeAsync("Alias following", "aliasFollowing", t => AddProperty(t, "Headline", "headline", new TextProperty()));
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);

            await page.Locator($"{Head} .zauber-ws-tools").GetByRole(AriaRole.Button, new() { Name = "Add property", Exact = true }).ClickAsync();
            await page.Locator(Panel).GetByText("Text box", new() { Exact = true }).First.ClickAsync();
            await Assertions.Expect(page.Locator($"{Shown} .zauber-type-prop")).ToHaveCountAsync(2);
            var added = page.Locator($"{Shown} .zauber-type-prop").Last;
            await added.Locator("input.zauber-type-prop-name").FillAsync("Intro");
            await Assertions.Expect(added.Locator(".zauber-type-prop-alias")).ToHaveTextAsync("intro");

            await added.Locator(".zauber-type-prop-alias").ClickAsync();
            await page.Locator(Panel).Locator("input[name=propertyChangeAlias]").FillAsync("summary");
            await page.Locator(Panel).Locator("input[name=propertyChangeAlias]").PressAsync("Enter");
            await Assertions.Expect(added.Locator(".zauber-type-prop-alias")).ToHaveTextAsync("summary");

            // Renamed after: the alias set stays
            await added.Locator("input.zauber-type-prop-name").FillAsync("Introduction");
            await Assertions.Expect(added.Locator(".zauber-type-prop-alias")).ToHaveTextAsync("summary");
            await page.Locator("[data-zauber-save]").ClickAsync();
            await WaitForStoredAsync(type.Id, t => t.ContentProperties.Any(p => p is { Alias: "summary", Name: "Introduction" }));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteTypeAsync(type.Id);
        }
    }

    // ZA-1290: Reorder and Done reordering were two buttons, so a press removed the one with the focus
    [Fact]
    public async Task ZA1290_reorder_and_done_reordering_keep_the_focus()
    {
        var type = await CreateTypeAsync("Reorder focus", "reorderFocus", t =>
        {
            AddProperty(t, "Title", "title", new TextProperty());
            AddProperty(t, "Summary", "summary", new TextProperty());
        });
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);

            await page.Locator($"{Head} .zauber-ws-tools").GetByRole(AriaRole.Button, new() { Name = "Reorder", Exact = true }).FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator(Reorder)).ToBeVisibleAsync();
            Assert.Equal("button:Done reordering", await FocusedAsync(page));

            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator(Reorder)).ToHaveCountAsync(0);
            Assert.Equal("button:Reorder", await FocusedAsync(page));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteTypeAsync(type.Id);
        }
    }

    // ZA-1290: the data source's Clear goes as it clears, and the focus fell to the panel
    [Fact]
    public async Task ZA1290_clear_hands_the_focus_to_the_data_source_it_cleared()
    {
        var type = await CreateTypeAsync("Clear focus", "clearFocus", t => AddProperty(t, "Colours", "colours", new DropdownListProperty()));
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);

            await page.GetByRole(AriaRole.Button, new() { Name = "Edit the settings of Colours", Exact = true }).ClickAsync();
            var panel = page.Locator(Panel);
            await panel.GetByRole(AriaRole.Tab, new() { Name = "Data" }).ClickAsync();
            await panel.Locator(".zauber-list-source button", new() { HasText = "Datasource" }).ClickAsync();
            await panel.Locator(".zauber-list-datasource .rz-dropdown").ClickAsync();
            await page.Locator(".rz-dropdown-item", new() { HasText = "Countries data" }).ClickAsync();

            var clear = panel.Locator(".zauber-list-datasource").GetByRole(AriaRole.Button, new() { Name = "Clear", Exact = true });
            await clear.FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(clear).ToHaveCountAsync(0);
            Assert.True(await page.EvaluateAsync<bool>(
                    "() => !!document.activeElement && !!document.activeElement.closest('.zauber-list-datasource .rz-dropdown')"),
                $"The focus is on {await FocusedAsync(page)}");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteTypeAsync(type.Id);
        }
    }

    // ZA-1291, ZA-1296: after Move to another tab the row was on a tab not shown and the focus on the page; with one
    // tab, Change tab opened a panel with nowhere to go
    [Fact]
    public async Task ZA1291_move_to_another_tab_shows_it_and_the_focus_comes_back()
    {
        var single = await CreateTypeAsync("One tab", "oneTab", t => AddProperty(t, "Title", "title", new TextProperty()));
        var type = await CreateTypeAsync("Move to tab", "moveToTab", t =>
        {
            AddProperty(t, "Teaser", "teaser", new TextProperty());
            t.Tabs.Add(new Tab { Name = "SEO", SortOrder = 5 });
        });
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();

            // One tab: no Change tab, its slot kept so the actions line up
            await OpenAsync(page, single.Id);
            var title = PropertyRow(page, "title");
            await Assertions.Expect(title.GetByRole(AriaRole.Button, new() { Name = "Change the tab of Title" })).ToHaveCountAsync(0);
            await Assertions.Expect(title.Locator(".zauber-prop-actions .zauber-type-action-slot")).ToHaveCountAsync(1);

            await OpenAsync(page, type.Id);
            var change = PropertyRow(page, "teaser").GetByRole(AriaRole.Button, new() { Name = "Change the tab of Teaser" });
            await change.FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            var panel = page.Locator(Panel);
            await panel.GetByRole(AriaRole.Option, new() { Name = "SEO" }).ClickAsync();
            await panel.GetByRole(AriaRole.Button, new() { Name = "Move", Exact = true }).FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(panel).ToHaveCountAsync(0);

            // The SEO tab shown, the row on it, the focus back on its Change tab
            await Assertions.Expect(page.Locator($"{Head} [role=tab][aria-selected=true]")).ToHaveTextAsync("SEO");
            await Assertions.Expect(PropertyRow(page, "teaser")).ToBeVisibleAsync();
            await Assertions.Expect(change).ToBeFocusedAsync();
            Assert.Equal("button:Change the tab of Teaser", await FocusedAsync(page));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteTypeAsync(type.Id);
            await DeleteTypeAsync(single.Id);
        }
    }

    // ZA-1292: deleting a tab dropped the focus to the page; it goes to the tab now shown, else Add tab
    [Fact]
    public async Task ZA1292_deleting_a_tab_moves_the_focus_to_the_tab_shown_or_add_tab()
    {
        var type = await CreateTypeAsync("Tab delete focus", "tabDeleteFocus", t =>
        {
            AddProperty(t, "Title", "title", new TextProperty());
            t.Tabs.Add(new Tab { Name = "Downloads", SortOrder = 5 });
            var extras = new Tab { Name = "Extras", SortOrder = 6 };
            t.Tabs.Add(extras);
            var editor = new TextProperty();
            t.ContentProperties.Add(new PropertyType
            {
                Name = "Note", Alias = "note", Component = editor.GetType().FullName, ComponentAlias = editor.Alias,
                TabId = extras.Id, TabAlias = extras.Alias, SortOrder = 9
            });
        });
        var empty = await CreateTypeAsync("Last tab focus", "lastTabFocus");
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);
            var tabs = page.Locator($"{Head} [role=tab]");
            await tabs.Filter(new() { HasText = "Downloads" }).ClickAsync();

            // The empty tab's "Delete this tab", by the keyboard, then Delete in the confirm
            await page.Locator($"{Shown} .zauber-empty").GetByRole(AriaRole.Button, new() { Name = "Delete this tab" }).FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            await ConfirmDeleteByKeyboardAsync(page);
            await Assertions.Expect(tabs).ToHaveTextAsync(["Content", "Extras"]);
            await Assertions.Expect(page.Locator($"{Head} [role=tab][aria-selected=true]")).ToHaveTextAsync("Extras");
            await Assertions.Expect(page.Locator($"{Head} [role=tab][aria-selected=true]")).ToBeFocusedAsync();

            // The only tab deleted from its Edit tab panel: Edit tab goes with it, so Add tab takes the focus
            await OpenAsync(page, empty.Id);
            await page.Locator($"{Head} .zauber-ws-tools").GetByRole(AriaRole.Button, new() { Name = "Edit tab", Exact = true }).ClickAsync();
            await page.Locator(Panel).Locator(".zauber-footer-actions-start").GetByRole(AriaRole.Button, new() { Name = "Delete tab" }).ClickAsync();
            await ConfirmDeleteByKeyboardAsync(page);
            await Assertions.Expect(page.Locator(Panel)).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator($"{Head} .zauber-ws-tools").GetByRole(AriaRole.Button, new() { Name = "Add tab", Exact = true }))
                .ToBeFocusedAsync();
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteTypeAsync(type.Id);
            await DeleteTypeAsync(empty.Id);
        }
    }

    // The confirm puts its first focus on Cancel (RV-32) once it is drawn: wait for it, then Tab to Delete and press
    // Enter, as a keyboard user does (a focus set on Delete before that first focus was taken back to Cancel)
    private static async Task ConfirmDeleteByKeyboardAsync(IPage page)
    {
        var confirm = page.Locator(Confirm);
        await Assertions.Expect(confirm.GetByRole(AriaRole.Button, new() { Name = "Cancel", Exact = true })).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(confirm.GetByRole(AriaRole.Button, new() { Name = "Delete", Exact = true })).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Enter");
    }

    // ZA-1293: Enter in the unlocked alias box saved, the box went with the lock, and the focus fell to the page
    [Fact]
    public async Task ZA1293_enter_in_the_unlocked_alias_box_leaves_the_focus_on_the_lock()
    {
        var type = await CreateTypeAsync("Enter keeps focus", "enterKeepsFocus");
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);

            await page.Locator($"{Alias} button.zauber-alias-lock").ClickAsync();
            var box = page.Locator($"{Alias} input.zauber-alias-input");
            await Assertions.Expect(box).ToBeFocusedAsync();
            await box.FillAsync("enterKeptFocus");
            await page.Keyboard.PressAsync("Enter");
            await WaitForStoredAsync(type.Id, t => t.Alias == "enterKeptFocus");
            await Assertions.Expect(box).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator($"{Alias} button.zauber-alias-lock")).ToBeFocusedAsync();
            Assert.Equal("button:Unlock alias", await FocusedAsync(page));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteTypeAsync(type.Id);
        }
    }

    // ZA-1294: Enter in the Tags settings' new-tag box sent the panel's form: it saved and closed, the tag not added
    [Fact]
    public async Task ZA1294_enter_in_the_new_tag_box_adds_the_tag_and_keeps_the_panel()
    {
        var type = await CreateTypeAsync("Tag settings", "tagSettings", t => AddProperty(t, "Tags", "tags", new TagsProperty()));
        var tag = $"summer{Guid.NewGuid():N}"[..12];
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);

            await PropertyRow(page, "tags").GetByRole(AriaRole.Button, new() { Name = "Edit the settings of Tags" }).ClickAsync();
            var panel = page.Locator(Panel);
            var box = panel.GetByRole(AriaRole.Textbox, new() { Name = "New tag" });
            await box.FillAsync(tag);
            await box.PressAsync("Enter");

            await Assertions.Expect(box).ToHaveValueAsync("");
            Assert.Contains(tag, await PanelValuesAsync(page));
            await Assertions.Expect(panel).ToHaveCountAsync(1);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.AsAdministratorAsync(async sp =>
            {
                await sp.GetRequiredService<ITagService>().DeleteTagAsync(new DeleteTagParameters { TagName = tag });
                return true;
            });
            await DeleteTypeAsync(type.Id);
        }
    }

    // ZA-1295: a double click on Delete opened two confirms, the dry run between them
    [Fact]
    public async Task ZA1295_a_double_click_on_delete_opens_one_confirm()
    {
        var type = await CreateTypeAsync("Double delete", "doubleDelete", t => AddProperty(t, "Title", "title", new TextProperty()));
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);

            await PropertyRow(page, "title").GetByRole(AriaRole.Button, new() { Name = "Delete Title" }).DblClickAsync();
            await Assertions.Expect(page.Locator(Confirm)).ToHaveCountAsync(1);
            await page.WaitForTimeoutAsync(500);
            await Assertions.Expect(page.Locator(Confirm)).ToHaveCountAsync(1);
            await page.Locator(Confirm).GetByRole(AriaRole.Button, new() { Name = "Cancel", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator(Confirm)).ToHaveCountAsync(0);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteTypeAsync(type.Id);
        }
    }
}
