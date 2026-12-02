using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ContentItem = ZauberCMS.Core.Content.Models.Content;
using ContentType = ZauberCMS.Core.Content.Models.ContentType;

namespace ZauberCMS.Admin.E2E.BlockLists;

/// <summary>
/// Block copy and paste (UI redesign R4.9; mock-ups blocklist/bl-01x, bl-02x, bl-06, bl-09x; RV-465–RV-469): Copy to
/// clipboard in a row's ⋮ menu keeps the block and every block inside it in the user's clipboard (the browser's local
/// storage); on another page Paste beside Add block opens the catalogue on its Clipboard tab, and the copy's Paste adds
/// it with new ids, saved with the page. A paste the list's rules refuse says why and changes nothing. The tests make
/// their own types and pages under Legal.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class BlockClipboardTests(AdminSite site)
{
    private const string Panels = "[data-zauber-panel]";

    private sealed record Sample(ContentItem Source, ContentItem Target, ContentItem Faq, ContentItem[] Questions,
        ContentType FaqType, ContentType QuestionType);

    // Two pages of one type whose list allows FAQ sections and quotes: the first holds an FAQ section with two
    // questions in its own list; the second is empty
    private static async Task<Sample> SampleAsync(BlockListSamples samples)
    {
        var question = await samples.ElementTypeAsync("Question");
        var quote = await samples.ElementTypeAsync("Quote");
        var faqType = await samples.ElementTypeAsync("Faq section",
            ("children", new { Blocks = new[] { new { ElementTypeId = question.Id } } }));
        var pageType = await samples.PageTypeAsync("Clipboard page",
            new { Blocks = new[] { new { ElementTypeId = faqType.Id }, new { ElementTypeId = quote.Id } } });
        var first = BlockListSamples.Block(question, "Is the studio step-free?");
        var second = BlockListSamples.Block(question, "Is there parking nearby?");
        var faq = BlockListSamples.Block(faqType, "Before you visit", ("children", [first, second]));
        var source = await samples.PageAsync(pageType, "Visiting the studio", [faq], faq, first, second);
        var target = await samples.PageAsync(pageType, "Careers", []);
        return new Sample(source, target, faq, [first, second], faqType, question);
    }

    [Fact]
    public async Task Copy_nested_block_paste_into_other_page()
    {
        var samples = new BlockListSamples(site);
        try
        {
            var sample = await SampleAsync(samples);
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();

            // Copy to clipboard in the row's ⋮ menu (bl-01x): after Edit, before Delete
            await OpenAsync(page, sample.Source.Id);
            await CopyAsync(page, "Before you visit");

            // On the other page, the empty list has Paste beside Add block (bl-09x); it opens the catalogue on its
            // Clipboard tab (bl-06), the copy's Paste focused
            await OpenAsync(page, sample.Target.Id);
            var list = page.Locator(".block-list-editor").First;
            await list.Locator(".block-list-add").GetByRole(AriaRole.Button, new() { Name = "Paste", Exact = true }).ClickAsync();
            var panel = page.Locator(Panels).Last;
            await Assertions.Expect(panel.GetByRole(AriaRole.Tab, new() { Name = "Clipboard", Exact = true }))
                .ToHaveAttributeAsync("aria-selected", "true");
            var entry = panel.Locator(".zauber-clipboard-entry");
            await Assertions.Expect(entry).ToHaveCountAsync(1);
            await Assertions.Expect(entry.Locator(".zauber-clipboard-meta"))
                .ToHaveTextAsync($"{sample.FaqType.Name} · from {sample.Source.Name}");
            var paste = panel.GetByRole(AriaRole.Button, new() { Name = "Paste Before you visit", Exact = true });
            await Assertions.Expect(paste).ToBeFocusedAsync();
            await paste.ClickAsync();

            // The copy is in the list, its row's Edit focused, nothing opened
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);
            var row = list.Locator(".block-list-item", new() { HasText = "Before you visit" });
            await Assertions.Expect(row).ToHaveCountAsync(1);
            await Assertions.Expect(row.GetByRole(AriaRole.Button, new() { Name = "Edit Before you visit" })).ToBeFocusedAsync();

            // Saved with the page: new blocks, the questions inside it new too, their values copied
            await SavePageAsync(page);
            var pasted = Assert.Single(await samples.BlockIdsAsync(sample.Target.Id, "blocks"));
            Assert.NotEqual(sample.Faq.Id, pasted);
            var children = await samples.BlockIdsAsync(pasted, "children");
            Assert.Equal(2, children.Count);
            Assert.DoesNotContain(children, id => sample.Questions.Any(q => q.Id == id));
            Assert.Equal("Is the studio step-free?", await samples.ValueOfAsync(children[0], "title"));
            Assert.Equal("Is there parking nearby?", await samples.ValueOfAsync(children[1], "title"));

            // The page it was copied from keeps its own
            Assert.Equal([sample.Faq.Id], await samples.BlockIdsAsync(sample.Source.Id, "blocks"));
            Assert.Equal(sample.Questions.Select(q => q.Id), await samples.BlockIdsAsync(sample.Faq.Id, "children"));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }

    [Fact]
    public async Task Paste_refused_by_a_list_inside_says_why_and_changes_nothing()
    {
        var samples = new BlockListSamples(site);
        try
        {
            var sample = await SampleAsync(samples);
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, sample.Source.Id);
            await CopyAsync(page, "Before you visit");

            // The FAQ section's own list now holds at most one question: its two would break it
            await samples.SetListSettingsAsync(sample.FaqType, "children",
                new { Blocks = new[] { new { ElementTypeId = sample.QuestionType.Id } }, MaxBlocks = 1 });

            await OpenAsync(page, sample.Target.Id);
            var list = page.Locator(".block-list-editor").First;
            await list.Locator(".block-list-add").GetByRole(AriaRole.Button, new() { Name = "Paste", Exact = true }).ClickAsync();
            await page.Locator(Panels).Last.GetByRole(AriaRole.Button, new() { Name = "Paste Before you visit", Exact = true })
                .ClickAsync();

            // An error toast with the save's own words; the list is as it was
            var toast = page.Locator(".zauber-toasts > .zauber-toast.err");
            await Assertions.Expect(toast).ToContainTextAsync("'Before you visit' not pasted");
            await Assertions.Expect(toast).ToContainTextAsync("Before you visit › Children: This list holds at most 1 block. Remove 1.");
            await Assertions.Expect(list.Locator(".block-list-item")).ToHaveCountAsync(0);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }

    [Fact]
    public async Task Keyboard_copies_by_the_row_menu_and_pastes_from_the_catalogue()
    {
        var samples = new BlockListSamples(site);
        try
        {
            var sample = await SampleAsync(samples);
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, sample.Source.Id);

            // The ⋮ by the keyboard: Enter opens the menu, ↓ to Copy to clipboard, Enter copies; the focus back on the ⋮
            var list = page.Locator(".block-list-editor").First;
            var more = list.GetByRole(AriaRole.Button, new() { Name = "Actions for Before you visit" });
            await more.FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            var menu = page.Locator(".rz-context-menu .zauber-action-menu");
            await Assertions.Expect(menu.Locator(".rz-navigation-item-text"))
                .ToHaveTextAsync(["Edit", "Copy to clipboard", "Delete…"]);
            await WaitForMenuAsync(page);
            // The menu has the focus, on its first item; the arrows move it (Radzen's aria-activedescendant)
            await page.WaitForFunctionAsync(ActiveItem + " != null");
            for (var i = 0; i < 3 && !await page.EvaluateAsync<bool>(ActiveItemIs, "Copy to clipboard"); i++)
            {
                var before = await page.EvaluateAsync<string?>(ActiveItem);
                await page.Keyboard.PressAsync("ArrowDown");
                await page.WaitForFunctionAsync($"before => ({ActiveItem}) !== before", before);
            }

            Assert.True(await page.EvaluateAsync<bool>(ActiveItemIs, "Copy to clipboard"));
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast.ok")).ToContainTextAsync("'Before you visit' copied");
            await Assertions.Expect(more).ToBeFocusedAsync();

            // On the other page: Add block, one Tab to Paste, Enter opens the Clipboard tab on the copy's Paste, Enter
            // pastes; the focus on the new row
            await OpenAsync(page, sample.Target.Id);
            var target = page.Locator(".block-list-editor").First;
            await target.Locator(".block-list-add").GetByRole(AriaRole.Button, new() { NameRegex = new("^Add") }).FocusAsync();
            await page.Keyboard.PressAsync("Tab");
            var pasteButton = target.Locator(".block-list-add").GetByRole(AriaRole.Button, new() { Name = "Paste", Exact = true });
            await Assertions.Expect(pasteButton).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Enter");
            var paste = page.Locator(Panels).Last.GetByRole(AriaRole.Button, new() { Name = "Paste Before you visit", Exact = true });
            await Assertions.Expect(paste).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);
            await Assertions.Expect(target.GetByRole(AriaRole.Button, new() { Name = "Edit Before you visit" })).ToBeFocusedAsync();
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
    public async Task Axe_finds_nothing_on_the_row_menu_the_clipboard_tab_and_paste(int width, bool dark)
    {
        var samples = new BlockListSamples(site);
        try
        {
            var sample = await SampleAsync(samples);
            await using var context = await site.NewContextAsync(width, width < 769 ? 844 : 900, dark: dark);
            var page = await context.NewPageAsync();
            await OpenAsync(page, sample.Source.Id);

            // The row's ⋮ open with Copy to clipboard (bl-01x)
            var list = page.Locator(".block-list-editor").First;
            await list.GetByRole(AriaRole.Button, new() { Name = "Actions for Before you visit" }).ClickAsync();
            await WaitForMenuAsync(page);
            var menu = await AxeReport.RunAsync(page);
            Assert.True(menu.Count == 0, "The row menu:\n" + Describe(menu));
            await page.Locator(".rz-context-menu .zauber-action-menu .rz-navigation-item", new() { HasText = "Copy to clipboard" })
                .ClickAsync();
            await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast.ok")).ToHaveCountAsync(1);

            // The empty list's Paste (bl-09x), then the catalogue's Create new tab (bl-02x) and its Clipboard tab (bl-06)
            await OpenAsync(page, sample.Target.Id);
            var target = page.Locator(".block-list-editor").First;
            var pasteButton = target.Locator(".block-list-add").GetByRole(AriaRole.Button, new() { Name = "Paste", Exact = true });
            await pasteButton.WaitForAsync();
            var empty = await AxeReport.RunAsync(page);
            Assert.True(empty.Count == 0, "The list with Paste:\n" + Describe(empty));

            await pasteButton.ClickAsync();
            var panel = page.Locator(Panels).Last;
            await panel.Locator(".zauber-clipboard-entry").WaitForAsync();
            var clipboard = await AxeReport.RunAsync(page);
            Assert.True(clipboard.Count == 0, "The Clipboard tab:\n" + Describe(clipboard));

            await panel.GetByRole(AriaRole.Tab, new() { Name = "Create new", Exact = true }).ClickAsync();
            await panel.Locator(".zauber-catalogue-card").First.WaitForAsync();
            var create = await AxeReport.RunAsync(page);
            Assert.True(create.Count == 0, "The Create new tab:\n" + Describe(create));
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }

    private static async Task OpenAsync(IPage page, Guid pageId)
    {
        await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{pageId}");
        await AdminPage.WaitForLoadedAsync(page);
        await page.Locator(".block-list-editor").First.WaitForAsync();
    }

    private static async Task CopyAsync(IPage page, string label)
    {
        var list = page.Locator(".block-list-editor").First;
        await list.GetByRole(AriaRole.Button, new() { Name = $"Actions for {label}" }).ClickAsync();
        var menu = page.Locator(".rz-context-menu .zauber-action-menu");
        await Assertions.Expect(menu.Locator(".rz-navigation-item-text")).ToHaveTextAsync(["Edit", "Copy to clipboard", "Delete…"]);
        await menu.Locator(".rz-navigation-item", new() { HasText = "Copy to clipboard" }).ClickAsync();
        await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast.ok")).ToContainTextAsync($"'{label}' copied");
    }

    // The menu (Radzen's ul in the context menu) has the focus and points at its active item (aria-activedescendant),
    // as AccountMenuTests reads it
    private const string ActiveItemIs =
        "text => { const menu = document.activeElement; if (!menu?.closest('.rz-context-menu')) return false; " +
        "const id = menu.getAttribute('aria-activedescendant'); const item = id ? document.getElementById(id) : null; " +
        "return !!item && item.textContent.includes(text); }";

    private const string ActiveItem =
        "(() => { const menu = document.activeElement; " +
        "return menu?.closest('.rz-context-menu') ? menu.getAttribute('aria-activedescendant') : null; })()";

    // Once Radzen's popup has finished showing (it fades in)
    private static async Task WaitForMenuAsync(IPage page)
    {
        await page.Locator(".rz-context-menu .zauber-action-menu").WaitForAsync();
        await page.WaitForFunctionAsync(
            "() => !document.querySelector('.rz-context-menu')?.closest('.rz-tooltip, [id]')?.getAnimations({ subtree: true }).some(a => a.playState === 'running')");
        await page.WaitForTimeoutAsync(300);
    }

    private static async Task SavePageAsync(IPage page)
    {
        await page.Locator(".zauber-ws > .zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true })
            .ClickAsync();
        await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast.ok")).ToHaveCountAsync(1);
        await AdminPage.AssertNoErrorAsync(page);
    }

    private static string Describe(List<AxeViolation> violations) => string.Join("\n", violations.Select(v =>
        $"{v.Rule} ({v.Impact}): {v.Help}\n  " + string.Join("\n  ", v.Nodes.Select(n => $"{n.Target}: {n.Html}"))));
}
