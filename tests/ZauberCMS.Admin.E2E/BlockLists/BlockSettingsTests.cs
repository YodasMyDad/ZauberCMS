using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Admin.E2E.BlockLists;

/// <summary>
/// A block's settings (UI redesign R4.10d; guide §8.6, §8.11; mock-ups blocklist/bl-20–bl-22, bl-26; RV-36): a block
/// whose list gives its type a settings type has a Settings action on its row and Content | Settings views in its
/// panel's title row; Done keeps its settings row with it, the page's save stores the pair, and the row opens again with
/// its values. A type without settings has neither (bl-22). The tests make their own types and pages under Legal.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class BlockSettingsTests(AdminSite site)
{
    private const string Panels = "[data-zauber-panel]";

    [Fact]
    public async Task Edit_settings_save_and_reload()
    {
        var samples = new BlockListSamples(site);
        try
        {
            var (stored, studio, visits) = await StudioAsync(samples);
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await OpenPageAsync(context, stored);
            var list = page.Locator(".block-list-editor").First;

            // A type without settings: no Settings on its row, no views in its panel, one Content tab (bl-22)
            var visitsRow = list.GetByRole(AriaRole.Group, new() { Name = "How visits work", Exact = true });
            await visitsRow.HoverAsync();
            await Assertions.Expect(visitsRow.GetByRole(AriaRole.Button, new() { Name = "Settings for How visits work", Exact = true }))
                .ToHaveCountAsync(0);
            await visitsRow.GetByRole(AriaRole.Button, new() { Name = "Edit How visits work", Exact = true }).ClickAsync();
            var panel = await LevelAsync(page);
            await Assertions.Expect(panel.GetByRole(AriaRole.Radiogroup, new() { Name = "Block view", Exact = true })).ToHaveCountAsync(0);
            await Assertions.Expect(panel.Locator(".zauber-block-tabs [role='tab']")).ToHaveTextAsync(["Content"]);
            await FooterAsync(panel, "Cancel");
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);

            // The gallery's Settings: its panel opens on the Settings view, its settings type's tab (bl-20)
            var studioRow = list.GetByRole(AriaRole.Group, new() { Name = "The studio", Exact = true });
            await studioRow.HoverAsync();
            await studioRow.GetByRole(AriaRole.Button, new() { Name = "Settings for The studio", Exact = true }).ClickAsync();
            panel = await LevelAsync(page);
            var views = panel.GetByRole(AriaRole.Radiogroup, new() { Name = "Block view", Exact = true });
            await Assertions.Expect(views.GetByRole(AriaRole.Radio)).ToHaveTextAsync([
                new System.Text.RegularExpressions.Regex("Content$"), new System.Text.RegularExpressions.Regex("Settings$")]);
            await Assertions.Expect(Radio(views, "Settings")).ToHaveAttributeAsync("aria-checked", "true");
            var anchor = panel.GetByRole(AriaRole.Textbox, new() { Name = "Anchor", Exact = true });
            await anchor.FillAsync("the-studio");
            await page.WaitForFunctionAsync("() => !document.querySelector('.zauber-panel-sheet')?.getAnimations?.().some(a => a.playState === 'running')");
            var axe = await AxeReport.RunAsync(page);
            Assert.True(axe.Count == 0, "The Settings view:\n" + Describe(axe));

            // Done keeps both; the page's Save stores the pair and the settings row
            await FooterAsync(panel, "Done");
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);
            await SavePageAsync(page);
            var value = await samples.ListAsync(stored.Id, "blocks");
            var settingsId = value.SettingsIdOf(studio.Id);
            Assert.NotNull(settingsId);
            Assert.Null(value.SettingsIdOf(visits.Id));
            Assert.Equal("the-studio", await samples.ValueOfAsync(settingsId.Value, "anchor"));

            // Reloaded: Edit opens on the Content view; Settings shows what was saved; a change keeps the row
            page = await OpenPageAsync(context, stored);
            list = page.Locator(".block-list-editor").First;
            await list.GetByRole(AriaRole.Button, new() { Name = "Edit The studio", Exact = true }).ClickAsync();
            panel = await LevelAsync(page);
            views = panel.GetByRole(AriaRole.Radiogroup, new() { Name = "Block view", Exact = true });
            await Assertions.Expect(Radio(views, "Content")).ToHaveAttributeAsync("aria-checked", "true");
            await Assertions.Expect(panel.GetByRole(AriaRole.Textbox, new() { Name = "Title", Exact = true })).ToHaveValueAsync("The studio");
            await Radio(views, "Settings").ClickAsync();
            await Assertions.Expect(Radio(views, "Settings")).ToHaveAttributeAsync("aria-checked", "true");
            anchor = panel.GetByRole(AriaRole.Textbox, new() { Name = "Anchor", Exact = true });
            await Assertions.Expect(anchor).ToHaveValueAsync("the-studio");
            await Assertions.Expect(panel.GetByRole(AriaRole.Textbox, new() { Name = "Title", Exact = true })).ToHaveCountAsync(0);
            await anchor.FillAsync("studio");
            await FooterAsync(panel, "Done");
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);
            await SavePageAsync(page);
            value = await samples.ListAsync(stored.Id, "blocks");
            Assert.Equal(settingsId, value.SettingsIdOf(studio.Id));
            Assert.Equal("studio", await samples.ValueOfAsync(settingsId.Value, "anchor"));
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }

    [Fact]
    public async Task Settings_problem_refuses_page_save_and_opens_the_settings_view()
    {
        var samples = new BlockListSamples(site);
        try
        {
            var (stored, _, _) = await StudioAsync(samples, requiredAnchor: true);
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await OpenPageAsync(context, stored);
            var list = page.Locator(".block-list-editor").First;

            // The block changed, its required Anchor left empty, and kept with Close all's Keep changes (R4.12)
            await list.GetByRole(AriaRole.Button, new() { Name = "Edit The studio", Exact = true }).ClickAsync();
            var panel = await LevelAsync(page);
            await panel.GetByRole(AriaRole.Textbox, new() { Name = "Title", Exact = true }).FillAsync("The studio upstairs");

            // Done checks the block, then its settings: the panel stays, on its Settings view, the field focused (RV-421)
            await panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Done", Exact = true }).ClickAsync();
            var views = panel.GetByRole(AriaRole.Radiogroup, new() { Name = "Block view", Exact = true });
            await Assertions.Expect(Radio(views, "Settings")).ToHaveAttributeAsync("aria-checked", "true");
            await Assertions.Expect(panel.GetByRole(AriaRole.Textbox, new() { Name = "Anchor", Exact = true })).ToBeFocusedAsync();
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(1);
            await panel.Locator(".bm-close").ClickAsync();
            await page.Locator(".rz-dialog").GetByRole(AriaRole.Button, new() { Name = "Keep changes", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);
            var row = list.GetByRole(AriaRole.Group, new() { Name = "The studio", Exact = true });
            await Assertions.Expect(row.Locator(".block-list-item-error")).ToContainTextAsync("1 problem");

            // The page's Save is refused: the summary names the block and the settings' message, a link that opens the
            // block on its Settings view with the field focused (R4.14)
            await page.Locator(".zauber-ws > .zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true })
                .ClickAsync();
            var link = page.Locator(".zauber-form-errors a").First;
            await Assertions.Expect(link).ToContainTextAsync("The studio");
            // The settings field is named after "Settings" (R4.6, R4.18: the path to a settings field)
            await Assertions.Expect(link).ToHaveTextAsync(new System.Text.RegularExpressions.Regex("The studio › Settings › Anchor$"));
            await Assertions.Expect(page.Locator(".zauber-form-errors")).ToContainTextAsync("Anchor is required");
            await link.ClickAsync();
            panel = await LevelAsync(page);
            views = panel.GetByRole(AriaRole.Radiogroup, new() { Name = "Block view", Exact = true });
            await Assertions.Expect(Radio(views, "Settings")).ToHaveAttributeAsync("aria-checked", "true");
            await Assertions.Expect(panel.GetByRole(AriaRole.Textbox, new() { Name = "Anchor", Exact = true })).ToBeFocusedAsync();
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }

    [Fact]
    public async Task Views_switch_from_the_keyboard()
    {
        var samples = new BlockListSamples(site);
        try
        {
            var (stored, _, _) = await StudioAsync(samples);
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await OpenPageAsync(context, stored);
            var list = page.Locator(".block-list-editor").First;

            // Edit from the keyboard; the views are one Tab stop after the title (guide §9: ← → between views), Space
            // chooses one, and the Settings view's field is the next stop after the panel's close
            await list.GetByRole(AriaRole.Button, new() { Name = "Edit The studio", Exact = true }).FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            var panel = await LevelAsync(page);
            var views = panel.GetByRole(AriaRole.Radiogroup, new() { Name = "Block view", Exact = true });
            await views.FocusAsync();
            await page.Keyboard.PressAsync("ArrowRight");
            await page.Keyboard.PressAsync("Space");
            await Assertions.Expect(Radio(views, "Settings")).ToHaveAttributeAsync("aria-checked", "true");
            var anchor = panel.GetByRole(AriaRole.Textbox, new() { Name = "Anchor", Exact = true });
            await Assertions.Expect(anchor).ToBeVisibleAsync();

            // Forward from the views (ZA-1165, ZA-1371): one Tab to the panel's close, one to the view's tab strip, one to its first field
            await page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(panel.Locator(".bm-close")).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(panel.Locator(".zauber-block-tabs [role='tablist']")).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(anchor).ToBeFocusedAsync();
            await page.Keyboard.TypeAsync("from-keys");
            await page.Keyboard.PressAsync("Shift+Tab");
            await Assertions.Expect(anchor).Not.ToBeFocusedAsync();
            await Assertions.Expect(anchor).ToHaveValueAsync("from-keys");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }

    [Theory]
    [InlineData(1440, true)]
    [InlineData(390, false)]
    public async Task Axe_finds_nothing_in_the_settings_view(int width, bool dark)
    {
        var samples = new BlockListSamples(site);
        try
        {
            var (stored, _, _) = await StudioAsync(samples);
            await using var context = await site.NewContextAsync(width, width < 769 ? 844 : 900, dark: dark);
            var page = await OpenPageAsync(context, stored);
            var list = page.Locator(".block-list-editor").First;
            await list.GetByRole(AriaRole.Button, new() { Name = "Edit The studio", Exact = true }).ClickAsync();
            var panel = await LevelAsync(page);
            var views = panel.GetByRole(AriaRole.Radiogroup, new() { Name = "Block view", Exact = true });
            await Radio(views, "Settings").ClickAsync();
            await Assertions.Expect(panel.GetByRole(AriaRole.Textbox, new() { Name = "Anchor", Exact = true })).ToBeVisibleAsync();
            if (width < 769)
            {
                // At 390 the views have their own row under the title, each a 44px half (bl-26)
                var box = await Radio(views, "Settings").BoundingBoxAsync();
                Assert.NotNull(box);
                Assert.True(box.Height >= 44, $"The Settings view is {box.Height}px high");
                Assert.True(box.Width >= (width - 64) / 2.0, $"The Settings view is {box.Width}px wide");
            }

            await page.WaitForFunctionAsync("() => !document.querySelector('.zauber-panel-sheet')?.getAnimations?.().some(a => a.playState === 'running')");
            var axe = await AxeReport.RunAsync(page);
            Assert.True(axe.Count == 0, "The Settings view:\n" + Describe(axe));
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }

    // A page whose list holds an Image gallery block with a settings type ("The studio") and a Text block without one
    // ("How visits work"); neither has a settings row yet (a block made before its type had settings, RV-292)
    internal static async Task<(ContentItem Page, ContentItem Studio, ContentItem Visits)> StudioAsync(BlockListSamples samples,
        bool requiredAnchor = false)
    {
        var gallery = await samples.ElementTypeAsync("Image gallery");
        var look = await samples.SettingsTypeAsync("Section settings", requiredAnchor);
        var text = await samples.ElementTypeAsync("Text");
        var pageType = await samples.PageTypeAsync("Studio page", new
        {
            Blocks = new object[]
            {
                new { ElementTypeId = gallery.Id, SettingsElementTypeId = look.Id },
                new { ElementTypeId = text.Id }
            }
        });
        var studio = BlockListSamples.Block(gallery, "The studio");
        var visits = BlockListSamples.Block(text, "How visits work");
        var page = await samples.PageAsync(pageType, "Visiting the studio", [studio, visits], studio, visits);
        return (page, studio, visits);
    }

    internal static async Task<IPage> OpenPageAsync(IBrowserContext context, ContentItem stored)
    {
        var page = await context.NewPageAsync();
        // A page left with unsaved changes asks before it unloads: leave
        page.Dialog += (_, dialog) => _ = dialog.AcceptAsync();
        await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{stored.Id}");
        await AdminPage.WaitForLoadedAsync(page);
        return page;
    }

    internal static async Task<ILocator> LevelAsync(IPage page, int level = 1)
    {
        await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(level);
        var top = page.Locator(Panels).Nth(level - 1);
        // The view shown's first field (a panel opened on its Settings view has its Content view's fields hidden)
        await top.Locator("[data-zauber-property]:visible").First.WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
        return top;
    }

    internal static ILocator Radio(ILocator views, string name) =>
        views.GetByRole(AriaRole.Radio).Filter(new() { HasText = name });

    private static Task FooterAsync(ILocator panel, string button) =>
        panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = button, Exact = true }).ClickAsync();

    private static async Task SavePageAsync(IPage page)
    {
        await page.Locator(".zauber-ws > .zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true })
            .ClickAsync();
        await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast.ok")).ToHaveCountAsync(1);
        await AdminPage.AssertNoErrorAsync(page);
    }

    internal static string Describe(List<AxeViolation> violations) => string.Join("\n", violations.Select(v =>
        $"{v.Rule} ({v.Impact}): {v.Help}\n  " + string.Join("\n  ", v.Nodes.Select(n => $"{n.Target}: {n.Html}"))));
}
