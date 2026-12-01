using System.Diagnostics;
using Microsoft.Playwright;

namespace ZauberCMS.Admin.E2E.Infrastructure;

/// <summary>
/// What every admin test does with a page: sign in, wait until the admin has drawn (it is not prerendered, so the
/// shell exists only once the circuit has rendered), and the sidebar's open and closed states.
/// </summary>
public static class AdminPage
{
    /// <summary>
    /// The header's section links: links in the header's nav named "Sections" (R2.1). At 768px and below the header
    /// hides them and the navigation drawer shows them as tiles (<see cref="DrawerSectionLinks"/>).
    /// </summary>
    public const string SectionLinks = ".rz-header nav[aria-label=\"Sections\"] a";

    /// <summary>The navigation drawer's section tiles (R2.4), shown at 768px and below while the drawer is open.</summary>
    public const string DrawerSectionLinks = ".rz-sidebar nav[aria-label=\"Sections\"] a";

    public static async Task SignInAsync(IPage page, string email, string password)
    {
        await page.GotoAsync("/Account/Login");
        await page.Locator("#email").FillAsync(email);
        await page.Locator("#password").FillAsync(password);
        await page.Locator("button[type=submit]").ClickAsync();
        await WaitForUrlAsync(page, url => new Uri(url).AbsolutePath.StartsWith("/admin", StringComparison.Ordinal));
        await WaitForShellAsync(page);
    }

    /// <summary>
    /// Waits until the page's address satisfies <paramref name="url"/>, then for the load state asked (Load unless
    /// <paramref name="options"/> says otherwise), as <c>IPage.WaitForURLAsync</c> does but without its race (ZA-739).
    /// That one reads the address, then starts listening for the next navigation: a navigation that lands in between
    /// is missed and it waits out its timeout on a page already there. A navigation that follows an action after a round
    /// trip lands just then: a menu item's or a button's (the server navigates), a link clicked before the router was
    /// ready (admin-navigation.js makes it once the router is, ZA-732). This listens first, then reads the address, and
    /// reads it again now and then.
    /// </summary>
    public static async Task WaitForUrlAsync(IPage page, Func<string, bool> url, PageWaitForURLOptions? options = null)
    {
        var timeout = TimeSpan.FromMilliseconds(options?.Timeout ?? DefaultTimeout);
        var reached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        void OnNavigated(object? sender, IFrame frame)
        {
            if (frame == page.MainFrame && url(frame.Url))
            {
                reached.TrySetResult();
            }
        }

        page.FrameNavigated += OnNavigated;
        try
        {
            var waited = Stopwatch.StartNew();
            while (!reached.Task.IsCompleted && !url(page.Url))
            {
                if (waited.Elapsed >= timeout)
                {
                    throw new TimeoutException(
                        $"Timeout {timeout.TotalMilliseconds}ms exceeded waiting for the page's address; it is {page.Url}.");
                }

                try
                {
                    await reached.Task.WaitAsync(TimeSpan.FromMilliseconds(100));
                }
                catch (TimeoutException)
                {
                    // Read the address again
                }
            }
        }
        finally
        {
            page.FrameNavigated -= OnNavigated;
        }

        var state = options?.WaitUntil ?? WaitUntilState.Load;
        if (state != WaitUntilState.Commit)
        {
            await page.WaitForLoadStateAsync(state switch
            {
                WaitUntilState.DOMContentLoaded => LoadState.DOMContentLoaded,
                WaitUntilState.NetworkIdle => LoadState.NetworkIdle,
                _ => LoadState.Load
            }, new PageWaitForLoadStateOptions { Timeout = options?.Timeout });
        }
    }

    // The contexts' default (AdminSite.NewContextAsync)
    private const float DefaultTimeout = 20_000;

    /// <summary>Goes to <paramref name="path"/> and waits for the admin shell (header and section links).</summary>
    public static async Task GotoAsync(IPage page, string path)
    {
        await page.GotoAsync(path);
        await WaitForShellAsync(page);
    }

    public static async Task WaitForShellAsync(IPage page)
    {
        try
        {
            await page.Locator(".rz-header").WaitForAsync();
            // In the page, not necessarily shown: at 768px and below the header's links are in the drawer
            await page.Locator(SectionLinks).First.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Attached });
        }
        catch (TimeoutException ex)
        {
            var body = await page.EvaluateAsync<string>("() => document.body ? document.body.innerText : ''");
            // A script or stylesheet that did not load is the usual reason (the static web assets manifest)
            var assets = await page.EvaluateAsync<string>(
                """
                async () => {
                  const urls = [...document.querySelectorAll('script[src], link[rel=stylesheet]')].map(e => e.src || e.href);
                  const failed = [];
                  for (const u of urls) { try { const r = await fetch(u); if (!r.ok) failed.push(r.status + ' ' + u); } catch (e) { failed.push('error ' + u); } }
                  return failed.join('; ');
                }
                """);
            throw new TimeoutException(
                $"The admin shell did not appear on {page.Url}. Assets that failed: [{assets}]. " +
                $"The page shows: {body[..Math.Min(body.Length, 600)]}", ex);
        }

        await AssertNoErrorAsync(page);
    }

    /// <summary>Fails when Blazor shows its error bar or a part of the admin shows its error boundary.</summary>
    public static async Task AssertNoErrorAsync(IPage page)
    {
        if (await page.Locator("#blazor-error-ui").IsVisibleAsync())
        {
            throw new InvalidOperationException($"Blazor's error bar is showing on {page.Url}.");
        }

        if (await page.Locator(".zauber-error-boundary").CountAsync() > 0)
        {
            throw new InvalidOperationException($"An admin error boundary is showing on {page.Url}: " +
                                                await page.Locator(".zauber-error-boundary").First.InnerTextAsync());
        }
    }

    /// <summary>
    /// Waits until no loading indicator (Radzen's circular progress, a grid's loading row, a load region that is busy:
    /// the states kit's skeleton, R3.3) is left.
    /// </summary>
    public static async Task WaitForLoadedAsync(IPage page)
    {
        await page.Locator(".rz-progressbar-circular:visible, .rz-datatable-loading:visible, .zauber-load-region[aria-busy=\"true\"]").First
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = 20_000 });
        await page.EvaluateAsync("() => document.fonts.ready.then(() => new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r))))");
    }

    // Open: the sidebar shows and is wider than the 48px rail (at desktop widths, R2.3); the closed drawer at 768px
    // and below is hidden or has no width (R2.4)
    private const string SidebarIsOpen =
        "open => { const s = document.querySelector('.rz-sidebar'); " +
        "const shown = !!s && getComputedStyle(s).visibility !== 'hidden' && s.getBoundingClientRect().right > 60; " +
        "return open ? shown : !shown; }";

    public static Task<bool> IsSidebarOpenAsync(IPage page) => page.EvaluateAsync<bool>(SidebarIsOpen, true);

    /// <summary>768px and below: the navigation is a drawer and the header's section links are its tiles (R2.4).</summary>
    public static Task<bool> IsNarrowAsync(IPage page) =>
        page.EvaluateAsync<bool>("() => matchMedia('(max-width: 768px)').matches");

    /// <summary>
    /// Clicks the section link at <paramref name="index"/>: the header's, or at 768px and below the drawer's tile, the
    /// drawer opened first.
    /// </summary>
    public static async Task ClickSectionAsync(IPage page, int index)
    {
        if (await IsNarrowAsync(page))
        {
            await OpenSidebarAsync(page);
            await page.Locator(DrawerSectionLinks).Nth(index).ClickAsync();
        }
        else
        {
            await page.Locator(SectionLinks).Nth(index).ClickAsync();
        }
    }

    /// <summary>
    /// Opens the navigation when it is not open: the drawer (its menu button) at 768px and below, else the rail's
    /// Show navigation.
    /// </summary>
    public static async Task OpenSidebarAsync(IPage page)
    {
        if (!await IsSidebarOpenAsync(page))
        {
            var opener = await IsNarrowAsync(page)
                ? page.Locator(".rz-header .zauber-menu-btn")
                : page.Locator(".zauber-sidebar-rail button");
            await opener.ClickAsync();
            await WaitForSidebarAsync(page, open: true);
        }
    }

    /// <summary>
    /// Closes the navigation when it is open: the drawer (its menu button) at 768px and below, else collapses it to
    /// its rail with Ctrl+[.
    /// </summary>
    public static async Task CloseSidebarAsync(IPage page)
    {
        if (await IsSidebarOpenAsync(page))
        {
            if (await IsNarrowAsync(page))
            {
                await page.Locator(".rz-header .zauber-menu-btn").ClickAsync();
            }
            else
            {
                await page.Keyboard.PressAsync("Control+BracketLeft");
            }

            await WaitForSidebarAsync(page, open: false);
        }
    }

    private static async Task WaitForSidebarAsync(IPage page, bool open)
    {
        // The sidebar animates its width: wait for the end state, then for its transitions to finish
        await page.WaitForFunctionAsync(SidebarIsOpen, open);
        await page.WaitForFunctionAsync(
            "() => !document.querySelector('.rz-sidebar')?.getAnimations?.().some(a => a.playState === 'running')");
    }
}
