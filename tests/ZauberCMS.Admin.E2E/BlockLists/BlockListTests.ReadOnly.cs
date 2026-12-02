using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.RecycleBin;

namespace ZauberCMS.Admin.E2E.BlockLists;

/// <summary>
/// A block list of a page in the recycle bin (UI redesign R4.8; guide §8.9; mock-ups blocklist/bl-00b "Read-only",
/// bl-23; RV-36, RV-305): every row open with its preview or its children, each row's one action Open, nothing to add,
/// move or delete; a block opens in a panel to read, each value as text, its footer Close only (no Published, no Done),
/// and a child link opens the child the same way; a block with settings keeps its Content | Settings views, its settings
/// as text too.
/// </summary>
public partial class BlockListTests
{
    private const string Panels = "[data-zauber-panel]";

    [Fact]
    public async Task Binned_page_blocks_open_read_only()
    {
        var samples = new BlockListSamples(site);
        try
        {
            var faq = await samples.ElementTypeAsync("Faq");
            var section = await samples.ElementTypeAsync("Section",
                ("questions", new { Blocks = new[] { new { ElementTypeId = faq.Id } } }));
            var pageType = await samples.PageTypeAsync("Binned page", new { Blocks = new[] { new { ElementTypeId = section.Id } } });
            var faqBlock = BlockListSamples.Block(faq, "Is it step-free?");
            var sectionBlock = BlockListSamples.Block(section, "Before you visit", ("questions", [faqBlock]));
            var binned = await samples.PageAsync(pageType, "Lime plaster", [sectionBlock], sectionBlock, faqBlock);
            await BinPage.BinAsync(site, binned.Id);

            await using var context = await site.NewContextAsync(1440, 900);
            var page = await BlockSettingsTests.OpenPageAsync(context, binned);
            var list = page.Locator(".block-list-editor").First;

            // The row (bl-00b "Read-only"): open, its child listed as a link, Open its one action; nothing to add or move
            var row = list.GetByRole(AriaRole.Group, new() { Name = "Before you visit", Exact = true });
            await Assertions.Expect(row.GetByRole(AriaRole.Button, new() { Name = "Open Before you visit", Exact = true })).ToBeVisibleAsync();
            await Assertions.Expect(row.GetByRole(AriaRole.Button, new() { Name = "Edit Before you visit", Exact = true })).ToHaveCountAsync(0);
            await Assertions.Expect(row.GetByRole(AriaRole.Button, new() { Name = "Actions for Before you visit", Exact = true })).ToHaveCountAsync(0);
            await Assertions.Expect(list.Locator(".block-list-add")).ToHaveCountAsync(0);
            await Assertions.Expect(list.Locator(".block-drop-zone")).ToHaveCountAsync(0);
            var child = row.Locator(".block-list-child").Filter(new() { HasText = "Is it step-free?" });
            await Assertions.Expect(child).ToBeVisibleAsync();

            // Open: the block to read, each value as text, Close only (bl-23's footer)
            await row.GetByRole(AriaRole.Button, new() { Name = "Open Before you visit", Exact = true }).ClickAsync();
            var level1 = await BlockSettingsTests.LevelAsync(page);
            await AssertReadOnlyAsync(level1, "Title", "Before you visit");
            var nestedRow = level1.GetByRole(AriaRole.Group, new() { Name = "Is it step-free?", Exact = true });
            await Assertions.Expect(nestedRow.GetByRole(AriaRole.Button, new() { Name = "Open Is it step-free?", Exact = true })).ToBeVisibleAsync();

            // A block in it opens read-only over it
            await nestedRow.GetByRole(AriaRole.Button, new() { Name = "Open Is it step-free?", Exact = true }).ClickAsync();
            var level2 = await BlockSettingsTests.LevelAsync(page, 2);
            await AssertReadOnlyAsync(level2, "Title", "Is it step-free?");
            var axe = await AxeReport.RunAsync(page);
            Assert.True(axe.Count == 0, "Two read-only levels:\n" + BlockSettingsTests.Describe(axe));
            await CloseAsync(level2);
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(1);
            await CloseAsync(level1);
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);

            // The child link opens its container and the child over it, both read-only (R4.14)
            await child.ClickAsync();
            level2 = await BlockSettingsTests.LevelAsync(page, 2);
            await AssertReadOnlyAsync(level2, "Title", "Is it step-free?");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }

    [Theory]
    [InlineData(1440, false)]
    [InlineData(1440, true)]
    [InlineData(390, false)]
    public async Task Binned_block_settings_open_read_only(int width, bool dark)
    {
        var samples = new BlockListSamples(site);
        try
        {
            var gallery = await samples.ElementTypeAsync("Image gallery");
            var look = await samples.SettingsTypeAsync("Section settings");
            var pageType = await samples.PageTypeAsync("Binned studio",
                new { Blocks = new[] { new { ElementTypeId = gallery.Id, SettingsElementTypeId = (Guid?)look.Id } } });
            var block = BlockListSamples.Block(gallery, "Lime in practice");
            var settings = BlockListSamples.SettingsRow(look, "lime-in-practice");
            var binned = await samples.PageWithSettingsAsync(pageType, "Lime plaster, explained", [(block, settings)], block, settings);
            await BinPage.BinAsync(site, binned.Id);

            await using var context = await site.NewContextAsync(width, width < 769 ? 844 : 900, dark: dark);
            var page = await BlockSettingsTests.OpenPageAsync(context, binned);
            var row = page.Locator(".block-list-editor").First.GetByRole(AriaRole.Group, new() { Name = "Lime in practice", Exact = true });
            // Read-only, the row's one action is Open: Settings is the panel's view, not the row's (bl-00b)
            await Assertions.Expect(row.GetByRole(AriaRole.Button, new() { Name = "Settings for Lime in practice", Exact = true })).ToHaveCountAsync(0);
            await row.GetByRole(AriaRole.Button, new() { Name = "Open Lime in practice", Exact = true }).ClickAsync();
            var panel = await BlockSettingsTests.LevelAsync(page);

            // The views stay (bl-23), Content first; Settings shows each value as text, the footer Close only
            var views = panel.GetByRole(AriaRole.Radiogroup, new() { Name = "Block view", Exact = true });
            await Assertions.Expect(BlockSettingsTests.Radio(views, "Content")).ToHaveAttributeAsync("aria-checked", "true");
            await AssertReadOnlyAsync(panel, "Title", "Lime in practice");
            await BlockSettingsTests.Radio(views, "Settings").ClickAsync();
            await Assertions.Expect(BlockSettingsTests.Radio(views, "Settings")).ToHaveAttributeAsync("aria-checked", "true");
            await AssertReadOnlyAsync(panel, "Anchor", "lime-in-practice");
            await page.WaitForFunctionAsync("() => !document.querySelector('.zauber-panel-sheet')?.getAnimations?.().some(a => a.playState === 'running')");
            var axe = await AxeReport.RunAsync(page);
            Assert.True(axe.Count == 0, "The read-only Settings view:\n" + BlockSettingsTests.Describe(axe));

            // Closed: nothing kept, the bin's page as it was
            await CloseAsync(panel);
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);
            Assert.Equal("lime-in-practice", await samples.ValueOfAsync(settings.Id, "anchor"));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }

    [Fact]
    public async Task Binned_mobile_child_links_meet_44px_touch_target_and_space_does_not_scroll()
    {
        var samples = new BlockListSamples(site);
        try
        {
            var faq = await samples.ElementTypeAsync("Faq");
            var section = await samples.ElementTypeAsync("Section",
                ("questions", new { Blocks = new[] { new { ElementTypeId = faq.Id } } }));
            var pageType = await samples.PageTypeAsync("Binned mobile page", new { Blocks = new[] { new { ElementTypeId = section.Id } } });
            var q1 = BlockListSamples.Block(faq, "Is it step-free?");
            var q2 = BlockListSamples.Block(faq, "Is parking nearby?");
            var q3 = BlockListSamples.Block(faq, "Are dogs welcome?");
            var q4 = BlockListSamples.Block(faq, "When are you open?");
            var q5 = BlockListSamples.Block(faq, "How do we book?");
            var q6 = BlockListSamples.Block(faq, "Do you offer tours?");
            var sectionBlock = BlockListSamples.Block(section, "Before you visit", ("questions", [q1, q2, q3, q4, q5, q6]));
            var binned = await samples.PageAsync(pageType, "Binned mobile", [sectionBlock], sectionBlock, q1, q2, q3, q4, q5, q6);
            await BinPage.BinAsync(site, binned.Id);

            // ZA-1375: at 390x844, nested child links (.block-list-child) must be at least 44px tall
            await using var context = await site.NewContextAsync(390, 844);
            var page = await BlockSettingsTests.OpenPageAsync(context, binned);
            var list = page.Locator(".block-list-editor").First;
            var child = list.Locator(".block-list-child").First;
            await Assertions.Expect(child).ToBeVisibleAsync();
            var box = (await child.BoundingBoxAsync())!;
            Assert.True(box.Height >= 44, $"Expected .block-list-child height >= 44px at 390x844, got {box.Height:F1}px");

            // ZA-1383: pressing Space on read-only Open or child <a role="button"> opens the panel without scrolling #main
            var open = list.GetByRole(AriaRole.Button, new() { Name = "Open Before you visit", Exact = true });
            await open.FocusAsync();
            var scrollBeforeOpen = await page.EvaluateAsync<double>("() => document.getElementById('main')?.scrollTop ?? 0");
            await page.Keyboard.PressAsync("Space");
            var level1 = await BlockSettingsTests.LevelAsync(page);
            var scrollAfterOpen = await page.EvaluateAsync<double>("() => document.getElementById('main')?.scrollTop ?? 0");
            Assert.Equal(scrollBeforeOpen, scrollAfterOpen);
            await CloseAsync(level1);
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);

            await child.FocusAsync();
            var scrollBeforeChild = await page.EvaluateAsync<double>("() => document.getElementById('main')?.scrollTop ?? 0");
            await page.Keyboard.PressAsync("Space");
            var level2 = await BlockSettingsTests.LevelAsync(page, 2);
            var scrollAfterChild = await page.EvaluateAsync<double>("() => document.getElementById('main')?.scrollTop ?? 0");
            Assert.Equal(scrollBeforeChild, scrollAfterChild);
            await CloseAsync(level2);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }

    // A field of a read-only panel: its value as text in a read-only box (guide §6.2, .zauber-ro), and the footer Close
    // only, with no Published switch and no Done
    private static async Task AssertReadOnlyAsync(ILocator panel, string field, string value)
    {
        var footer = panel.Locator(".zauber-footer-actions");
        await Assertions.Expect(footer.GetByRole(AriaRole.Button)).ToHaveTextAsync(["Close"]);
        await Assertions.Expect(footer.GetByRole(AriaRole.Switch)).ToHaveCountAsync(0);
        var box = panel.GetByRole(AriaRole.Textbox, new() { Name = field, Exact = true });
        await Assertions.Expect(box).ToHaveValueAsync(value);
        await Assertions.Expect(box).ToHaveAttributeAsync("readonly", "");
        await Assertions.Expect(box).ToHaveClassAsync(new System.Text.RegularExpressions.Regex(@"\bzauber-ro\b"));
    }

    private static Task CloseAsync(ILocator panel) =>
        panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Close", Exact = true }).ClickAsync();
}
