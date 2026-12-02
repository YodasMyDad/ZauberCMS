using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;

namespace ZauberCMS.Admin.E2E.Keyboard;

/// <summary>
/// ZA-1165: a view bar held the first Tab, so leaving it took two presses (WCAG 2.1.1). Radzen's select bar (13.4) puts
/// <c>@onkeydown:preventDefault</c> on the bar (<c>div.rz-selectbar</c>, its one Tab stop) bound to a flag that starts
/// true and is set again by an arrow, Home, End, Space or Enter; the browser applies it before the server sees the key,
/// so the first Tab on the bar, and the first after an arrow key, did nothing. <c>admin-accessibility.js</c> moves the
/// focus to the next (Shift: previous) Tab stop when a Tab on a select bar was prevented and nothing moved the focus, as
/// it does for the grid and the tree. Each of the four view bars (the content page's Content | Info, the content type's
/// views, the media item's Details | Info, the media folder's Grid | Table) is tabbed into and out of, both ways and
/// after an arrow key, one press at a time; the views are put back as they were.
/// </summary>
public class ViewBarKeyboardTests(AdminSite site)
{
    // The Tab stops in document order, as the browser's own order is for these pages (no positive tabindex in the admin)
    private const string Helpers =
        """
        window.__e2eBar ??= {
          stops() {
            const selector = 'a[href], button:not([disabled]), input:not([disabled]):not([type="hidden"]), ' +
              'select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])';
            return [...document.querySelectorAll(selector)].filter(e => e.tabIndex >= 0 && !e.closest('[inert]') &&
              e.getClientRects().length > 0 && getComputedStyle(e).visibility !== 'hidden');
          },
          bar() { return document.querySelector('.zauber-viewbar.rz-selectbar'); },
          // The stop just before the bar, focused: where a Tab into it starts
          focusBefore() {
            const stops = this.stops();
            const before = stops[stops.indexOf(this.bar()) - 1];
            before.focus();
            return before === document.activeElement;
          },
          mark() { window.__e2eBarMark = document.activeElement; },
          moved() { return document.activeElement !== window.__e2eBarMark; },
          // Where the focus is: on the bar, or the Tab stop just before or just after it
          where() {
            const stops = this.stops();
            const at = stops.indexOf(this.bar());
            const active = document.activeElement;
            if (active === stops[at]) return 'bar';
            if (active === stops[at - 1]) return 'before';
            if (active === stops[at + 1]) return 'after';
            return 'elsewhere: ' + (active?.outerHTML.slice(0, 120) ?? 'nothing');
          },
          selected() { return this.bar().querySelector('[aria-checked="true"]')?.textContent.trim() ?? ''; }
        };
        """;

    public static TheoryData<string> Screens => ["content", "content-type", "media-item", "media-folder"];

    [Theory]
    [MemberData(nameof(Screens))]
    public async Task ZA1165_one_tab_goes_into_a_view_bar_and_one_out_of_it(string screen)
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        await OpenAsync(page, screen);
        await page.EvaluateAsync(Helpers);
        var view = await page.EvaluateAsync<string>("() => __e2eBar.selected()");

        // Tab into the bar and out of it after, one press each
        Assert.True(await page.EvaluateAsync<bool>("() => __e2eBar.focusBefore()"));
        await PressAsync(page, "Tab", screen, "bar");
        await PressAsync(page, "Tab", screen, "after");

        // Shift+Tab back onto it and out before it
        await PressAsync(page, "Shift+Tab", screen, "bar");
        await PressAsync(page, "Shift+Tab", screen, "before");

        // After an arrow key on the bar (Radzen prevents the key's default again), one Tab still leaves it, either way
        await PressAsync(page, "Tab", screen, "bar");
        await page.Keyboard.PressAsync("ArrowRight");
        await page.WaitForTimeoutAsync(300); // the server's render of the view it moved to
        await PressAsync(page, "Tab", screen, "after");
        await PressAsync(page, "Shift+Tab", screen, "bar");
        await page.Keyboard.PressAsync("ArrowLeft");
        await page.WaitForTimeoutAsync(300);
        await PressAsync(page, "Shift+Tab", screen, "before");

        // The view it started on, put back by the arrow keys
        Assert.Equal(view, await page.EvaluateAsync<string>("() => __e2eBar.selected()"));
        await AdminPage.AssertNoErrorAsync(page);
    }

    // One key press, the focus moved within two seconds, to where it should be: a press that leaves it where it was is
    // the held Tab
    private static async Task PressAsync(IPage page, string key, string screen, string expected)
    {
        await page.EvaluateAsync("() => __e2eBar.mark()");
        var before = await page.EvaluateAsync<string>("() => document.activeElement.outerHTML.slice(0, 120)");
        await page.Keyboard.PressAsync(key);
        try
        {
            await page.WaitForFunctionAsync("() => __e2eBar.moved()", null, new PageWaitForFunctionOptions { Timeout = 2000 });
        }
        catch (TimeoutException)
        {
            Assert.Fail($"{key} did not move the focus on {screen}: it stayed on {before}");
        }

        Assert.Equal(expected, await page.EvaluateAsync<string>("() => __e2eBar.where()"));
    }

    private async Task OpenAsync(IPage page, string screen)
    {
        var path = screen switch
        {
            "content" => $"/admin/content/updatecontent/{site.Data.HomeId}",
            "content-type" => $"/admin/structure/updatecontentype/{site.Data.ContentPageTypeId}",
            "media-item" => $"/admin/media/updatemedia/{site.Data.HeroImageId}",
            "media-folder" => $"/admin/media/folder/{site.Data.ImagesFolderId}",
            _ => throw new ArgumentOutOfRangeException(nameof(screen), screen, null)
        };
        await AdminPage.GotoAsync(page, path);
        await page.Locator(".zauber-viewbar.rz-selectbar").WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
    }
}
