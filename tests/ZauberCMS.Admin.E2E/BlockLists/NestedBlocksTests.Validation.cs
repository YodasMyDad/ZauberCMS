using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;

namespace ZauberCMS.Admin.E2E.BlockLists;

/// <summary>
/// Blocks with problems on the page (UI redesign R4.6, R4.18; guide §8.7; mock-ups blocklist/bl-07, bl-27, bl-28): a
/// block left with a problem and one never opened refuse the page's save alike, each in the summary as the path to its
/// field; the block's row says how many, every block it sits in "Contains problems", the list "N problems in these
/// blocks" and the tab counts them; the first row in error takes the focus, and the summary's link (or Enter on the row)
/// opens the panels down to the field, marked.
/// </summary>
public partial class NestedBlocksTests
{
    private const string PathToTitle = "Blocks › Before you visit › Is it step-free? › Getting here › Title";

    private static ILocator Row(ILocator scope, string label) =>
        scope.GetByRole(AriaRole.Group, new() { Name = label, Exact = true });

    private static ILocator Badge(ILocator row) => row.Locator(".block-list-item-row > .block-list-item-error span");

    private static Task ClickSaveAsync(IPage page) =>
        page.Locator(".zauber-ws > .zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true })
            .ClickAsync();

    [Fact]
    public async Task Summary_link_opens_invalid_nested_block()
    {
        var samples = new BlockListSamples(site);
        try
        {
            var nested = await NestedAsync(samples);
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await OpenPageAsync(context, nested.Page);
            await OpenAsync(page, -1, "Before you visit", 1);
            var level2 = await OpenAsync(page, 0, "Is it step-free?", 2);
            var level3 = await OpenAsync(page, 1, "Getting here", 3);

            // Level 3 left with its Title empty (bl-28): level 2's row says so, its list counts it, its tab too
            await Title(level3).FillAsync("");
            await level3.GetByRole(AriaRole.Button, new() { Name = KeepBack, Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(2);
            await Assertions.Expect(Badge(Row(level2, "Getting here"))).ToHaveTextAsync("1 problem");
            await Assertions.Expect(level2.Locator(".block-list-problems > span")).ToHaveTextAsync("1 problem in these blocks");
            await Assertions.Expect(level2.Locator(".zauber-block-tabs .zauber-field-error-count")).ToHaveTextAsync("1");

            // Level 2 left, then level 1: each block it sits in "Contains problems" (bl-07)
            await level2.GetByRole(AriaRole.Button, new() { Name = KeepBack, Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(1);
            var level1 = page.Locator(Panels).Last;
            var faqRow = Row(level1, "Is it step-free?");
            await Assertions.Expect(faqRow).ToHaveClassAsync(new Regex(@"\bis-error\b"));
            await Assertions.Expect(Badge(faqRow)).ToHaveTextAsync("Contains problems");
            await level1.Locator(".bm-close").ClickAsync();
            await page.Locator(".rz-dialog").GetByRole(AriaRole.Button, new() { Name = "Keep changes", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);

            // The page: the row, the list and the tab, before any save
            var workspace = page.Locator(".zauber-ws");
            var sectionRow = Row(workspace, "Before you visit");
            await Assertions.Expect(Badge(sectionRow)).ToHaveTextAsync("Contains problems");
            await Assertions.Expect(workspace.Locator(".block-list-problems > span")).ToHaveTextAsync("1 problem in these blocks");
            await Assertions.Expect(workspace.Locator(".zauber-ws-tabs .zauber-field-error-count")).ToHaveTextAsync("1");

            // Open, a container lists its children, the one in error marked in words (bl-07)
            await workspace.GetByRole(AriaRole.Button, new() { Name = "Expand Before you visit", Exact = true }).ClickAsync();
            var child = workspace.Locator(".block-list-child").Filter(new() { HasText = "Is it step-free?" });
            await Assertions.Expect(child).ToHaveClassAsync(new Regex(@"\bis-error\b"));
            await Assertions.Expect(child.Locator(".block-list-child-problem")).ToHaveTextAsync("Contains problems");

            // Save refused (bl-27): the summary's path, the first row in error focused, nothing stored, no toast
            await ClickSaveAsync(page);
            var summary = page.Locator(".zauber-form-errors");
            await Assertions.Expect(summary).ToContainTextAsync("Fix 1 problem before this page can be saved");
            await Assertions.Expect(sectionRow.GetByRole(AriaRole.Button, new() { Name = "Edit Before you visit", Exact = true }))
                .ToBeFocusedAsync();
            await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast")).ToHaveCountAsync(0);
            Assert.Equal("Getting here", await samples.ValueOfAsync(nested.Link.Id, "title"));

            // The link opens the panels down to the block, its field focused and marked
            await summary.GetByRole(AriaRole.Link, new() { Name = PathToTitle, Exact = true }).ClickAsync();
            var top = await LevelAsync(page, 3);
            await Assertions.Expect(Title(top)).ToBeFocusedAsync();
            await Assertions.Expect(Title(top)).ToHaveAttributeAsync("aria-invalid", "true");
            await Assertions.Expect(top.Locator(".zauber-field-message")).ToContainTextAsync("Title is required");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }

    [Fact]
    public async Task Unopened_invalid_block_refuses_save_and_links_to_it()
    {
        var samples = new BlockListSamples(site);
        try
        {
            // The level-3 Link saved by code with its required Title empty (an import, a type made stricter since)
            var nested = await NestedAsync(samples, linkTitle: "");
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await OpenPageAsync(context, nested.Page);
            var workspace = page.Locator(".zauber-ws");

            // Nothing opened, nothing marked yet; Save is refused all the same (R4.18)
            await Assertions.Expect(workspace.Locator(".block-list-problems")).ToHaveCountAsync(0);
            await ClickSaveAsync(page);
            var summary = page.Locator(".zauber-form-errors");
            await Assertions.Expect(summary).ToContainTextAsync("Fix 1 problem before this page can be saved");
            var link = summary.GetByRole(AriaRole.Link, new() { Name = PathToTitle, Exact = true });
            await Assertions.Expect(link).ToBeVisibleAsync();
            await Assertions.Expect(summary).ToContainTextAsync("Getting here › Title: Title is required");
            await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast")).ToHaveCountAsync(0);

            // R4.6's marks show for it: the row it sits in, the list, the tab; that row's Edit has the focus (bl-27)
            var sectionRow = Row(workspace, "Before you visit");
            await Assertions.Expect(sectionRow).ToHaveClassAsync(new Regex(@"\bis-error\b"));
            await Assertions.Expect(Badge(sectionRow)).ToHaveTextAsync("Contains problems");
            await Assertions.Expect(workspace.Locator(".block-list-problems > span")).ToHaveTextAsync("1 problem in these blocks");
            await Assertions.Expect(workspace.Locator(".zauber-ws-tabs .zauber-field-error-count")).ToHaveTextAsync("1");
            var edit = sectionRow.GetByRole(AriaRole.Button, new() { Name = "Edit Before you visit", Exact = true });
            await Assertions.Expect(edit).ToBeFocusedAsync();
            var axe = await AxeReport.RunAsync(page);
            Assert.True(axe.Count == 0, "The page refused for an unopened block:\n" + Describe(axe));

            // By the keyboard (guide §14.2): Enter opens the row in error, and each level's row in error after it
            await page.Keyboard.PressAsync("Enter");
            var level1 = await LevelAsync(page, 1);
            await Assertions.Expect(Badge(Row(level1, "Is it step-free?"))).ToHaveTextAsync("Contains problems");
            await Row(level1, "Is it step-free?").GetByRole(AriaRole.Button, new() { Name = "Edit Is it step-free?", Exact = true })
                .FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            var level2 = await LevelAsync(page, 2);
            await Assertions.Expect(Badge(Row(level2, "Getting here"))).ToHaveTextAsync("1 problem");
            await Row(level2, "Getting here").GetByRole(AriaRole.Button, new() { Name = "Edit Getting here", Exact = true })
                .FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            var level3 = await LevelAsync(page, 3);

            // The field is marked as the server found it; fixed, each Done goes down, and the page saves
            await Assertions.Expect(Title(level3)).ToHaveAttributeAsync("aria-invalid", "true");
            await Assertions.Expect(level3.Locator(".zauber-field-message")).ToContainTextAsync("Title is required");
            await Title(level3).FillAsync("How to get here");
            await DoneAsync(level3);
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(2);
            await Assertions.Expect(Badge(Row(level2, "Getting here"))).ToHaveCountAsync(0);
            await DoneAsync(level2);
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(1);
            await DoneAsync(page.Locator(Panels).Last);
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);
            await Assertions.Expect(Badge(sectionRow)).ToHaveCountAsync(0);
            await Assertions.Expect(workspace.Locator(".block-list-problems")).ToHaveCountAsync(0);
            await SavePageAsync(page);
            Assert.Equal("How to get here", await samples.ValueOfAsync(nested.Link.Id, "title"));
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }

    [Fact]
    public async Task ZA1363_ZA1369_Under_min_nested_list_focuses_Add_and_stays_refused_when_reopened()
    {
        var samples = new BlockListSamples(site);
        try
        {
            var tab = await samples.ElementTypeAsync("Tab");
            var services = await samples.ElementTypeAsync("Services",
                ("children", new { Blocks = new[] { new { ElementTypeId = tab.Id } }, MinBlocks = 2 }));
            var pageType = await samples.PageTypeAsync("Services page",
                new { Blocks = new[] { new { ElementTypeId = services.Id } } });
            var firstChild = BlockListSamples.Block(tab, "Planning");
            var secondChild = BlockListSamples.Block(tab, "Delivery");
            var container = BlockListSamples.Block(services, "Our services", ("children", [firstChild, secondChild]));
            var stored = await samples.PageAsync(pageType, "Studio", [container], container, firstChild, secondChild);

            await using var context = await site.NewContextAsync(1440, 900);
            var page = await OpenPageAsync(context, stored);

            // Open container, delete 1 of 2 children so the list has 1 block ("Expand all" visible) and violates MinBlocks = 2
            var panel = await OpenAsync(page, -1, "Our services", 1);
            var deliveryRow = Row(panel, "Delivery");
            await deliveryRow.HoverAsync();
            await deliveryRow.GetByRole(AriaRole.Button, new() { Name = "Actions for Delivery", Exact = true }).ClickAsync();
            await page.Locator(".rz-context-menu").GetByText("Delete…", new() { Exact = true }).ClickAsync();
            await page.Locator(".rz-dialog").GetByRole(AriaRole.Button, new() { Name = "Delete", Exact = true }).ClickAsync();
            await Assertions.Expect(panel.Locator(".block-list-item")).ToHaveCountAsync(1);

            // Press Done: refused under-min list MUST focus Add button, NOT "Expand all" (ZA-1369)
            await DoneAsync(panel);
            await Assertions.Expect(panel.Locator(".zauber-field-message"))
                .ToContainTextAsync("This list needs at least 2 blocks. Add 1 more.");
            await Assertions.Expect(panel.Locator(".block-list-add button")).ToBeFocusedAsync();

            // Keep changes with the problem (Close all -> Keep changes), then reopen and press Done without fixing (ZA-1363)
            await panel.Locator(".bm-close").ClickAsync();
            await page.Locator(".rz-dialog").GetByRole(AriaRole.Button, new() { Name = "Keep changes", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);
            var row = Row(page.Locator(".zauber-ws"), "Our services");
            await Assertions.Expect(Badge(row)).ToHaveTextAsync("1 problem");

            panel = await OpenAsync(page, -1, "Our services", 1);
            await DoneAsync(panel);
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(1);
            await Assertions.Expect(panel.Locator(".zauber-field-message"))
                .ToContainTextAsync("This list needs at least 2 blocks. Add 1 more.");
            await Assertions.Expect(panel.Locator(".block-list-add button")).ToBeFocusedAsync();
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }
}
