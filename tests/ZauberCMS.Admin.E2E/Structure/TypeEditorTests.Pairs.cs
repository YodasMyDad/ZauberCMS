using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Components.Editors;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Admin.E2E.Structure;

/// <summary>
/// The after-P5 comparison with the approved mock-ups (lane p5f, `pairs-p5`): the type page's and its panels' (a)s,
/// ZA-1299 a1…a28, each read from the page as the browser draws it.
/// </summary>
public partial class TypeEditorTests
{
    private static Task<double> WidthAsync(ILocator locator) => locator.EvaluateAsync<double>("e => e.getBoundingClientRect().width");

    private static Task<string> StyleAsync(ILocator locator, string property) =>
        locator.EvaluateAsync<string>($"e => getComputedStyle(e).getPropertyValue('{property}')");

    // a10, a11 (t20-a, t20-b): the alias lock is 24px high, so the band is as drawn; the unlocked box is 128px wide
    [Fact]
    public async Task ZA1299_the_alias_lock_and_box_are_their_drawn_size()
    {
        var type = await CreateTypeAsync("Pairs alias", "pairsAlias");
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);
            var lockButton = page.Locator($"{Alias} button.zauber-alias-lock");
            Assert.Equal(24, await lockButton.EvaluateAsync<double>("e => e.getBoundingClientRect().height"));
            await lockButton.ClickAsync();
            Assert.Equal(128, await WidthAsync(page.Locator($"{Alias} input.zauber-alias-input")));
        }
        finally
        {
            await DeleteTypeAsync(type.Id);
        }
    }

    // a4, a5, a6, a15 (t06, t07-a, t07-b, t34-a): the Templates card's line, the list boxes' filter with its edge, the
    // block label in the code face, a read-only value across its field
    [Fact]
    public async Task ZA1299_the_views_cards_are_as_drawn()
    {
        var type = await CreateTypeAsync("Pairs views", "pairsViews", t => AddProperty(t, "Title", "title", new TextProperty()));
        var element = await CreateTypeAsync("Pairs element", "pairsElement", t => t.IsElementType = true);
        var pageId = await PageWithValueAsync(type, "Pairs views page", "title", "A title");
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);

            await page.Locator($"{Head} .zauber-viewbar [role=radio]").Filter(new() { HasText = "Templates" }).ClickAsync();
            await Assertions.Expect(page.Locator(".zauber-ws-scroll .zauber-box-head")).ToContainTextAsync("Views editors can choose for Pairs views pages");
            var filter = page.Locator(".zauber-ws-scroll .zauber-listbox .rz-listbox-filter-container input").First;
            Assert.Equal("1px", await StyleAsync(filter, "border-top-width"));

            // Is element type read only (the type has a page): across its field, not a chip
            await page.Locator($"{Head} .zauber-viewbar [role=radio]").Filter(new() { HasText = "Settings" }).ClickAsync();
            var readOnly = page.Locator(".zauber-type-readonly").First;
            Assert.True(await WidthAsync(readOnly) > 400, $"The read-only value is {await WidthAsync(readOnly)}px wide");

            await OpenAsync(page, element.Id);
            await page.Locator($"{Head} .zauber-viewbar [role=radio]").Filter(new() { HasText = "Settings" }).ClickAsync();
            Assert.Contains("monospace", await StyleAsync(page.Locator("input[name=contentTypeBlockLabel]"), "font-family"));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(pageId);
            await DeleteTypeAsync(type.Id);
            await DeleteTypeAsync(element.Id);
        }
    }

    // a2, a3, a9, a1 (t04-a, t04-b, s06-b, t03-c): the tab panels' stepper, Move to another tab's lede, the reorder hint's
    // words, Change alias's notice in the default tone
    [Fact]
    public async Task ZA1299_the_tab_panels_and_change_alias_are_as_drawn()
    {
        var type = await CreateTypeAsync("Pairs panels", "pairsPanels", t =>
        {
            AddProperty(t, "Title", "title", new TextProperty());
            t.Tabs.Add(new Tab { Name = "SEO", SortOrder = 5 });
        });
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);
            var panel = page.Locator(Panel);

            await page.Locator($"{Head} .zauber-ws-tools").GetByRole(AriaRole.Button, new() { Name = "Add tab", Exact = true }).ClickAsync();
            await Assertions.Expect(panel.Locator(".rz-numeric.zauber-num")).ToHaveCountAsync(1);
            await panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Cancel" }).ClickAsync();
            await Assertions.Expect(panel).ToHaveCountAsync(0);

            await PropertyRow(page, "title").GetByRole(AriaRole.Button, new() { Name = "Change the tab of Title" }).ClickAsync();
            var lede = panel.Locator(".zauber-change-tab-lede");
            Assert.Equal("14px", await StyleAsync(lede, "font-size"));
            await panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Cancel" }).ClickAsync();
            await Assertions.Expect(panel).ToHaveCountAsync(0);

            await PropertyRow(page, "title").Locator(".zauber-type-prop-alias").ClickAsync();
            await Assertions.Expect(panel.Locator(".zauber-alert-warning")).ToHaveCountAsync(0);
            await Assertions.Expect(panel.Locator(".zauber-alert")).ToContainTextAsync("Changing the alias can break the front end of your site");
            await panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Cancel" }).ClickAsync();
            await Assertions.Expect(panel).ToHaveCountAsync(0);

            await page.Locator($"{Head} .zauber-ws-tools").GetByRole(AriaRole.Button, new() { Name = "Reorder", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator(Reorder)).ToContainTextAsync("its Up and Down buttons");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteTypeAsync(type.Id);
        }
    }

    // a7 (t08-a): a composition's own rows' sort order is the 88px stepper
    [Fact]
    public async Task ZA1299_a_compositions_sort_order_is_the_short_stepper()
    {
        var composition = await CreateTypeAsync("Pairs composition", "pairsComposition", t =>
        {
            t.IsComposition = true;
            AddProperty(t, "Meta", "pairsMeta", new TextProperty());
        });
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, composition.Id);
            var sort = page.Locator($"{Shown} .rz-numeric.zauber-type-prop-sort").First;
            await Assertions.Expect(sort).ToHaveClassAsync(new System.Text.RegularExpressions.Regex("zauber-num"));
            Assert.Equal(88, await WidthAsync(sort));
        }
        finally
        {
            await DeleteTypeAsync(composition.Id);
        }
    }

    // a12, a14 (t33-a, t39-d): the confirms name the type in bold, and list the tab's properties as "A, B and C"
    [Fact]
    public async Task ZA1299_the_tab_confirms_bold_the_names_and_list_them_with_and()
    {
        var type = await CreateTypeAsync("Pairs confirms", "pairsConfirms", t =>
        {
            AddProperty(t, "Title", "title", new TextProperty());
            AddProperty(t, "Teaser", "teaser", new TextProperty());
            AddProperty(t, "Body", "body", new TextProperty());
            t.Tabs.Add(new Tab { Name = "Downloads", SortOrder = 5 });
        });
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);
            var confirm = page.Locator(Confirm);

            await page.Locator($"{Head} [role=tab]").Filter(new() { HasText = "Downloads" }).ClickAsync();
            await page.Locator($"{Shown} .zauber-empty").GetByRole(AriaRole.Button, new() { Name = "Delete this tab" }).ClickAsync();
            await Assertions.Expect(confirm.Locator(".zauber-dlg-text b")).ToHaveTextAsync("Pairs confirms");
            await confirm.GetByRole(AriaRole.Button, new() { Name = "Cancel", Exact = true }).ClickAsync();
            await Assertions.Expect(confirm).ToHaveCountAsync(0);

            await page.Locator($"{Head} [role=tab]").Filter(new() { HasText = "Content" }).ClickAsync();
            await page.Locator($"{Head} .zauber-ws-tools").GetByRole(AriaRole.Button, new() { Name = "Edit tab", Exact = true }).ClickAsync();
            await page.Locator(Panel).Locator(".zauber-footer-actions-start").GetByRole(AriaRole.Button, new() { Name = "Delete tab" }).ClickAsync();
            await Assertions.Expect(confirm.Locator(".zauber-dlg-text").First).ToContainTextAsync("Title, Teaser and Body");
            await Assertions.Expect(confirm.Locator(".zauber-dlg-text b").First).ToHaveTextAsync("Content");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteTypeAsync(type.Id);
        }
    }
}
