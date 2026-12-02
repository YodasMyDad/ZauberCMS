using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;

namespace ZauberCMS.Admin.E2E.BlockLists;

/// <summary>
/// Regression tests for the visual and accessibility defects found by comparing after-P4 captures with the approved
/// mock-ups (lane p4x, <c>pairs-p4/</c>): ZA-1385 (drag-source row contrast in <c>bl-08</c>), ZA-1386 (unwanted left
/// error bar on an invalid block list in <c>bl-29</c>), and ZA-1387 (catalogue folder group heading typography in
/// <c>bl-02</c>/<c>bl-18</c>).
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class P4MockupPairsTests(AdminSite site)
{
    private const string Panels = "[data-zauber-panel]";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ZA1385_Drag_source_row_passes_axe_color_contrast_in_light_and_dark(bool dark)
    {
        var samples = new BlockListSamples(site);
        try
        {
            var text = await samples.ElementTypeInAsync(null, "Text", "notes", "Heading and rich text");
            var pageType = await samples.PageTypeAsync("Drag contrast page", new { Blocks = new[] { new { ElementTypeId = text.Id } } });
            var first = BlockListSamples.Block(text, "First block");
            var second = BlockListSamples.Block(text, "Second block");
            var third = BlockListSamples.Block(text, "Third block");
            var stored = await samples.PageAsync(pageType, "Drag contrast", [first, second, third], first, second, third);

            await using var context = await site.NewContextAsync(1440, 900, dark: dark);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{stored.Id}");
            await AdminPage.WaitForLoadedAsync(page);
            var list = page.Locator(".block-list-editor").First;
            var handle = list.GetByRole(AriaRole.Group, new() { Name = "First block", Exact = true }).Locator(".block-list-item-handle");
            var target = list.GetByRole(AriaRole.Group, new() { Name = "Third block", Exact = true });

            await handle.HoverAsync();
            await page.Mouse.DownAsync();
            try
            {
                var start = (await handle.BoundingBoxAsync())!;
                await page.Mouse.MoveAsync(start.X + start.Width / 2, start.Y + start.Height / 2 + 14, new() { Steps = 3 });
                var dragSource = list.Locator(".block-list-item.is-dragsource");
                await dragSource.WaitForAsync();
                var box = (await target.BoundingBoxAsync())!;
                await page.Mouse.MoveAsync(box.X + box.Width / 2, box.Y + box.Height / 2, new() { Steps = 6 });
                await list.Locator(".block-drop-slot").WaitForAsync();

                // The drag placeholder keeps full opacity on its text (dashed border + recessed surface instead) so text stays >= 4.5:1
                await Assertions.Expect(dragSource).ToHaveCSSAsync("border-top-style", "dashed");
                await Assertions.Expect(dragSource).ToHaveCSSAsync("opacity", "1");
                var violations = await AxeReport.RunAsync(page);
                Assert.True(violations.Count == 0,
                    $"Drag state ({(dark ? "dark" : "light")}):\n" + string.Join("\n",
                        violations.Select(v => $"{v.Rule} ({v.Impact}): {v.Help} {string.Join(" | ", v.Nodes.Select(n => n.Target))}")));
            }
            finally
            {
                await page.Mouse.UpAsync();
            }
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }

    [Fact]
    public async Task ZA1386_Invalid_block_list_draws_no_left_error_bar()
    {
        var samples = new BlockListSamples(site);
        try
        {
            var item = await samples.ElementTypeInAsync(null, "Tab", "tab", "One tab");
            var container = await samples.ElementTypeInAsync(null, "Tabs", "tab_group", "Tabbed content",
                ("tabs", new { Blocks = new[] { new { ElementTypeId = item.Id } }, MinBlocks = 2 }));
            var pageType = await samples.PageTypeAsync("Under min page", new { Blocks = new[] { new { ElementTypeId = container.Id } } });
            var first = BlockListSamples.Block(item, "Retrofit");
            var second = BlockListSamples.Block(item, "Planning");
            var services = BlockListSamples.Block(container, "Our services", ("tabs", [first, second]));
            var stored = await samples.PageAsync(pageType, "Under min", [services], services, first, second);

            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            page.Dialog += (_, d) => _ = d.AcceptAsync();
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{stored.Id}");
            await AdminPage.WaitForLoadedAsync(page);

            await page.Locator(".zauber-ws").GetByRole(AriaRole.Button, new() { Name = "Edit Our services", Exact = true }).ClickAsync();
            var panel = page.Locator(Panels).Last;
            await panel.Locator(".block-list-item").First.WaitForAsync();
            await panel.GetByRole(AriaRole.Button, new() { Name = "Edit Planning", Exact = true }).FocusAsync();
            await page.Keyboard.PressAsync("Delete");
            await page.Locator(".rz-dialog").GetByRole(AriaRole.Button, new() { Name = "Delete", Exact = true }).ClickAsync();
            await Assertions.Expect(panel.Locator(".block-list-item")).ToHaveCountAsync(1);

            // Refused Done marks the nested list invalid (bl-29): message under Add, no fallback vertical red bar beside the list
            await panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Done", Exact = true }).ClickAsync();
            var invalidGroup = panel.Locator("[data-zauber-invalid='true']:has(> .block-list-editor)");
            await invalidGroup.WaitForAsync();
            await Assertions.Expect(invalidGroup).ToHaveCSSAsync("border-left-width", "0px");
            await Assertions.Expect(invalidGroup).ToHaveCSSAsync("padding-left", "0px");
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }

    [Fact]
    public async Task ZA1387_Catalogue_group_headings_use_caption_type_and_secondary_colour()
    {
        var samples = new BlockListSamples(site);
        try
        {
            var folder = await samples.FolderAsync("Layout");
            var hero = await samples.ElementTypeInAsync(folder, "Hero", "panorama", "Heading and image");
            var text = await samples.ElementTypeInAsync(null, "Text", "notes", "Heading and rich text");
            var pageType = await samples.PageTypeAsync("Catalogue headings page", new
            {
                Blocks = new[] { new { ElementTypeId = hero.Id }, new { ElementTypeId = text.Id } }
            });
            var stored = await samples.PageAsync(pageType, "Catalogue headings", []);

            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{stored.Id}");
            await AdminPage.WaitForLoadedAsync(page);

            await page.Locator(".zauber-ws .block-list-add .rz-button").First.ClickAsync();
            var panel = page.Locator(Panels).Last;
            var heading = panel.Locator(".zauber-catalogue-heading").First;
            await heading.WaitForAsync();

            // bl-02 / bl-18: folder group headings use type-caption (12px) in color-text-secondary, quieter than card names (14px)
            await Assertions.Expect(heading).ToHaveCSSAsync("font-size", "12px");
            var matchesSecondary = await heading.EvaluateAsync<bool>(
                """
                el => {
                    const probe = document.createElement('span');
                    probe.style.color = 'var(--zauber-color-text-secondary)';
                    document.body.appendChild(probe);
                    const expected = getComputedStyle(probe).color;
                    probe.remove();
                    return getComputedStyle(el).color === expected;
                }
                """);
            Assert.True(matchesSecondary, "Catalogue group heading colour should match --zauber-color-text-secondary.");
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }
}
