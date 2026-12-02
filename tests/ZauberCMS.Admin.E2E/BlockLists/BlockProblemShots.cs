using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;

namespace ZauberCMS.Admin.E2E.BlockLists;

/// <summary>
/// The after shots of lane p4e's screens for the lead's before/after pairs (the P4–P7 lane brief): blocks with problems
/// marked on the page, in a container and in a panel, and a nested list under its minimum (UI redesign R4.6, R4.18;
/// mock-ups blocklist/bl-07, bl-27, bl-28, bl-29) at 1440×900 in light and dark and at 390 in light, named after the
/// mock-up each matches. Gated: it runs only with <c>ZAUBER_P4E_SHOTS</c> set to the folder to write to.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class BlockProblemShots(AdminSite site)
{
    private static readonly string? Folder = Environment.GetEnvironmentVariable("ZAUBER_P4E_SHOTS");
    private const string Panels = "[data-zauber-panel]";

    [Fact]
    public async Task Take_the_after_shots()
    {
        Assert.SkipWhen(string.IsNullOrWhiteSpace(Folder), "Set ZAUBER_P4E_SHOTS to a folder to take lane p4e's shots.");
        Directory.CreateDirectory(Folder!);
        var samples = new BlockListSamples(site);
        try
        {
            // Our services (tabs: at least 2) and Before you visit › Is the studio step-free? › Getting here, whose
            // required title code saved empty (R4.18)
            var tab = await samples.ElementTypeInAsync(null, "Tab", "tab", "One tab and its blocks");
            var tabs = await samples.ElementTypeInAsync(null, "Tabs", "tab_group", "Tabbed content, nests blocks",
                ("tabs", new { Blocks = new[] { new { ElementTypeId = tab.Id } }, MinBlocks = 2 }));
            var link = await samples.RequiredTitleTypeAsync("Link card");
            var faq = await samples.ElementTypeInAsync(null, "FAQ item", "help", "Question with answer",
                ("links", new { Blocks = new[] { new { ElementTypeId = link.Id } } }));
            var section = await samples.ElementTypeInAsync(null, "FAQ section", "quiz", "Questions with answers",
                ("questions", new { Blocks = new[] { new { ElementTypeId = faq.Id } } }));
            var pageType = await samples.PageTypeAsync("Problems page", new
            {
                Blocks = new[] { new { ElementTypeId = tabs.Id }, new { ElementTypeId = section.Id } }
            });
            var retrofit = BlockListSamples.Block(tab, "Retrofit");
            var planning = BlockListSamples.Block(tab, "Planning");
            var services = BlockListSamples.Block(tabs, "Our services", ("tabs", [retrofit, planning]));
            var statement = BlockListSamples.Block(link, "Accessibility statement");
            var gettingHere = BlockListSamples.Block(link, "Getting here");
            gettingHere.PropertyData.Single(p => p.Alias == "title").Value = "";
            var stepFree = BlockListSamples.Block(faq, "Is the studio step-free?", ("links", [statement, gettingHere]));
            var parking = BlockListSamples.Block(faq, "Is there parking nearby?");
            var visit = BlockListSamples.Block(section, "Before you visit", ("questions", [stepFree, parking]));
            var stored = await samples.PageAsync(pageType, "Visiting the studio", [services, visit],
                services, retrofit, planning, visit, stepFree, parking, statement, gettingHere);

            foreach (var (width, height, dark, suffix) in new[] { (1440, 900, false, "light"), (1440, 900, true, "dark"), (390, 844, false, "390-light") })
            {
                await using var context = await site.NewContextAsync(width, height, dark: dark);
                var page = await context.NewPageAsync();
                page.Dialog += (_, dialog) => _ = dialog.AcceptAsync();
                await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{stored.Id}");
                await AdminPage.WaitForLoadedAsync(page);
                var workspace = page.Locator(".zauber-ws");

                // Our services opened, a tab deleted (one left, under its minimum), kept with Close all
                await workspace.GetByRole(AriaRole.Button, new() { Name = "Edit Our services", Exact = true }).ClickAsync();
                var level1 = await LevelAsync(page, 1);
                await level1.GetByRole(AriaRole.Button, new() { Name = "Edit Planning", Exact = true }).FocusAsync();
                await page.Keyboard.PressAsync("Delete");
                await page.Locator(".rz-dialog").GetByRole(AriaRole.Button, new() { Name = "Delete", Exact = true }).ClickAsync();
                await Assertions.Expect(level1.Locator(".block-list-item")).ToHaveCountAsync(1);
                await level1.Locator(".bm-close").ClickAsync();
                await page.Locator(".rz-dialog").GetByRole(AriaRole.Button, new() { Name = "Keep changes", Exact = true }).ClickAsync();
                await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);

                // Save refused (bl-27): the left problem and the one the server found, the first row focused
                await workspace.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
                var summary = page.Locator(".zauber-form-errors");
                await Assertions.Expect(summary.GetByRole(AriaRole.Link)).ToHaveCountAsync(2);
                await ShootAsync(page, "bl-27", suffix);

                // The container open, its child marked (bl-07)
                if (width > 768)
                {
                    await workspace.GetByRole(AriaRole.Button, new() { Name = "Expand Before you visit", Exact = true }).ClickAsync();
                    await workspace.Locator(".block-list-child.is-error").WaitForAsync();
                    await workspace.Locator(".block-list-child.is-error").ScrollIntoViewIfNeededAsync();
                    await ShootAsync(page, "bl-07", suffix);
                }

                // The link to Getting here, then Back from it: level 2 with its row marked and focused (bl-28)
                await summary.GetByRole(AriaRole.Link).Nth(1).ClickAsync();
                var level3 = await LevelAsync(page, 3);
                await level3.GetByRole(AriaRole.Button, new() { Name = "Back to the level above, keeping changes", Exact = true }).ClickAsync();
                await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(2);
                await ShootAsync(page, "bl-28", suffix);
                await page.Locator(Panels).Last.Locator(".bm-close").ClickAsync();
                await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);

                // The link to Our services › Tabs: its count under the list, Add tab focused (bl-29)
                await summary.GetByRole(AriaRole.Link).Nth(0).ClickAsync();
                await LevelAsync(page, 1);
                await ShootAsync(page, "bl-29", suffix);
            }
        }
        finally
        {
            await samples.DeleteAsync();
        }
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
