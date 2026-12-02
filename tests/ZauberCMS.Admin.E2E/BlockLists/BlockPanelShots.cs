using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;

namespace ZauberCMS.Admin.E2E.BlockLists;

/// <summary>
/// The after shots of lane p4c's screens for the lead's before/after pairs (the P4–P7 lane brief): the block catalogue
/// and the block panel stack at 1440×900 in light and dark and at 390 in light, named after the mock-up each matches.
/// Gated: it runs only with <c>ZAUBER_P4C_SHOTS</c> set to the folder to write to.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class BlockPanelShots(AdminSite site)
{
    private static readonly string? Folder = Environment.GetEnvironmentVariable("ZAUBER_P4C_SHOTS");
    private const string Panels = "[data-zauber-panel]";

    [Fact]
    public async Task Take_the_after_shots()
    {
        Assert.SkipWhen(string.IsNullOrWhiteSpace(Folder), "Set ZAUBER_P4C_SHOTS to a folder to take lane p4c's shots.");
        Directory.CreateDirectory(Folder!);
        var samples = new BlockListSamples(site);
        try
        {
            // The catalogue's page: types in two folders and one in none (bl-02's groups), a text block to add
            var layout = await samples.FolderAsync("Layout");
            var content = await samples.FolderAsync("Content");
            var hero = await samples.ElementTypeInAsync(layout, "Hero", "panorama", "Heading, image and button");
            var columns = await samples.ElementTypeInAsync(layout, "Two columns", "view_column", "Two nested lists");
            var text = await samples.ElementTypeInAsync(content, "Text", "notes", "Heading and rich text");
            var quote = await samples.ElementTypeInAsync(null, "Quote", "format_quote", "Pull quote with credit");
            var pageType = await samples.PageTypeAsync("Shots page", new
            {
                Blocks = new[] { hero, columns, text, quote }.Select(t => new { ElementTypeId = t.Id }).ToArray()
            });
            var first = BlockListSamples.Block(hero, "Visit our studio");
            var second = BlockListSamples.Block(text, "How visits work");
            var catalogue = await samples.PageAsync(pageType, "Visiting the studio", [first, second], first, second);

            // The stack's page: Section › FAQ › Link (the link's title required)
            var link = await samples.RequiredTitleTypeAsync("Link card");
            var faq = await samples.ElementTypeAsync("FAQ item", ("links", new { Blocks = new[] { new { ElementTypeId = link.Id } } }));
            var section = await samples.ElementTypeAsync("FAQ section",
                ("questions", new { Blocks = new[] { new { ElementTypeId = faq.Id } } }));
            var stackType = await samples.PageTypeAsync("Shots stack", new { Blocks = new[] { new { ElementTypeId = section.Id } } });
            var linkBlock = BlockListSamples.Block(link, "Getting here");
            var other = BlockListSamples.Block(link, "Accessibility statement");
            var faqBlock = BlockListSamples.Block(faq, "Is the studio step-free?", ("links", [other, linkBlock]));
            var sectionBlock = BlockListSamples.Block(section, "Before you visit", ("questions", [faqBlock]));
            var stack = await samples.PageAsync(stackType, "Before you come", [sectionBlock], sectionBlock, faqBlock, linkBlock, other);

            foreach (var (width, height, dark, suffix) in new[] { (1440, 900, false, "light"), (1440, 900, true, "dark"), (390, 844, false, "390-light") })
            {
                await using var context = await site.NewContextAsync(width, height, dark: dark);
                var page = await context.NewPageAsync();
                page.Dialog += (_, dialog) => _ = dialog.AcceptAsync();
                var narrow = width < 769;

                // The catalogue (bl-02; bl-18 at 390), no match (bl-15), the new block's panel (bl-13)
                await GotoAsync(page, catalogue.Id);
                await page.Locator(".zauber-ws .block-list-add .rz-button").ClickAsync();
                var panel = page.Locator(Panels).Last;
                await panel.Locator(".zauber-catalogue-card").First.WaitForAsync();
                await ShootAsync(page, narrow ? "bl-18" : "bl-02", suffix);
                await panel.GetByRole(AriaRole.Searchbox).FillAsync("video");
                await panel.Locator(".zauber-catalogue-results[role=status] h3").WaitForAsync();
                await ShootAsync(page, "bl-15", suffix);
                await panel.GetByRole(AriaRole.Button, new() { Name = "Clear search", Exact = true }).ClickAsync();
                await panel.Locator(".zauber-catalogue-card").Filter(new() { HasText = text.Name! }).ClickAsync();
                await LevelAsync(page, 1);
                await ShootAsync(page, "bl-13", suffix);

                // The stack: level 1 (bl-03), level 2 (bl-04), Close all's question (bl-16; bl-17 at 390)
                await GotoAsync(page, stack.Id);
                await EditAsync(page, -1, "Before you visit", 1);
                await ShootAsync(page, "bl-03", suffix);
                var level2 = await EditAsync(page, 0, "Is the studio step-free?", 2);
                await ShootAsync(page, "bl-04", suffix);
                await level2.GetByRole(AriaRole.Textbox, new() { Name = "Title", Exact = true }).FillAsync("Is the studio step free?");
                await level2.Locator(".bm-close").ClickAsync();
                await page.Locator(".rz-dialog .zauber-dlg-btns").WaitForAsync();
                await ShootAsync(page, narrow ? "bl-17" : "bl-16", suffix);
                await page.Locator(".rz-dialog").GetByRole(AriaRole.Button, new() { Name = "Stay", Exact = true }).ClickAsync();
                await Assertions.Expect(page.Locator(".rz-dialog")).ToHaveCountAsync(0);

                // Level 3 with its title emptied, then Back (bl-28); at 390 its folded breadcrumb (bl-24) and menu (bl-25)
                var level3 = await EditAsync(page, 1, "Getting here", 3);
                await level3.GetByRole(AriaRole.Textbox, new() { Name = "Title", Exact = true }).FillAsync("");
                if (narrow)
                {
                    await ShootAsync(page, "bl-24", suffix);
                    await level3.GetByRole(AriaRole.Button, new() { Name = "Show the levels above", Exact = true }).ClickAsync();
                    await page.Locator(".zauber-action-menu").WaitForAsync();
                    await ShootAsync(page, "bl-25", suffix);
                    await page.Keyboard.PressAsync("Escape");
                }

                await level3.GetByRole(AriaRole.Button, new() { Name = "Back to the level above, keeping changes", Exact = true }).ClickAsync();
                await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(2);
                await ShootAsync(page, "bl-28", suffix);

                // Kept with Close all, then the page's Save refused (bl-27)
                await page.Locator(Panels).Last.Locator(".bm-close").ClickAsync();
                await page.Locator(".rz-dialog").GetByRole(AriaRole.Button, new() { Name = "Keep changes", Exact = true }).ClickAsync();
                await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);
                await page.Locator(".zauber-ws > .zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
                await page.Locator(".zauber-form-errors").WaitForAsync();
                await ShootAsync(page, "bl-27", suffix);
            }
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }

    private static async Task GotoAsync(IPage page, Guid id)
    {
        await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{id}");
        await AdminPage.WaitForLoadedAsync(page);
    }

    private static async Task<ILocator> EditAsync(IPage page, int panel, string label, int level)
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

    // Once the panels have slid in and the dialogs faded in (motion-panel, 280ms)
    private static async Task ShootAsync(IPage page, string name, string suffix)
    {
        await page.WaitForTimeoutAsync(450);
        await page.ScreenshotAsync(new() { Path = Path.Combine(Folder!, $"{name}-{suffix}.png") });
    }
}
