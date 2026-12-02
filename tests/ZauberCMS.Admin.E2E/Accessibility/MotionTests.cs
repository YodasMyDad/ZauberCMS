using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Components;
using ZauberCMS.Core;

namespace ZauberCMS.Admin.E2E.Accessibility;

/// <summary>
/// Reduced-motion verification (UI redesign R9.2; guide §4.7, §9): under <c>prefers-reduced-motion: reduce</c>,
/// every transition and animation across the admin shell/workspace, side panels, toasts, skeletons, spinners,
/// switches, tooltips, account pages and the installer resolves to <c>0s</c> (or <c>animation-name: none</c>),
/// and skeletons do not shimmer.
/// </summary>
public class MotionTests(AdminSite site)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // Inspects every visible element (plus ::before / ::after pseudo-elements) on the page and returns any whose
    // computed transition-duration or running animation-duration is > 0s (ignoring scroll-driven timelines only if
    // animation-name is none).
    private const string FindActiveMotionScript = """
        () => {
          const parseDurations = raw => (raw || '0s')
            .split(',')
            .map(s => s.trim())
            .map(s => s.endsWith('ms') ? parseFloat(s) / 1000 : parseFloat(s))
            .filter(n => !Number.isNaN(n));
          const offenders = [];
          const check = (el, pseudo) => {
            const s = getComputedStyle(el, pseudo);
            if (!pseudo && (s.display === 'none' || s.visibility === 'hidden')) return;
            if (pseudo && (s.content === 'none' || s.content === '')) return;
            const tDurs = parseDurations(s.transitionDuration);
            const tProps = (s.transitionProperty || 'none').split(',').map(p => p.trim());
            const hasTransition = tProps.some(p => p !== 'none') && tDurs.some(d => d > 0);
            const aNames = (s.animationName || 'none').split(',').map(n => n.trim());
            const aDurs = parseDurations(s.animationDuration);
            const hasAnimation = aNames.some(n => n !== 'none') &&
              (aDurs.some(d => d > 0) || (s.animationTimeline && s.animationTimeline !== 'auto'));
            if (hasTransition || hasAnimation) {
              const cls = typeof el.className === 'string' ? el.className.trim().split(/\s+/).slice(0, 3).join('.') : '';
              offenders.push(`${el.tagName.toLowerCase()}${cls ? '.' + cls : ''}${pseudo || ''} [transition: ${s.transitionProperty} ${s.transitionDuration}; animation: ${s.animationName} ${s.animationDuration}]`);
            }
          };
          for (const el of document.querySelectorAll('*')) {
            check(el, null);
            check(el, '::before');
            check(el, '::after');
          }
          return offenders.slice(0, 30);
        }
        """;

    [Fact]
    public async Task Reduced_motion_disables_transitions()
    {
        // 1. Admin shell + workspace + Info view (real RadzenSwitch) + side panel + toast + synthetic skeleton/spinner probes
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{site.Data.HomeId}");
        await page.Locator(".zauber-ws-head input.zauber-name-input").WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);

        // Contrast check: under NoPreference, motion tokens & Radzen animations are genuinely active
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.NoPreference });
        var normalTokens = await page.EvaluateAsync<JsonElement>("""
            () => {
              const s = getComputedStyle(document.documentElement);
              return {
                fast: s.getPropertyValue('--zauber-motion-fast').trim(),
                base: s.getPropertyValue('--zauber-motion-base').trim(),
                panel: s.getPropertyValue('--zauber-motion-panel').trim(),
                spin: s.getPropertyValue('--zauber-motion-spin').trim(),
                rzAll: s.getPropertyValue('--rz-transition-all').trim(),
                skelDur: s.getPropertyValue('--rz-skeleton-animation-duration').trim()
              };
            }
            """);
        Assert.Contains("120ms", normalTokens.GetProperty("fast").GetString());
        Assert.Contains("280ms", normalTokens.GetProperty("panel").GetString());
        Assert.Contains("800ms", normalTokens.GetProperty("spin").GetString());

        // Switch to ReducedMotion.Reduce
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce });

        // ZA-1551: html scroll-behavior must resolve to 'auto' (beating Radzen's :root:has(>body>*>.rz-layout) smooth scroll)
        var scrollBehavior = await page.EvaluateAsync<string>("() => getComputedStyle(document.documentElement).scrollBehavior");
        Assert.Equal("auto", scrollBehavior);

        // Check workspace + shell elements (buttons, inputs, tree nodes, tabs, workspace header)
        var workspaceOffenders = await page.EvaluateAsync<string[]>(FindActiveMotionScript);
        Assert.True(workspaceOffenders.Length == 0,
            "Admin workspace still has active transitions/animations under prefers-reduced-motion: reduce:\n" +
            string.Join("\n", workspaceOffenders));

        // Probe Radzen skeletons (default, wave shimmer, pulse), spinner (.zauber-spin), tooltip (.rz-tooltip),
        // and indeterminate progressbar under both NoPreference and Reduce
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.NoPreference });
        var probeNormal = await page.EvaluateAsync<JsonElement>("""
            () => {
              const host = document.createElement('div');
              host.id = 'zauber-motion-probe';
              host.innerHTML =
                '<span class="rz-skeleton rz-skeleton-wave zauber-skel"></span>' +
                '<span class="rz-skeleton rz-skeleton-pulse zauber-skel"></span>' +
                '<span class="zauber-spin"></span>' +
                '<div class="rz-tooltip">tip</div>' +
                '<div class="rz-progressbar rz-progressbar-indeterminate"><div class="rz-progressbar-value"></div></div>' +
                '<div dir="rtl"><div class="rz-progressbar rz-progressbar-indeterminate"><div class="rz-progressbar-value"></div></div></div>';
              document.body.appendChild(host);
              const wave = getComputedStyle(host.querySelector('.rz-skeleton-wave'));
              const spin = getComputedStyle(host.querySelector('.zauber-spin'));
              return {
                waveAnim: wave.animationName,
                waveBgImage: wave.backgroundImage,
                spinAnim: spin.animationName,
                spinDur: spin.animationDuration
              };
            }
            """);
        Assert.Equal("rz-wave", probeNormal.GetProperty("waveAnim").GetString());
        Assert.Contains("gradient", probeNormal.GetProperty("waveBgImage").GetString());
        Assert.Equal("zauber-spin", probeNormal.GetProperty("spinAnim").GetString());
        Assert.Equal("0.8s", probeNormal.GetProperty("spinDur").GetString());

        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce });
        var probeReduced = await page.EvaluateAsync<JsonElement>("""
            () => {
              const host = document.getElementById('zauber-motion-probe');
              const wave = getComputedStyle(host.querySelector('.rz-skeleton-wave'));
              const pulse = getComputedStyle(host.querySelector('.rz-skeleton-pulse'));
              const spin = getComputedStyle(host.querySelector('.zauber-spin'));
              const tip = getComputedStyle(host.querySelector('.rz-tooltip'));
              const progBefore = getComputedStyle(host.querySelector('.rz-progressbar-value'), '::before');
              const progAfter = getComputedStyle(host.querySelector('.rz-progressbar-value'), '::after');
              const rtlProgBefore = getComputedStyle(host.querySelector('[dir="rtl"] .rz-progressbar-value'), '::before');
              const rtlProgAfter = getComputedStyle(host.querySelector('[dir="rtl"] .rz-progressbar-value'), '::after');
              const result = {
                waveAnim: wave.animationName,
                waveBgImage: wave.backgroundImage,
                pulseAnim: pulse.animationName,
                spinAnim: spin.animationName,
                tipTransDur: tip.transitionDuration,
                progBeforeAnim: progBefore.animationName,
                progAfterAnim: progAfter.animationName,
                rtlProgBeforeAnim: rtlProgBefore.animationName,
                rtlProgAfterAnim: rtlProgAfter.animationName
              };
              host.remove();
              return result;
            }
            """);
        Assert.Equal("none", probeReduced.GetProperty("waveAnim").GetString());
        Assert.Equal("none", probeReduced.GetProperty("waveBgImage").GetString());
        Assert.Equal("none", probeReduced.GetProperty("pulseAnim").GetString());
        Assert.Equal("none", probeReduced.GetProperty("spinAnim").GetString());
        Assert.True(probeReduced.GetProperty("tipTransDur").GetString() is "0s" or "0s, 0s",
            $"Expected tooltip transition-duration 0s, got: {probeReduced.GetProperty("tipTransDur").GetString()}");
        Assert.Equal("none", probeReduced.GetProperty("progBeforeAnim").GetString());
        Assert.Equal("none", probeReduced.GetProperty("progAfterAnim").GetString());
        // ZA-1559: RTL progressbar indeterminate animation-name must also resolve to none
        Assert.Equal("none", probeReduced.GetProperty("rtlProgBeforeAnim").GetString());
        Assert.Equal("none", probeReduced.GetProperty("rtlProgAfterAnim").GetString());

        // Check real RadzenSwitch on Info view (Hide from navigation switch)
        await page.Locator(".zauber-viewbar").GetByRole(AriaRole.Radio, new() { Name = "Info" }).ClickAsync();
        await page.Locator(".rz-switch .rz-switch-circle").First.WaitForAsync();
        var infoOffenders = await page.EvaluateAsync<string[]>(FindActiveMotionScript);
        Assert.True(infoOffenders.Length == 0,
            "Info view (with RadzenSwitch) still has active transitions/animations under prefers-reduced-motion: reduce:\n" +
            string.Join("\n", infoOffenders));

        // 2. Side panel (Your account panel via header account menu): slide-in & scrim have 0s / none
        await page.Locator(".rz-header button[aria-haspopup=\"menu\"]").ClickAsync();
        await page.GetByRole(AriaRole.Menuitem, new() { Name = "Your account" }).ClickAsync();
        var panel = page.Locator(".side-panel .zauber-panel-sheet").Last;
        await Assertions.Expect(panel).ToBeVisibleAsync();

        var panelOffenders = await page.EvaluateAsync<string[]>(FindActiveMotionScript);
        Assert.True(panelOffenders.Length == 0,
            "Side panel still has active transitions/animations under prefers-reduced-motion: reduce:\n" +
            string.Join("\n", panelOffenders));

        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(page.Locator("[role=\"dialog\"]")).ToHaveCountAsync(0);

        // 3. Toast: trigger a real Save on Home (switch back to Content view first)
        await page.Locator(".zauber-viewbar").GetByRole(AriaRole.Radio, new() { Name = "Content" }).ClickAsync();
        await page.Locator(".zauber-ws > .zauber-footer-actions [data-zauber-save]").ClickAsync();
        var toast = page.Locator(".zauber-toast").First;
        await Assertions.Expect(toast).ToBeVisibleAsync();

        var toastOffenders = await page.EvaluateAsync<string[]>(FindActiveMotionScript);
        Assert.True(toastOffenders.Length == 0,
            "Toast state still has active transitions/animations under prefers-reduced-motion: reduce:\n" +
            string.Join("\n", toastOffenders));

        // 4. Account page (/Account/Login)
        await using var anonContext = await site.NewContextAsync(1440, 900, signedIn: false);
        var accountPage = await anonContext.NewPageAsync();
        await accountPage.GotoAsync("/Account/Login");
        await Assertions.Expect(accountPage.Locator("#email")).ToBeVisibleAsync();

        var accountOffenders = await accountPage.EvaluateAsync<string[]>(FindActiveMotionScript);
        Assert.True(accountOffenders.Length == 0,
            "Account login page still has active transitions/animations under prefers-reduced-motion: reduce:\n" +
            string.Join("\n", accountOffenders));

        // 5. Installer (fresh empty-DB host)
        var root = Path.Combine(Path.GetTempPath(), "zauber-motion-installer", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "wwwroot"));
        WebApplication? installerApp = null;
        try
        {
            await File.WriteAllTextAsync(Path.Combine(root, "appsettings.json"), "{}", Ct);
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                EnvironmentName = "Development",
                ContentRootPath = root,
                WebRootPath = Path.Combine(root, "wwwroot"),
                ApplicationName = typeof(AdminSite).Assembly.GetName().Name
            });
            builder.Configuration.Sources.Clear();
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Zauber:DatabaseProvider"] = "",
                ["Zauber:ConnectionString"] = "",
                ["Zauber:Jobs:DailyCleanup"] = "false",
                ["Zauber:Jobs:SitemapGenerator"] = "false"
            });
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.AddZauberCms();
            installerApp = builder.Build();
            installerApp.AddZauberCms<App>();
            await installerApp.StartAsync(Ct);
            var installerUrl = installerApp.Urls.First().TrimEnd('/');

            await using var instContext = await site.Browser.NewContextAsync(new BrowserNewContextOptions
            {
                BaseURL = installerUrl,
                ViewportSize = new ViewportSize { Width = 1440, Height = 900 },
                ReducedMotion = ReducedMotion.Reduce
            });
            var instPage = await instContext.NewPageAsync();
            await instPage.GotoAsync("/", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
            await Assertions.Expect(instPage.Locator("h1")).ToBeVisibleAsync();

            var installerOffenders = await instPage.EvaluateAsync<string[]>(FindActiveMotionScript);
            Assert.True(installerOffenders.Length == 0,
                "Installer still has active transitions/animations under prefers-reduced-motion: reduce:\n" +
                string.Join("\n", installerOffenders));

            // Verify installer .spin stops under Reduce and spins under NoPreference (and buttons transition only under NoPreference)
            var instReduced = await instPage.EvaluateAsync<JsonElement>("""
                () => {
                  const spin = document.querySelector('.spin') ?? (() => {
                    const s = document.createElement('span');
                    s.id = 'zauber-inst-spin-probe';
                    s.className = 'spin';
                    document.body.appendChild(s);
                    return s;
                  })();
                  const btn = document.querySelector('.btn-primary');
                  const rootStyle = getComputedStyle(document.documentElement);
                  const bodyStyle = getComputedStyle(document.body);
                  return {
                    spinAnim: getComputedStyle(spin).animationName,
                    btnTrans: btn ? getComputedStyle(btn).transitionDuration : 'missing',
                    rootMotionFast: rootStyle.getPropertyValue('--zauber-motion-fast').trim(),
                    rootMotionSpin: rootStyle.getPropertyValue('--zauber-motion-spin').trim(),
                    bodyMotionFast: bodyStyle.getPropertyValue('--zauber-motion-fast').trim(),
                    bodyMotionSpin: bodyStyle.getPropertyValue('--zauber-motion-spin').trim()
                  };
                }
                """);
            Assert.Equal("none", instReduced.GetProperty("spinAnim").GetString());
            Assert.Equal("0s", instReduced.GetProperty("btnTrans").GetString());
            // ZA-1552: Installer motion tokens must actually resolve to 0ms linear under Reduce
            Assert.Equal("0ms linear", instReduced.GetProperty("rootMotionFast").GetString());
            Assert.Equal("0ms linear", instReduced.GetProperty("rootMotionSpin").GetString());
            Assert.Equal("0ms linear", instReduced.GetProperty("bodyMotionFast").GetString());
            Assert.Equal("0ms linear", instReduced.GetProperty("bodyMotionSpin").GetString());

            await instPage.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.NoPreference });
            var instNormal = await instPage.EvaluateAsync<JsonElement>("""
                () => {
                  const spin = document.querySelector('.spin');
                  const btn = document.querySelector('.btn-primary');
                  const res = {
                    spinAnim: spin ? getComputedStyle(spin).animationName : 'missing',
                    btnTrans: btn ? getComputedStyle(btn).transitionDuration : 'missing'
                  };
                  document.getElementById('zauber-inst-spin-probe')?.remove();
                  return res;
                }
                """);
            Assert.Equal("inst-spin", instNormal.GetProperty("spinAnim").GetString());
            Assert.Contains("0.12s", instNormal.GetProperty("btnTrans").GetString());
        }
        finally
        {
            if (installerApp != null)
            {
                await installerApp.StopAsync(Ct);
                await installerApp.DisposeAsync();
            }

            SqliteConnection.ClearAllPools();
            try { Directory.Delete(root, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}
