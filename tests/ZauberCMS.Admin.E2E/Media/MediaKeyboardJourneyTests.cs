using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;

namespace ZauberCMS.Admin.E2E.Media;

/// <summary>
/// The P6 flows the other keyboard tests leave (guide §14.2; lane p6f): Create folder and Move, by the keyboard only,
/// one key press at a time, each Tab moving the focus. The folder's grid and cards, the upload's button, the item and
/// the picker are walked in <c>MediaAccessibilityTests</c> and <c>MediaItemTests</c>, the view bars in
/// <c>ViewBarKeyboardTests</c>. In a folder of the test's own.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class MediaKeyboardJourneyTests(AdminSite site)
{
    // One Tab, the focus moved, until the predicate holds (at most <paramref name="presses"/>)
    private static async Task TabUntilAsync(IPage page, string predicate, int presses = 12)
    {
        for (var i = 0; i < presses; i++)
        {
            if (await page.EvaluateAsync<bool>(predicate))
            {
                return;
            }

            var before = await page.EvaluateHandleAsync("() => document.activeElement");
            await page.Keyboard.PressAsync("Tab");
            Assert.False(await page.EvaluateAsync<bool>("b => document.activeElement === b", before),
                "A Tab left the focus where it was: " + await page.EvaluateAsync<string>("() => document.activeElement.outerHTML.slice(0, 120)"));
        }

        Assert.True(await page.EvaluateAsync<bool>(predicate), "Not reached by Tab: " + predicate);
    }

    [Fact]
    public async Task Create_a_folder_and_move_an_image_by_keyboard()
    {
        await using var data = new MediaTestData(site);
        var folder = await data.FolderAsync($"Journey {data.Tag}");
        var image = await data.ImageAsync($"journey-{data.Tag}.png", folder.Id);
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, $"/admin/media/folder/{folder.Id}");
        await page.Locator(".zauber-media-grid .zauber-mcard").First.WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);

        // Create folder: from Back, Tab to the band's Create folder, Enter; the name takes the focus; Enter creates it
        await page.GetByRole(AriaRole.Button, new() { Name = "Back to Media" }).FocusAsync();
        await TabUntilAsync(page, "() => !!document.activeElement.closest('.zauber-ws-actions .rz-splitbutton') && document.activeElement.textContent.includes('Create folder')");
        await page.Keyboard.PressAsync("Enter");
        var panel = await SidebarTree.PanelAsync(page);
        var name = panel.GetByRole(AriaRole.Textbox, new() { Name = "Name" });
        await Assertions.Expect(name).ToBeFocusedAsync();
        await page.Keyboard.TypeAsync($"Drawings {data.Tag}");
        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast").Filter(new() { HasText = $"'Drawings {data.Tag}' created" })).ToHaveCountAsync(1);
        await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);

        // Move the image: Tab to its card, Enter opens it; Tab to Actions, Enter, the arrow keys to Move…, Enter; Tab to
        // The top level, Space; Tab to Move (the footer's last button), Enter
        await TabUntilAsync(page, $"() => document.activeElement.getAttribute('data-zauber-media-item') === '{image.Id:D}'", 20);
        await page.Keyboard.PressAsync("Enter");
        await page.Locator("[data-zauber-media-details]").WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
        await page.GetByRole(AriaRole.Button, new() { Name = $"Back to Journey {data.Tag}" }).FocusAsync();
        await TabUntilAsync(page, "() => document.activeElement.hasAttribute('data-zauber-actions') || !!document.activeElement.closest('[data-zauber-actions]')");
        await page.Keyboard.PressAsync("Enter");
        var move = page.Locator(".rz-context-menu .rz-navigation-item-text").GetByText("Move…", new() { Exact = true });
        await move.WaitForAsync();
        const string activeMenuItem = "(() => document.activeElement?.closest('.rz-menu')?.getAttribute('aria-activedescendant') ?? null)()";
        await page.WaitForFunctionAsync(activeMenuItem + " != null");
        for (var i = 0; i < 6 && !await page.EvaluateAsync<bool>(
                 "() => { const m = document.activeElement?.closest('.rz-menu'); const id = m?.getAttribute('aria-activedescendant'); const item = id ? document.getElementById(id) : null; return (item?.textContent || '').includes('Move…'); }"); i++)
        {
            var before = await page.EvaluateAsync<string?>(activeMenuItem);
            await page.Keyboard.PressAsync("ArrowDown");
            await page.WaitForFunctionAsync($"b => ({activeMenuItem}) !== b", before);
        }

        await page.Keyboard.PressAsync("Enter");
        panel = await SidebarTree.PanelAsync(page);
        await page.WaitForFunctionAsync("() => !!document.activeElement?.closest('[data-zauber-panel]')");
        await TabUntilAsync(page, "() => document.activeElement.classList.contains('zauber-place-top')");
        await page.Keyboard.PressAsync("Space");
        await Assertions.Expect(panel.Locator(".zauber-place-top")).ToHaveAttributeAsync("aria-pressed", "true");
        await TabUntilAsync(page, "() => !!document.activeElement.closest('[data-zauber-panel] .zauber-footer-actions') && document.activeElement === [...document.activeElement.closest('.zauber-footer-actions').querySelectorAll('button')].at(-1)");
        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast").Filter(new() { HasText = "moved" })).ToHaveCountAsync(1);
        data.Owns(image.Id);
        Assert.Null((await data.StoredAsync(image.Id))!.ParentId);
        await AdminPage.AssertNoErrorAsync(page);
    }
}
