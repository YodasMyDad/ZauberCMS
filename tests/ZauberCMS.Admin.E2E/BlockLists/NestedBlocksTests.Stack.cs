using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Core.Content.Models;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Admin.E2E.BlockLists;

/// <summary>
/// The block panel stack (UI redesign R4.4, R4.12, R4.14; guide §8.6; mock-ups blocklist/bl-03, bl-04, bl-13, bl-16,
/// bl-27, bl-28): a panel a level, its breadcrumb the page and the panels under it, its level's chip, Back from level 2;
/// Done (primary), Cancel and Published in the footer; Back, a peek, a crumb and Close all's Keep commit a level, with its
/// problems marked; Close all asks Stay, Discard changes or Keep changes; a summary link or a child link opens the
/// panels down to a block. A page "Visiting" holds a Section ("Before you visit"), with an FAQ ("Is it step-free?")
/// whose Link ("Getting here") must have a title.
/// </summary>
public partial class NestedBlocksTests
{
    private const string Panels = "[data-zauber-panel]";
    private const string KeepBack = "Back to the level above, keeping changes";

    private sealed record Nested(ContentItem Page, ContentItem Section, ContentItem Faq, ContentItem Link, string PageName,
        string SectionType);

    private static async Task<Nested> NestedAsync(BlockListSamples samples, string linkTitle = "Getting here")
    {
        var link = await samples.RequiredTitleTypeAsync("Link");
        var faq = await samples.ElementTypeAsync("Faq", ("links", new { Blocks = new[] { new { ElementTypeId = link.Id } } }));
        var section = await samples.ElementTypeAsync("Section",
            ("questions", new { Blocks = new[] { new { ElementTypeId = faq.Id } } }));
        var pageType = await samples.PageTypeAsync("Nested page", new { Blocks = new[] { new { ElementTypeId = section.Id } } });
        var linkBlock = BlockListSamples.Block(link, "Getting here");
        // Its Title as code saved it (R4.18: a required value left empty is found when the page is saved)
        linkBlock.PropertyData.Single(p => p.Alias == "title").Value = linkTitle;
        var faqBlock = BlockListSamples.Block(faq, "Is it step-free?", ("links", [linkBlock]));
        var sectionBlock = BlockListSamples.Block(section, "Before you visit", ("questions", [faqBlock]));
        var page = await samples.PageAsync(pageType, "Visiting", [sectionBlock], sectionBlock, faqBlock, linkBlock);
        return new Nested(page, sectionBlock, faqBlock, linkBlock, page.Name!, section.Name!);
    }

    private static async Task<IPage> OpenPageAsync(IBrowserContext context, ContentItem stored)
    {
        var page = await context.NewPageAsync();
        // A page left with unsaved changes asks before it unloads: leave
        page.Dialog += (_, dialog) => _ = dialog.AcceptAsync();
        await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{stored.Id}");
        await AdminPage.WaitForLoadedAsync(page);
        return page;
    }

    // The block's Edit in the page's list (panel -1) or in a panel's lists, and its panel open over the others
    private static async Task<ILocator> OpenAsync(IPage page, int panel, string label, int level)
    {
        var scope = panel < 0 ? page.Locator(".zauber-ws") : page.Locator(Panels).Nth(panel);
        await scope.GetByRole(AriaRole.Button, new() { Name = $"Edit {label}", Exact = true }).ClickAsync();
        return await LevelAsync(page, level);
    }

    private static async Task<ILocator> LevelAsync(IPage page, int level)
    {
        await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(level);
        var top = page.Locator(Panels).Nth(level - 1);
        await top.Locator("[data-zauber-property]").First.WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
        return top;
    }

    private static ILocator Title(ILocator panel) => panel.GetByRole(AriaRole.Textbox, new() { Name = "Title", Exact = true });

    private static Task DoneAsync(ILocator panel) =>
        panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Done", Exact = true }).ClickAsync();

    private static async Task SavePageAsync(IPage page)
    {
        await page.Locator(".zauber-ws > .zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true })
            .ClickAsync();
        await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast.ok")).ToHaveCountAsync(1);
        await AdminPage.AssertNoErrorAsync(page);
    }

    [Fact]
    public async Task Edit_three_levels_deep_save_and_reload()
    {
        var samples = new BlockListSamples(site);
        try
        {
            var nested = await NestedAsync(samples);
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await OpenPageAsync(context, nested.Page);

            // Level 1 (bl-03): the page then itself in the breadcrumb, the chip, where it is, no Back and no name box
            var level1 = await OpenAsync(page, -1, "Before you visit", 1);
            await Assertions.Expect(level1.Locator(".zauber-panel-crumb")).ToHaveTextAsync([nested.PageName]);
            await Assertions.Expect(level1.Locator(".zauber-panel-crumb-current")).ToHaveTextAsync("Before you visit");
            await Assertions.Expect(level1.Locator(".zauber-panel-level")).ToHaveTextAsync("Level 1");
            await Assertions.Expect(level1.Locator(".zauber-panel-level")).ToHaveAttributeAsync("title", "Nesting depth (max 20)");
            await Assertions.Expect(level1.Locator(".zauber-panel-level-dot.is-on")).ToHaveCountAsync(1);
            await Assertions.Expect(level1.Locator(".zauber-panel-subtitle"))
                .ToHaveTextAsync($"{nested.SectionType} · block 1 of 1 in Blocks");
            await Assertions.Expect(level1.GetByRole(AriaRole.Button, new() { Name = KeepBack })).ToHaveCountAsync(0);
            await Assertions.Expect(level1.Locator("input.zauber-name-field")).ToHaveCountAsync(0);
            await Assertions.Expect(level1.Locator(".bm-close")).ToHaveAttributeAsync("aria-label", "Close all panels");
            await Assertions.Expect(level1.Locator(".zauber-block-kept")).ToContainTextAsync("Kept until you save the page");
            await Title(level1).FillAsync("Before you come");

            // Level 2 (bl-04) and 3: Back, the chip, the panels under it in the breadcrumb
            var level2 = await OpenAsync(page, 0, "Is it step-free?", 2);
            await Assertions.Expect(level2.Locator(".zauber-panel-crumb")).ToHaveTextAsync([nested.PageName, "Before you visit"]);
            await Assertions.Expect(level2.Locator(".zauber-panel-level")).ToHaveTextAsync("Level 2");
            await Assertions.Expect(level2.GetByRole(AriaRole.Button, new() { Name = KeepBack, Exact = true })).ToBeVisibleAsync();
            await Title(level2).FillAsync("Step free?");
            var level3 = await OpenAsync(page, 1, "Getting here", 3);
            await Assertions.Expect(level3.Locator(".zauber-panel-crumb"))
                .ToHaveTextAsync([nested.PageName, "Before you visit", "Is it step-free?"]);
            await Title(level3).FillAsync("How to get here");

            // Done each level, the top first, then the page's Save
            await DoneAsync(level3);
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(2);
            await DoneAsync(level2);
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(1);
            await DoneAsync(level1);
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);
            await SavePageAsync(page);

            // Stored, and shown again after a reload
            Assert.Equal("Before you come", await samples.ValueOfAsync(nested.Section.Id, "title"));
            Assert.Equal("Step free?", await samples.ValueOfAsync(nested.Faq.Id, "title"));
            Assert.Equal("How to get here", await samples.ValueOfAsync(nested.Link.Id, "title"));
            await page.ReloadAsync();
            await AdminPage.WaitForLoadedAsync(page);
            level1 = await OpenAsync(page, -1, "Before you visit", 1);
            await Assertions.Expect(Title(level1)).ToHaveValueAsync("Before you come");
            level2 = await OpenAsync(page, 0, "Is it step-free?", 2);
            level3 = await OpenAsync(page, 1, "Getting here", 3);
            await Assertions.Expect(Title(level3)).ToHaveValueAsync("How to get here");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }

    [Fact]
    public async Task Cancel_at_level_2_rolls_back_level_3()
    {
        var samples = new BlockListSamples(site);
        try
        {
            var nested = await NestedAsync(samples);
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await OpenPageAsync(context, nested.Page);
            var level1 = await OpenAsync(page, -1, "Before you visit", 1);
            await Title(level1).FillAsync("Kept at level 1");
            var level2 = await OpenAsync(page, 0, "Is it step-free?", 2);
            await Title(level2).FillAsync("Dropped at level 2");
            var level3 = await OpenAsync(page, 1, "Getting here", 3);
            await Title(level3).FillAsync("Dropped at level 3");
            await DoneAsync(level3);
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(2);

            // Cancel at level 2 asks first (it has changes, level 3's with them), then drops both
            await level2.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Cancel", Exact = true }).ClickAsync();
            var confirm = page.Locator(".rz-dialog");
            await Assertions.Expect(confirm.GetByRole(AriaRole.Heading)).ToHaveTextAsync("Discard unsaved changes?");
            await confirm.GetByRole(AriaRole.Button, new() { Name = "Discard", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(1);
            await Assertions.Expect(level1.GetByRole(AriaRole.Button, new() { Name = "Edit Is it step-free?", Exact = true })).ToBeFocusedAsync();

            await DoneAsync(level1);
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);
            await SavePageAsync(page);
            Assert.Equal("Kept at level 1", await samples.ValueOfAsync(nested.Section.Id, "title"));
            Assert.Equal("Is it step-free?", await samples.ValueOfAsync(nested.Faq.Id, "title"));
            Assert.Equal("Getting here", await samples.ValueOfAsync(nested.Link.Id, "title"));
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }

    [Fact]
    public async Task Close_all_keep_commits_every_level()
    {
        var samples = new BlockListSamples(site);
        try
        {
            var nested = await NestedAsync(samples);
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await OpenPageAsync(context, nested.Page);
            var level1 = await OpenAsync(page, -1, "Before you visit", 1);
            await Title(level1).FillAsync("Kept 1");
            var level2 = await OpenAsync(page, 0, "Is it step-free?", 2);
            await Title(level2).FillAsync("Kept 2");

            // A new block at level 3 (the list allows one type: no catalogue), its title typed
            await level2.Locator(".block-list-add .rz-button").ClickAsync();
            var level3 = await LevelAsync(page, 3);
            await Assertions.Expect(level3.Locator(".bm-title")).ToHaveTextAsync(new System.Text.RegularExpressions.Regex("^Add Link "));
            await Assertions.Expect(Title(level3)).ToBeFocusedAsync();
            await page.Keyboard.TypeAsync("Kept 3");

            // × (bl-16): "Close all block panels?", Stay focused; Escape is Stay
            var close = level3.Locator(".bm-close");
            await close.ClickAsync();
            var confirm = page.Locator(".rz-dialog");
            await Assertions.Expect(confirm.GetByRole(AriaRole.Heading)).ToHaveTextAsync("Close all block panels?");
            await Assertions.Expect(confirm).ToContainTextAsync("The open blocks have unsaved changes. Keep them to save with the page, or discard them.");
            var buttons = confirm.Locator(".zauber-dlg-btns .rz-button");
            await Assertions.Expect(buttons).ToHaveTextAsync(["Stay", "Discard changes", "Keep changes"]);
            await Assertions.Expect(buttons.Nth(0)).ToBeFocusedAsync();
            await Assertions.Expect(buttons.Nth(1)).ToHaveClassAsync(new System.Text.RegularExpressions.Regex(@"\brz-danger\b"));
            var axe = await AxeReport.RunAsync(page);
            Assert.True(axe.Count == 0, "Close all's question:\n" + string.Join("\n", axe.Select(v => $"{v.Rule}: {v.Help}")));

            // Tab and Shift+Tab stay trapped inside the dialog (Shift+Tab from Stay wraps to Keep changes,
            // Tab from Keep changes wraps to Stay, ZA-1367)
            await page.Keyboard.PressAsync("Shift+Tab");
            await Assertions.Expect(buttons.Nth(2)).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(buttons.Nth(0)).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(buttons.Nth(1)).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(buttons.Nth(2)).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(buttons.Nth(0)).ToBeFocusedAsync();

            // Escape closes as Stay and returns focus to the panel's close button (ZA-1367)
            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(confirm).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(3);
            await Assertions.Expect(close).ToBeFocusedAsync();

            // Keep changes: every level is kept, the top first, and the page holds them all, unsaved
            await close.ClickAsync();
            await confirm.GetByRole(AriaRole.Button, new() { Name = "Keep changes", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator(".zauber-unsaved-status")).ToHaveCountAsync(1);
            await SavePageAsync(page);

            Assert.Equal("Kept 1", await samples.ValueOfAsync(nested.Section.Id, "title"));
            Assert.Equal("Kept 2", await samples.ValueOfAsync(nested.Faq.Id, "title"));
            var links = await samples.BlockIdsAsync(nested.Faq.Id, "links");
            Assert.Equal(2, links.Count);
            Assert.Equal(nested.Link.Id, links[0]);
            Assert.Equal("Kept 3", await samples.ValueOfAsync(links[1], "title"));
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }

    [Fact]
    public async Task Close_all_discard_rolls_back()
    {
        var samples = new BlockListSamples(site);
        try
        {
            var nested = await NestedAsync(samples);
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await OpenPageAsync(context, nested.Page);
            var level1 = await OpenAsync(page, -1, "Before you visit", 1);
            await Title(level1).FillAsync("Dropped 1");
            var level2 = await OpenAsync(page, 0, "Is it step-free?", 2);
            await Title(level2).FillAsync("Dropped 2");

            await level2.Locator(".bm-close").ClickAsync();
            await page.Locator(".rz-dialog").GetByRole(AriaRole.Button, new() { Name = "Discard changes", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator(".zauber-unsaved-status")).ToHaveCountAsync(0);

            // Nothing left to save: the blocks are as stored, and a level-1 panel with no changes closes without asking
            level1 = await OpenAsync(page, -1, "Before you visit", 1);
            await Assertions.Expect(Title(level1)).ToHaveValueAsync("Before you visit");
            await level1.Locator(".bm-close").ClickAsync();
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator(".rz-dialog")).ToHaveCountAsync(0);
            Assert.Equal("Before you visit", await samples.ValueOfAsync(nested.Section.Id, "title"));
            Assert.Equal("Is it step-free?", await samples.ValueOfAsync(nested.Faq.Id, "title"));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }

    [Fact]
    public async Task Back_with_errors_then_page_save_refused_with_path()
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

            // Its required Title emptied, Back keeps the level all the same (bl-28): the row says "1 problem" and has the
            // focus; Done on level 2 is not stopped by it
            await Title(level3).FillAsync("");
            await level3.GetByRole(AriaRole.Button, new() { Name = KeepBack, Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(2);
            var row = level2.GetByRole(AriaRole.Group, new() { Name = "Getting here", Exact = true });
            await Assertions.Expect(row).ToHaveClassAsync(new System.Text.RegularExpressions.Regex(@"\bis-error\b"));
            await Assertions.Expect(row.Locator(".block-list-item-error span")).ToHaveTextAsync("1 problem");
            await Assertions.Expect(row.GetByRole(AriaRole.Button, new() { Name = "Edit Getting here", Exact = true })).ToBeFocusedAsync();
            await DoneAsync(level2);
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(1);
            await DoneAsync(page.Locator(Panels).Last);
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);

            // The page's Save is refused (bl-27): the problem as the path to its field, no toast, nothing stored
            await page.Locator(".zauber-ws > .zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true })
                .ClickAsync();
            var summary = page.Locator(".zauber-form-errors");
            await Assertions.Expect(summary).ToContainTextAsync("Fix 1 problem before this page can be saved");
            var link = summary.GetByRole(AriaRole.Link, new() { Name = "Blocks › Before you visit › Is it step-free? › Getting here › Title", Exact = true });
            await Assertions.Expect(link).ToBeVisibleAsync();
            await Assertions.Expect(summary).ToContainTextAsync("Getting here › Title: Title is required");
            await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast")).ToHaveCountAsync(0);
            Assert.Equal("Getting here", await samples.ValueOfAsync(nested.Link.Id, "title"));

            // The link opens the panels down to the block, its field focused (R4.14)
            await link.ClickAsync();
            var top = await LevelAsync(page, 3);
            await Assertions.Expect(top.Locator(".bm-title")).ToHaveTextAsync("Getting here");
            await Assertions.Expect(Title(top)).ToBeFocusedAsync();
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }

    [Fact]
    public async Task Child_link_opens_level_2_directly()
    {
        var samples = new BlockListSamples(site);
        try
        {
            var nested = await NestedAsync(samples);
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await OpenPageAsync(context, nested.Page);

            // The open container's child is a link (bl-01): its label and type, opening its panel over its parent's
            await page.Locator(".zauber-ws").GetByRole(AriaRole.Button, new() { Name = "Expand Before you visit", Exact = true }).ClickAsync();
            var child = page.Locator(".zauber-ws .block-list-child").Filter(new() { HasText = "Is it step-free?" });
            await Assertions.Expect(child).ToBeVisibleAsync();
            await child.ClickAsync();
            var top = await LevelAsync(page, 2);
            await Assertions.Expect(page.Locator(Panels).Nth(0).Locator(".bm-title")).ToHaveTextAsync("Before you visit");
            await Assertions.Expect(top.Locator(".bm-title")).ToHaveTextAsync("Is it step-free?");
            await Assertions.Expect(top.Locator(".zauber-panel-crumb")).ToHaveTextAsync([nested.PageName, "Before you visit"]);
            await Assertions.Expect(Title(top)).ToBeFocusedAsync();

            // Back: the focus is on the child's row in its parent's panel
            await top.GetByRole(AriaRole.Button, new() { Name = KeepBack, Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(1);
            await Assertions.Expect(page.Locator(Panels).Last.GetByRole(AriaRole.Button, new() { Name = "Edit Is it step-free?", Exact = true }))
                .ToBeFocusedAsync();
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }
}
