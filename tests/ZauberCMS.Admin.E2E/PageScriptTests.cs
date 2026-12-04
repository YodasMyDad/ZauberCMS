using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;

namespace ZauberCMS.Admin.E2E;

/// <summary>
/// End-to-end verification that ZauberCMS ships the <c>&lt;page-script&gt;</c> JavaScript initializer
/// (<c>_content/ZauberCMS.Components/ZauberCMS.Components.lib.module.js</c>) automatically for static SSR pages, resolving both
/// collocated <c>./*.razor.js</c> modules and <c>@Assets[...]</c> fingerprinted scripts, and running
/// <c>onLoad</c> / <c>onUpdate</c> / <c>onDispose</c> cleanly across Blazor enhanced navigations.
/// </summary>
public class PageScriptTests(AdminSite site)
{
    [Fact]
    public async Task PageScript_runs_lifecycle_hooks_and_disposes_widgets_across_enhanced_navigation()
    {
        await using var context = await site.NewContextAsync(1280, 800, signedIn: false);
        var page = await context.NewPageAsync();
        var errors = new List<string>();
        page.Console += (_, msg) =>
        {
            if (string.Equals(msg.Type, "error", StringComparison.OrdinalIgnoreCase))
            {
                errors.Add(msg.Text);
            }
        };
        page.PageError += (_, message) => errors.Add(message);

        await page.GotoAsync("/e2e-pagescript-a");

        // Wait for both PageScript modules (collocated + @Assets) to load and mount the widget
        await page.WaitForSelectorAsync("#ps-widget-a.ps-widget-ready");
        await page.WaitForFunctionAsync("() => (window.__psEvents || []).includes('shared:update') && (window.__psEvents || []).includes('a:update')");

        // Mark the document so we prove subsequent links use Blazor enhanced navigation (no full reload)
        await page.EvaluateAsync("() => { window.__sameDoc = true; }");

        // Single click opens the delegated menu toggle
        await page.ClickAsync("#ps-nav-toggle");
        Assert.Equal("true", await page.GetAttributeAsync("#ps-nav-toggle", "aria-expanded"));

        // Enhanced navigation from A -> B
        await page.ClickAsync("#ps-to-b");
        await page.WaitForSelectorAsync("#ps-page-b-card");
        await page.WaitForFunctionAsync("() => (window.__psEvents || []).includes('a:dispose')");

        Assert.True(await page.EvaluateAsync<bool>("() => window.__sameDoc === true"),
            "Expected Blazor enhanced navigation rather than a full document reload.");

        // Shared script stays mounted (no second shared:load), resets drawer to closed, and toggles cleanly on 1 click
        var eventsOnB = await page.EvaluateAsync<string[]>("() => window.__psEvents");
        Assert.Equal(1, eventsOnB.Count(e => e == "shared:load"));
        Assert.Equal(2, eventsOnB.Count(e => e == "shared:update"));
        Assert.Equal(1, eventsOnB.Count(e => e == "a:dispose"));

        Assert.Equal("false", await page.GetAttributeAsync("#ps-nav-toggle", "aria-expanded"));
        await page.ClickAsync("#ps-nav-toggle");
        Assert.Equal("true", await page.GetAttributeAsync("#ps-nav-toggle", "aria-expanded"));
        await page.ClickAsync("#ps-nav-toggle");
        Assert.Equal("false", await page.GetAttributeAsync("#ps-nav-toggle", "aria-expanded"));

        // Verify page A's interval timer stopped cleanly in onDispose() and never mutates page B's card
        var ticksAfterDispose = await page.EvaluateAsync<int>("() => window.__psWidgetTicks || 0");
        await page.WaitForTimeoutAsync(150);
        var ticksLater = await page.EvaluateAsync<int>("() => window.__psWidgetTicks || 0");
        Assert.Equal(ticksAfterDispose, ticksLater);
        Assert.Equal("Page B untouched content", await page.TextContentAsync("#ps-page-b-card"));
        Assert.Null(await page.GetAttributeAsync("#ps-page-b-card", "data-ticks"));

        // Enhanced navigation back B -> A re-initializes the widget cleanly (1 track, 2 slides, no duplication)
        await page.ClickAsync("#ps-to-a");
        await page.WaitForSelectorAsync("#ps-widget-a.ps-widget-ready");
        Assert.True(await page.EvaluateAsync<bool>("() => window.__sameDoc === true"));
        Assert.Equal(1, await page.Locator("#ps-widget-a .ps-track").CountAsync());
        Assert.Equal(2, await page.Locator("#ps-widget-a .ps-slide").CountAsync());

        // Delegated menu button still works on a single click after round-trip enhanced navigation
        await page.ClickAsync("#ps-nav-toggle");
        Assert.Equal("true", await page.GetAttributeAsync("#ps-nav-toggle", "aria-expanded"));

        Assert.Empty(errors);
    }
}
