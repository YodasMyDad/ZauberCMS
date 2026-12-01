using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;

namespace ZauberCMS.Admin.E2E.Shell;

/// <summary>
/// A link clicked before the admin's router has taken over link clicks (ZA-732). The admin is not prerendered: its
/// links appear with the circuit's first render, and Blazor's router intercepts link clicks only from its own
/// after-render, one round trip later. A click in between went to blazor.web.js's enhanced navigation, which the admin
/// refuses (ZA-096), so it ended in a full page load of that address once its fetch came back: after a navigation the
/// user made in the meantime, sending them back to the page they had left.
/// </summary>
public partial class EarlyClickTests(AdminSite site)
{
    [Fact]
    public async Task A_click_before_the_router_is_ready_does_not_undo_a_later_navigation()
    {
        await using var context = await site.NewContextAsync();
        var page = await context.NewPageAsync();

        // The window made as long as the test needs: the circuit's messages from the router's
        // enableNavigationInterception call on are held, in order, until released
        var held = new HeldFrames("enableNavigationInterception");
        await page.RouteWebSocketAsync(BlazorHub(), held.Route);

        // A page fetched by enhanced navigation comes back only once the later navigation is done, as on a slow server
        var later = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        IRequest? enhanced = null;
        await page.RouteAsync("**/admin/**", async route =>
        {
            if (route.Request.Headers.TryGetValue("accept", out var accept) &&
                accept.Contains("blazor-enhanced-nav", StringComparison.Ordinal))
            {
                enhanced = route.Request;
                await later.Task;
            }

            await route.ContinueAsync();
        });

        await OpenInTheWindowAsync(page, held);
        await page.EvaluateAsync("() => window.zauberSameDocument = true");

        var nav = page.Locator(".rz-header nav[aria-label=\"Sections\"]");
        var content = nav.GetByRole(AriaRole.Link, new() { Name = "Content", Exact = true });
        var media = nav.GetByRole(AriaRole.Link, new() { Name = "Media", Exact = true });

        // Content (the page shown) before the router is ready, then Media once it is
        await content.ClickAsync();
        held.Release();
        await media.ClickAsync();
        await AdminPage.WaitForUrlAsync(page, url => new Uri(url).AbsolutePath == "/admin/media");
        await Assertions.Expect(media).ToHaveAttributeAsync("aria-current", "page");

        // The first click's fetch, if it made one, comes back now: its fall-back full page load was the bounce
        var loaded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        page.Load += (_, _) => loaded.TrySetResult();
        later.TrySetResult();
        if (enhanced != null)
        {
            await loaded.Task.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);
        }

        Assert.Equal("/admin/media", new Uri(page.Url).AbsolutePath);
        Assert.True(await page.EvaluateAsync<bool>("() => window.zauberSameDocument === true"),
            "The page was loaded again after the navigation to Media.");
        Assert.True(enhanced == null, $"A click went to enhanced navigation: {enhanced?.Url}");
    }

    /// <summary>
    /// Opens Content with the router's enableNavigationInterception held while the section links are drawn. On a load
    /// where the router took over before the links were drawn (the page's checks did not finish in the first render)
    /// there is no window, so the page is opened again.
    /// </summary>
    private static async Task OpenInTheWindowAsync(IPage page, HeldFrames held)
    {
        for (var attempt = 1; ; attempt++)
        {
            held.Reset();
            await page.GotoAsync("/admin/content");
            await held.Holding.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);
            try
            {
                await page.Locator(AdminPage.SectionLinks).First.WaitForAsync(
                    new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 2_000 });
                return;
            }
            catch (TimeoutException) when (attempt < 5)
            {
                held.Release();
            }
        }
    }

    [GeneratedRegex("/_blazor")]
    private static partial Regex BlazorHub();
}
