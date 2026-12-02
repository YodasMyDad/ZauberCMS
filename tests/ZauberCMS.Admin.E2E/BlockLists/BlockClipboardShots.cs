using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;

namespace ZauberCMS.Admin.E2E.BlockLists;

/// <summary>
/// The after shots of lane p4g's screens for the lead's before/after pairs (the P4–P7 lane brief): the row menu's Copy
/// to clipboard (bl-01x), the empty list's Paste (bl-09x), the catalogue's Create new and Clipboard tabs (bl-02x,
/// bl-06), at 1440×900 in light and dark and at 390 in light, named after the mock-up each matches. Gated: it runs only
/// with <c>ZAUBER_P4G_SHOTS</c> set to the folder to write to.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class BlockClipboardShots(AdminSite site)
{
    private static readonly string? Folder = Environment.GetEnvironmentVariable("ZAUBER_P4G_SHOTS");
    private const string Panels = "[data-zauber-panel]";

    [Fact]
    public async Task Take_the_after_shots()
    {
        Assert.SkipWhen(string.IsNullOrWhiteSpace(Folder), "Set ZAUBER_P4G_SHOTS to a folder to take lane p4g's shots.");
        Directory.CreateDirectory(Folder!);
        var samples = new BlockListSamples(site);
        try
        {
            var question = await samples.ElementTypeInAsync(null, "FAQ item", "help", "A question and its answer");
            var faq = await samples.ElementTypeAsync("FAQ section", ("questions", new { Blocks = new[] { new { ElementTypeId = question.Id } } }));
            var text = await samples.ElementTypeInAsync(null, "Text", "notes", "Heading and rich text");
            var quote = await samples.ElementTypeInAsync(null, "Quote", "format_quote", "Pull quote with credit");
            var pageType = await samples.PageTypeAsync("Shots clipboard", new
            {
                Blocks = new[] { faq, text, quote }.Select(t => new { ElementTypeId = t.Id }).ToArray()
            });
            var one = BlockListSamples.Block(question, "Is the studio step-free?");
            var two = BlockListSamples.Block(question, "Can I bring a project brief?");
            var section = BlockListSamples.Block(faq, "Before you visit", ("questions", [one, two]));
            var intro = BlockListSamples.Block(text, "How visits work");
            var pull = BlockListSamples.Block(quote, "Retrofit isn't a compromise");
            var source = await samples.PageAsync(pageType, "Visiting the studio", [intro, section, pull], intro, section, one, two, pull);
            var target = await samples.PageAsync(pageType, "Careers", []);

            foreach (var (width, height, dark, suffix) in new[] { (1440, 900, false, "light"), (1440, 900, true, "dark"), (390, 844, false, "390-light") })
            {
                await using var context = await site.NewContextAsync(width, height, dark: dark);
                var page = await context.NewPageAsync();

                // bl-01x: the row's ⋮ open on Copy to clipboard
                await OpenAsync(page, source.Id);
                var list = page.Locator(".block-list-editor").First;
                await list.GetByRole(AriaRole.Button, new() { Name = "Actions for Before you visit" }).ClickAsync();
                var menu = page.Locator(".rz-context-menu .zauber-action-menu");
                await menu.WaitForAsync();
                await page.WaitForTimeoutAsync(400);
                await menu.Locator(".rz-navigation-item", new() { HasText = "Copy to clipboard" }).HoverAsync();
                await page.ScreenshotAsync(new() { Path = Path.Combine(Folder!, $"bl-01x-{suffix}.png") });
                await menu.Locator(".rz-navigation-item", new() { HasText = "Copy to clipboard" }).ClickAsync();
                await page.Locator(".zauber-toasts > .zauber-toast.ok").WaitForAsync();
                await list.GetByRole(AriaRole.Button, new() { Name = "Actions for Retrofit isn't a compromise" }).ClickAsync();
                await menu.WaitForAsync();
                await page.WaitForTimeoutAsync(400);
                await menu.Locator(".rz-navigation-item", new() { HasText = "Copy to clipboard" }).ClickAsync();
                await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast.ok", new() { HasText = "Retrofit" }))
                    .ToHaveCountAsync(1);

                // bl-09x: the empty list with Paste beside Add block
                await OpenAsync(page, target.Id);
                var targetList = page.Locator(".block-list-editor").First;
                await targetList.Locator(".block-list-add").GetByRole(AriaRole.Button, new() { Name = "Paste", Exact = true }).WaitForAsync();
                await page.ScreenshotAsync(new() { Path = Path.Combine(Folder!, $"bl-09x-{suffix}.png") });

                // bl-02x: the catalogue from Add block, on Create new with the tabs
                await targetList.Locator(".block-list-add").GetByRole(AriaRole.Button, new() { NameRegex = new("^Add") }).ClickAsync();
                var panel = page.Locator(Panels).Last;
                await panel.Locator(".zauber-catalogue-card").First.WaitForAsync();
                await page.WaitForTimeoutAsync(500);
                await page.ScreenshotAsync(new() { Path = Path.Combine(Folder!, $"bl-02x-{suffix}.png") });

                // bl-06: its Clipboard tab
                await panel.GetByRole(AriaRole.Tab, new() { Name = "Clipboard", Exact = true }).ClickAsync();
                // Both copies, the newest first
                await Assertions.Expect(panel.Locator(".zauber-clipboard-label"))
                    .ToHaveTextAsync(["Retrofit isn't a compromise", "Before you visit"]);
                await page.WaitForTimeoutAsync(300);
                await page.ScreenshotAsync(new() { Path = Path.Combine(Folder!, $"bl-06-{suffix}.png") });
            }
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
}
