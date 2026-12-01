using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;

namespace ZauberCMS.Admin.E2E.Keyboard;

/// <summary>
/// ZA-652: Tab and Shift+Tab could not leave an admin data grid (WCAG 2.1.2). Radzen's DataGrid (13.4) puts
/// <c>@onkeydown:preventDefault</c> on its grid (<c>div.rz-data-grid-data</c>) bound to a flag that starts true and is
/// set again by an arrow, Page, Home, End, Enter or Space key; the browser applies it before the server sees the key,
/// so a Tab on the grid, or on a link in one of its cells, did nothing. <c>admin-accessibility.js</c> moves the focus
/// to the next (Shift: previous) Tab stop when a Tab in a grid was prevented and nothing moved the focus. Each grid is
/// tabbed into and out of, both ways, one key press at a time, in its own browser context; nothing is changed.
/// ZA-685: and each grid's keyboard part (<c>role="grid"</c>) has a name (the audit log's had none).
/// </summary>
public class DataGridKeyboardTests(AdminSite site)
{
    // The Tab stops in document order and where the focus is, as the browser's own order is for these pages (no
    // positive tabindex in the admin)
    private const string Helpers =
        """
        window.__e2eGrid ??= {
          stops() {
            const selector = 'a[href], button:not([disabled]), input:not([disabled]):not([type="hidden"]), ' +
              'select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])';
            return [...document.querySelectorAll(selector)].filter(e => e.tabIndex >= 0 && !e.closest('[inert]') &&
              e.getClientRects().length > 0 && getComputedStyle(e).visibility !== 'hidden');
          },
          grid(index) { return document.querySelectorAll('.rz-data-grid-data')[index]; },
          // The stop just before the grid, focused: where a Tab into the grid starts
          focusBefore(index) {
            const grid = this.grid(index);
            const stops = this.stops();
            const before = stops[stops.indexOf(grid) - 1];
            before.focus();
            window.__e2eGridMark = document.activeElement;
            return before === document.activeElement;
          },
          // The stop just after the grid, focused, when there is one; else the grid's last stop (the grid ends the page)
          focusAfter(index) {
            const grid = this.grid(index);
            const stops = this.stops();
            const inside = stops.filter(e => grid.contains(e));
            const after = stops[stops.indexOf(inside.at(-1)) + 1];
            (after ?? inside.at(-1)).focus();
            return !!after;
          },
          mark() { window.__e2eGridMark = document.activeElement; },
          // A Tab past the page's last stop takes the focus out of the page, to the browser's own controls: that moves it
          moved() { return document.activeElement !== window.__e2eGridMark; },
          // Where the focus is now: in the grid, before it or after it (out of the page is after its last stop)
          where(index) {
            const grid = this.grid(index);
            const active = document.activeElement;
            if (!active || active === document.body) return 'after';
            if (grid.contains(active)) return 'in';
            return grid.compareDocumentPosition(active) & Node.DOCUMENT_POSITION_FOLLOWING ? 'after' : 'before';
          },
          // How many Tab stops the grid holds (itself and its cells' links and buttons)
          inside(index) { const grid = this.grid(index); return this.stops().filter(e => grid.contains(e)).length; },
          ring(index) {
            const table = this.grid(index).parentElement;
            const s = getComputedStyle(table);
            return s.outlineStyle !== 'none' && parseFloat(s.outlineWidth) >= 2;
          }
        };
        """;

    public static TheoryData<string, int> Grids => new()
    {
        { "languages", 0 },
        { "dictionary", 0 },
        { "audit-log", 0 },
        { "users", 0 },
        { "content-dashboard", 0 },
        { "content-dashboard", 1 },
        { "media-folder", 0 }
    };

    [Theory]
    [MemberData(nameof(Grids))]
    public async Task ZA652_tab_and_shift_tab_go_into_and_out_of_a_data_grid(string screen, int grid)
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        await OpenAsync(page, screen);
        await page.EvaluateAsync(Helpers);
        var inside = await page.EvaluateAsync<int>("i => __e2eGrid.inside(i)", grid);
        Assert.True(inside >= 1, "The grid is a Tab stop");
        var name = await page.EvaluateAsync<string?>("i => __e2eGrid.grid(i).getAttribute('aria-label')", grid);
        Assert.False(string.IsNullOrWhiteSpace(name), $"ZA-685: the grid on {screen} has no name");

        // Tab: into the grid, through its stops, and out after it, the focus moving at every press
        Assert.True(await page.EvaluateAsync<bool>("i => __e2eGrid.focusBefore(i)", grid));
        await PressAsync(page, "Tab", screen);
        Assert.Equal("in", await page.EvaluateAsync<string>("i => __e2eGrid.where(i)", grid));
        // The grid shows where the focus is: Radzen rings its table while the grid has the keyboard's focus
        Assert.True(await page.EvaluateAsync<bool>("i => __e2eGrid.ring(i)", grid), "No focus ring on the grid");
        for (var press = 0; press < inside; press++)
        {
            await PressAsync(page, "Tab", screen);
        }

        Assert.Equal("after", await page.EvaluateAsync<string>("i => __e2eGrid.where(i)", grid));

        // Shift+Tab: from the stop after the grid back into it (or, when the grid ends the page, from its last stop),
        // through it, and out before it
        if (await page.EvaluateAsync<bool>("i => __e2eGrid.focusAfter(i)", grid))
        {
            await PressAsync(page, "Shift+Tab", screen);
        }

        Assert.Equal("in", await page.EvaluateAsync<string>("i => __e2eGrid.where(i)", grid));
        for (var press = 0; press < inside; press++)
        {
            await PressAsync(page, "Shift+Tab", screen);
        }

        Assert.Equal("before", await page.EvaluateAsync<string>("i => __e2eGrid.where(i)", grid));

        // After an arrow key in the grid (Radzen prevents the key's default again), Tab still leaves it
        Assert.True(await page.EvaluateAsync<bool>("i => __e2eGrid.focusBefore(i)", grid));
        await PressAsync(page, "Tab", screen);
        await page.Keyboard.PressAsync("ArrowDown");
        await page.WaitForTimeoutAsync(300); // the server's render of the row it focused
        await page.EvaluateAsync("() => __e2eGrid.mark()");
        await page.EvaluateAsync("i => __e2eGrid.grid(i).focus()", grid);
        for (var press = 0; press < inside; press++)
        {
            await PressAsync(page, "Tab", screen);
        }

        Assert.Equal("after", await page.EvaluateAsync<string>("i => __e2eGrid.where(i)", grid));
        await AdminPage.AssertNoErrorAsync(page);
    }

    // One key press, and the focus has moved within two seconds: a press that leaves it where it was is the trap
    private static async Task PressAsync(IPage page, string key, string screen)
    {
        await page.EvaluateAsync("() => __e2eGrid.mark()");
        var before = await page.EvaluateAsync<string>("() => document.activeElement.outerHTML.slice(0, 120)");
        await page.Keyboard.PressAsync(key);
        try
        {
            await page.WaitForFunctionAsync("() => __e2eGrid.moved()", null, new PageWaitForFunctionOptions { Timeout = 2000 });
        }
        catch (TimeoutException)
        {
            Assert.Fail($"{key} did not move the focus on {screen}: it stayed on {before}");
        }
    }

    private async Task OpenAsync(IPage page, string screen)
    {
        var path = screen switch
        {
            "languages" => "/admin/settings/languages",
            "dictionary" => "/admin/settings/languagedictionaries",
            "audit-log" => "/admin/settings/auditlog",
            "users" => $"/admin/users/list/{site.Data.EditorRoleId}",
            "content-dashboard" => "/admin/content",
            "media-folder" => $"/admin/media/folder/{site.Data.ImagesFolderId}",
            _ => throw new ArgumentOutOfRangeException(nameof(screen), screen, null)
        };
        await AdminPage.GotoAsync(page, path);
        await page.Locator(".rz-data-grid-data .rz-data-row").First.WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
    }
}
