using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;

namespace ZauberCMS.Admin.E2E.Shell;

/// <summary>
/// The sidebar's frame at desktop widths (UI redesign R2.3, A03, A04; guide §6.9): 296px by default, resized from 240
/// to 480px with the pointer or the keyboard, collapsed to a 48px rail with Ctrl+[ (or by dragging the divider to the
/// edge) and opened again from the rail's Show navigation; the width and the rail are kept per browser.
/// </summary>
public class SidebarTests(AdminSite site)
{
    private const string Sidebar = ".rz-sidebar.zauber-sidebar";

    [Fact]
    public async Task Collapse_with_ctrl_bracket_and_resize_persists()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await AdminPage.WaitForLoadedAsync(page);
        var separator = page.GetByRole(AriaRole.Separator, new() { Name = "Navigation width" });

        await WaitForWidthAsync(page, 296);
        await Assertions.Expect(separator).ToHaveAttributeAsync("aria-valuemin", "240");
        await Assertions.Expect(separator).ToHaveAttributeAsync("aria-valuemax", "480");
        await Assertions.Expect(separator).ToHaveAttributeAsync("aria-valuenow", "296");

        // The keyboard: two steps wider, then Home is the narrowest
        await separator.FocusAsync();
        await page.Keyboard.PressAsync("ArrowRight");
        await page.Keyboard.PressAsync("ArrowRight");
        await WaitForWidthAsync(page, 328);
        await Assertions.Expect(separator).ToHaveAttributeAsync("aria-valuenow", "328");
        await page.Keyboard.PressAsync("Home");
        await WaitForWidthAsync(page, 240);

        // The pointer: dragged to 400, then past the widest it stops at 480
        await DragDividerToAsync(page, 400);
        await WaitForWidthAsync(page, 400);
        await DragDividerToAsync(page, 700);
        await WaitForWidthAsync(page, 480);

        // Kept per browser
        await ReloadAsync(page);
        await WaitForWidthAsync(page, 480);

        // Ctrl+[ collapses it to the rail: Show navigation only, the trees out of reach, the page wider
        var bodyBefore = (await page.Locator(".rz-body").BoundingBoxAsync())!.Width;
        await page.Locator(".rz-body").ClickAsync(new() { Position = new() { X = 5, Y = 5 } });
        await page.Keyboard.PressAsync("Control+BracketLeft");
        await WaitForWidthAsync(page, 48);
        var show = page.Locator(".zauber-sidebar-rail").GetByRole(AriaRole.Button, new() { Name = "Show navigation" });
        await Assertions.Expect(show).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator(Sidebar + " [role=tree]").First).ToBeHiddenAsync();
        await Assertions.Expect(separator).ToBeHiddenAsync();
        Assert.True((await page.Locator(".rz-body").BoundingBoxAsync())!.Width > bodyBefore + 400);

        // Kept per browser, from the first paint
        await ReloadAsync(page);
        Assert.Equal("rail", await page.EvaluateAsync<string>("() => document.documentElement.getAttribute('data-zauber-sidebar')"));
        await WaitForWidthAsync(page, 48);

        // Ctrl+[ opens it again at the width it had
        await page.Keyboard.PressAsync("Control+BracketLeft");
        await WaitForWidthAsync(page, 480);
        await Assertions.Expect(show).ToBeHiddenAsync();

        // Show navigation opens it too, and the focus goes into the navigation, not to the button it hides
        await page.Keyboard.PressAsync("Control+BracketLeft");
        await WaitForWidthAsync(page, 48);
        await show.FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await WaitForWidthAsync(page, 480);
        Assert.True(await page.EvaluateAsync<bool>(
            $"() => document.querySelector('{Sidebar}').contains(document.activeElement) && document.activeElement.offsetParent !== null"),
            "The focus did not go into the opened navigation");

        // Collapsing from inside the navigation leaves the focus on Show navigation
        await page.Keyboard.PressAsync("Control+BracketLeft");
        await WaitForWidthAsync(page, 48);
        Assert.True(await show.EvaluateAsync<bool>("b => b === document.activeElement"), "The focus was lost with the navigation");
        await page.Keyboard.PressAsync("Control+BracketLeft");
        await WaitForWidthAsync(page, 480);

        // Dragging the divider to the edge collapses it; the width it had comes back
        await DragDividerToAsync(page, 40);
        await WaitForWidthAsync(page, 48);
        await ReloadAsync(page);
        await WaitForWidthAsync(page, 48);
        await show.ClickAsync();
        await WaitForWidthAsync(page, 480);
        await AdminPage.AssertNoErrorAsync(page);
    }

    [Fact]
    public async Task Ctrl_bracket_is_left_to_a_text_field_that_types_it_with_altgr()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{site.Data.AboutId}");
        var name = page.Locator("input.zauber-name-field");
        await name.WaitForAsync();

        // AltGr is Ctrl+Alt: a German keyboard types "[" with it. That is typing, not the shortcut.
        await name.FocusAsync();
        await page.Keyboard.PressAsync("Control+Alt+BracketLeft");
        await WaitForWidthAsync(page, 296);
        Assert.Null(await page.EvaluateAsync<string?>("() => document.documentElement.getAttribute('data-zauber-sidebar')"));
    }

    private static async Task ReloadAsync(IPage page)
    {
        await page.ReloadAsync();
        await AdminPage.WaitForShellAsync(page);
        await AdminPage.WaitForLoadedAsync(page);
    }

    private static async Task WaitForWidthAsync(IPage page, int width)
    {
        try
        {
            await page.WaitForFunctionAsync(
                "([selector, width]) => { const s = document.querySelector(selector); return !!s && Math.abs(s.getBoundingClientRect().width - width) <= 1 " +
                "&& !s.getAnimations().some(a => a.playState === 'running'); }",
                new object[] { Sidebar, width }, new() { Timeout = 5000 });
        }
        catch (TimeoutException)
        {
            var actual = await page.EvaluateAsync<double>($"() => document.querySelector('{Sidebar}')?.getBoundingClientRect().width ?? -1");
            Assert.Fail($"The sidebar is {actual}px wide, not {width}px.");
        }
    }

    private static async Task DragDividerToAsync(IPage page, int x)
    {
        var divider = (await page.Locator(".zauber-sidebar-resizer").BoundingBoxAsync())!;
        var y = divider.Y + divider.Height / 2;
        await page.Mouse.MoveAsync(divider.X + divider.Width / 2, y);
        await page.Mouse.DownAsync();
        await page.Mouse.MoveAsync(x, y, new() { Steps = 8 });
        await page.Mouse.UpAsync();
    }
}
