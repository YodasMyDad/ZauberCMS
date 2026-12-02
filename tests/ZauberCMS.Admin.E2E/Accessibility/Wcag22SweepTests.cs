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
/// Full WCAG 2.2 AA sweep across the admin, account pages and installer (UI redesign R9.1; guide §9, §10):
/// <list type="bullet">
/// <item><b>Reflow at 320px (WCAG 1.4.10)</b>: zero horizontal page overflow across 22 key screens.</item>
/// <item><b>Target size (WCAG 2.5.8)</b>: ≥24×24 CSS px at desktop (1440×900) and ≥44×44 CSS px at mobile (390×844).</item>
/// <item><b>Focus not obscured (WCAG 2.4.11)</b>: Tab and Shift+Tab through scrollable workspaces, panels, account
/// and installer never land under sticky headers or footers.</item>
/// <item><b>Axe WCAG 2.2 AA</b>: zero violations across every swept screen.</item>
/// </list>
/// </summary>
public class Wcag22SweepTests(AdminSite site)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed record SweepTarget(
        string Name,
        Func<SampleSite, string> Path,
        Func<IPage, SampleSite, Task> Prepare,
        bool SignedIn = true,
        bool IsEditor = false);

    private static readonly IReadOnlyList<SweepTarget> AdminAndAccountTargets =
    [
        new("Content dashboard", _ => "/admin/content", WaitDashboardAsync),
        new("Content workspace", d => $"/admin/content/updatecontent/{d.AboutId}", WaitContentWorkspaceAsync),
        new("Info view", d => $"/admin/content/updatecontent/{d.AboutId}", async (page, _) =>
        {
            await WaitContentWorkspaceAsync(page, null!);
            await page.Locator(".zauber-viewbar").GetByRole(AriaRole.Radio, new() { Name = "Info" }).ClickAsync();
            await page.Locator("[data-zauber-info-card=history] .zauber-history").WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
        }),
        new("Home Info view", d => $"/admin/content/updatecontent/{d.HomeId}", async (page, _) =>
        {
            await WaitContentWorkspaceAsync(page, null!);
            await page.Locator(".zauber-viewbar").GetByRole(AriaRole.Radio, new() { Name = "Info" }).ClickAsync();
            await page.Locator("[data-zauber-info-card=links] .zauber-link-row").First.WaitForAsync();
            await page.Locator("[data-zauber-info-card=history] .zauber-history").WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
        }),
        new("Unpublished content list", _ => "/admin/content", async (page, _) =>
        {
            await WaitDashboardAsync(page, null!);
            await page.Locator("[data-zauber-unpublished-card]").GetByRole(AriaRole.Button, new() { Name = "Show the list" }).ClickAsync();
            await page.Locator("[data-zauber-panel] .zauber-unpub-link:visible").First.WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
        }),
        new("Block list + side panel", d => $"/admin/content/updatecontent/{d.HomeId}", async (page, _) =>
        {
            await WaitContentWorkspaceAsync(page, null!);
            var editBtn = page.Locator(".block-list-editor button[aria-label^=\"Edit \"]").First;
            await editBtn.ScrollIntoViewIfNeededAsync();
            await editBtn.ClickAsync();
            await page.Locator("[data-zauber-panel] [data-zauber-property]").First.WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
        }),
        new("Type editor", d => $"/admin/structure/updatecontentype/{d.ContentPageTypeId}", async (page, _) =>
        {
            await page.Locator(".zauber-type-prop").First.WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
        }),
        new("Media folder", d => $"/admin/media/folder/{d.ImagesFolderId}", async (page, _) =>
        {
            await page.Locator(".zauber-media-grid .zauber-mcard").First.WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
        }),
        new("Media item", d => $"/admin/media/updatemedia/{d.HeroImageId}", async (page, _) =>
        {
            await page.Locator(".zauber-ws-head .zauber-name-input").WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
        }),
        new("Global settings", _ => "/admin/settings/globalsettings", async (page, _) =>
        {
            await page.Locator(".rz-tabview").WaitForAsync();
            await page.WaitForFunctionAsync(
                "name => [...document.querySelectorAll('input')].some(i => i.value === name)", SampleSite.SiteName);
            await AdminPage.WaitForLoadedAsync(page);
        }),
        new("Languages", _ => "/admin/settings/languages", WaitListAsync),
        new("Dictionary", _ => "/admin/settings/languagedictionaries", WaitListAsync),
        new("Audit log", _ => "/admin/settings/auditlog", WaitListAsync),
        new("SEO redirects", _ => "/admin/seo/redirects", WaitListAsync),
        new("Users list", d => $"/admin/users/list/{d.EditorRoleId}", async (page, _) =>
        {
            await page.Locator(".zauber-users-table tbody tr:visible, .zauber-list-stack li:visible").First.WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
        }),
        new("User editor", d => $"/admin/users/edit/{d.EditorUserId}", async (page, _) =>
        {
            await page.Locator(".zauber-footer-actions").WaitForAsync();
            await page.WaitForFunctionAsync("() => document.querySelector('input[name=Email]')?.value?.length > 0");
            await AdminPage.WaitForLoadedAsync(page);
        }),
        new("Role editor", d => $"/admin/users/editrole/{d.EditorRoleId}", async (page, _) =>
        {
            await page.Locator(".zauber-footer-actions").WaitForAsync();
            await page.WaitForFunctionAsync("() => document.querySelector('input[name=Name]')?.value?.length > 0");
            await AdminPage.WaitForLoadedAsync(page);
        }),
        new("Recycle bin", _ => "/admin/content/recyclebin", WaitListAsync),
        new("Admin 404", _ => "/admin/content/does-not-exist", async (page, _) =>
        {
            await page.Locator(".zauber-page-state h1").WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
        }),
        new("Admin 403", _ => "/admin/settings", async (page, _) =>
        {
            await page.Locator(".zauber-page-state h1").WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
        }, SignedIn: false, IsEditor: true),
        new("Account Login", _ => "/Account/Login", async (page, _) =>
        {
            await page.Locator("#email").WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
        }, SignedIn: false),
        new("Account ForgotPassword", _ => "/Account/ForgotPassword", async (page, _) =>
        {
            await page.Locator("#email").WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
        }, SignedIn: false),
        new("Account AccessDenied", _ => "/Account/AccessDenied", async (page, _) =>
        {
            await page.Locator("h1").WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
        }, SignedIn: false)
    ];

    private static async Task WaitDashboardAsync(IPage page, SampleSite _)
    {
        await page.Locator(".zauber-page-title").First.WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
    }

    private static async Task WaitContentWorkspaceAsync(IPage page, SampleSite _)
    {
        await page.Locator(".zauber-ws-head input.zauber-name-input").WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
    }

    private static async Task WaitListAsync(IPage page, SampleSite _)
    {
        await page.Locator(".zauber-page-title").First.WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
    }

    // ---- 1. Reflow at 320px (WCAG 1.4.10) ----

    [Fact]
    public async Task Reflow_at_320px_has_no_horizontal_page_overflow()
    {
        var failures = new List<string>();

        await using var adminCtx = await site.NewContextAsync(320, 568, signedIn: true);
        await using var anonCtx = await site.NewContextAsync(320, 568, signedIn: false);
        await using var editorCtx = await site.NewContextAsync(320, 568, signedIn: false);
        var editorSignedIn = false;

        var adminPage = await adminCtx.NewPageAsync();
        var anonPage = await anonCtx.NewPageAsync();
        var editorPage = await editorCtx.NewPageAsync();

        foreach (var target in AdminAndAccountTargets)
        {
            var page = target.IsEditor ? editorPage : target.SignedIn ? adminPage : anonPage;
            if (target.IsEditor && !editorSignedIn)
            {
                await AdminPage.SignInAsync(editorPage, "erin@example.test", SampleSite.Password);
                editorSignedIn = true;
            }

            if (target.SignedIn || target.IsEditor)
            {
                await AdminPage.GotoAsync(page, target.Path(site.Data));
            }
            else
            {
                await page.GotoAsync(target.Path(site.Data));
            }

            await target.Prepare(page, site.Data);
            var overflow = await CheckReflowAsync(page, 320);
            if (overflow != null)
            {
                failures.Add($"{target.Name}: {overflow}");
            }
        }

        // Also check Installer at 320x568
        await RunWithInstallerAsync(320, 568, async instPage =>
        {
            var overflow = await CheckReflowAsync(instPage, 320);
            if (overflow != null)
            {
                failures.Add($"Installer: {overflow}");
            }
        });

        Assert.True(failures.Count == 0,
            "WCAG 1.4.10 reflow failures at 320px (horizontal page overflow):\n" + string.Join("\n", failures));
    }

    private static async Task<string?> CheckReflowAsync(IPage page, int width)
    {
        var result = await page.EvaluateAsync<JsonElement>("""
            (maxW) => {
              const docW = document.documentElement.scrollWidth;
              const bodyW = document.body ? document.body.scrollWidth : 0;
              const culprits = [];
              const inInert = el => !!el.closest('[inert], [aria-hidden="true"]');
              const isVisible = el => {
                if (inInert(el)) return false;
                const s = getComputedStyle(el);
                if (s.display === 'none' || s.visibility === 'hidden' || parseFloat(s.opacity) === 0) return false;
                const r = el.getBoundingClientRect();
                if (r.width <= 0 || r.height <= 0) return false;
                if (r.right <= 0) return false;
                return true;
              };
              const describe = el => {
                const cls = typeof el.className === 'string' ? el.className.trim().split(/\s+/).slice(0, 3).join('.') : '';
                return `${el.tagName.toLowerCase()}${cls ? '.' + cls : ''}`;
              };
              const allowedScrollerSelector = '.zauber-list-wrap, .zauber-list-table, .rz-data-grid-data, .rz-tabview-nav, pre';

              // 1. Check document/body overflow
              if (docW > maxW + 1) culprits.push(`documentElement.scrollWidth=${docW} > ${maxW}`);
              if (bodyW > maxW + 1) culprits.push(`body.scrollWidth=${bodyW} > ${maxW}`);

              // If a modal/side-panel dialog is open, inspect it; otherwise inspect the page
              const openDialogs = [...document.querySelectorAll('[role=dialog]')].filter(isVisible);
              const scope = openDialogs.length > 0 ? openDialogs[openDialogs.length - 1] : document;

              // 2. Check internal scroll/layout containers and chrome bars (ZA-1550: .rz-layout clips overflow: hidden,
              // hiding internal container overflow from documentElement.scrollWidth)
              const containers = scope.querySelectorAll(
                '.zauber-ws-scroll, .zauber-panel-body, .rz-body, .rz-header, .zauber-ws-head, .zauber-ws-foot, .zauber-footer-actions, .zauber-panel-head');
              for (const c of containers) {
                if (!isVisible(c)) continue;
                if (c.clientWidth > 0 && c.scrollWidth > c.clientWidth + 1) {
                  const cr = c.getBoundingClientRect();
                  let widest = '';
                  let maxRight = cr.right;
                  for (const child of c.querySelectorAll('*')) {
                    const cs = getComputedStyle(child);
                    if (cs.display === 'none' || cs.visibility === 'hidden') continue;
                    const r = child.getBoundingClientRect();
                    if (r.right > maxRight + 1) {
                      maxRight = r.right;
                      widest = ` [widest=${describe(child)} right=${Math.round(r.right)} w=${Math.round(r.width)}]`;
                    }
                  }
                  culprits.push(`container ${describe(c)} (scrollW=${Math.round(c.scrollWidth)}, clientW=${Math.round(c.clientWidth)})${widest}`);
                }
              }

              // 3. Check visible non-allowed elements extending past the 320px viewport
              for (const el of scope.querySelectorAll('*')) {
                if (culprits.length >= 10) break;
                if (!isVisible(el)) continue;
                if (el.classList.contains('zauber-sr-only') || el.classList.contains('rz-sr-only') || el.classList.contains('zauber-skip')) continue;
                const r = el.getBoundingClientRect();
                // Skip descendants inside intentional horizontal scroll widgets (data tables, tab strips, <pre>)
                const allowedParent = el.parentElement ? el.parentElement.closest(allowedScrollerSelector) : null;
                if (allowedParent && allowedParent.getBoundingClientRect().right <= maxW + 1) continue;
                // Skip elements clipped inside an explicitly non-scrolling decorative/truncating box only if not interactive
                if (r.right > maxW + 1) {
                  // Only report leaf/interactive or direct container culprits to keep diagnostics focused
                  const isInteractive = el.matches('a, button, input, select, textarea, [role=button], [role=link], [role=tab], [role=radio]');
                  const hasClippedOverflow = el.scrollWidth > el.clientWidth + 1;
                  if (isInteractive || el.children.length === 0 || hasClippedOverflow) {
                    culprits.push(`${describe(el)} (right=${Math.round(r.right)}, w=${Math.round(r.width)})`);
                  }
                }
              }

              return { ok: culprits.length === 0, docW, bodyW, culprits };
            }
            """, width);

        if (result.GetProperty("ok").GetBoolean())
        {
            return null;
        }

        var culprits = result.GetProperty("culprits").EnumerateArray().Select(e => e.GetString()).ToList();
        return $"docScrollWidth={result.GetProperty("docW").GetInt32()}, bodyScrollWidth={result.GetProperty("bodyW").GetInt32()} -> [{string.Join(", ", culprits)}]";
    }

    // ---- 2. Target sizes (WCAG 2.5.8): >=24px desktop, >=44px mobile ----

    [Fact]
    public async Task Target_sizes_meet_wcag_2_5_8_desktop_and_mobile()
    {
        var failures = new List<string>();

        // Desktop 1440x900: >= 24x24
        await using (var adminCtx = await site.NewContextAsync(1440, 900, signedIn: true))
        await using (var anonCtx = await site.NewContextAsync(1440, 900, signedIn: false))
        {
            var adminPage = await adminCtx.NewPageAsync();
            var anonPage = await anonCtx.NewPageAsync();

            foreach (var target in AdminAndAccountTargets.Where(t => !t.IsEditor))
            {
                var page = target.SignedIn ? adminPage : anonPage;
                if (target.SignedIn)
                {
                    await AdminPage.GotoAsync(page, target.Path(site.Data));
                }
                else
                {
                    await page.GotoAsync(target.Path(site.Data));
                }

                await target.Prepare(page, site.Data);
                var small = await FindUndersizedTargetsAsync(page, minSize: 24);
                if (small.Length > 0)
                {
                    failures.Add($"[Desktop 1440] {target.Name}:\n  " + string.Join("\n  ", small));
                }

                // ZA-1554: root "/" link in .zauber-link-row .rz-link must reserve >=24px min-width even when no domain is set
                if (target.Name == "Home Info view")
                {
                    var minW = await page.EvaluateAsync<double>("() => { const a = document.querySelector('.zauber-link-row .rz-link'); return a ? parseFloat(getComputedStyle(a).minWidth) || 0 : -1; }");
                    if (minW < 24)
                    {
                        failures.Add($"[Desktop 1440] Home Info view: .zauber-link-row .rz-link min-width={minW}px (need >=24px for root '/' URL)");
                    }
                }
            }
        }

        // Mobile 390x844: >= 44x44 across representative screens
        var mobileNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "Content dashboard", "Content workspace", "Home Info view", "Unpublished content list",
            "Block list + side panel", "Type editor", "Media folder", "Global settings", "Languages",
            "Users list", "User editor", "Recycle bin", "Account Login", "Admin 404"
        };

        await using (var adminCtx = await site.NewContextAsync(390, 844, signedIn: true))
        await using (var anonCtx = await site.NewContextAsync(390, 844, signedIn: false))
        {
            var adminPage = await adminCtx.NewPageAsync();
            var anonPage = await anonCtx.NewPageAsync();

            foreach (var target in AdminAndAccountTargets.Where(t => mobileNames.Contains(t.Name)))
            {
                var page = target.SignedIn ? adminPage : anonPage;
                if (target.SignedIn)
                {
                    await AdminPage.GotoAsync(page, target.Path(site.Data));
                }
                else
                {
                    await page.GotoAsync(target.Path(site.Data));
                }

                await target.Prepare(page, site.Data);
                var small = await FindUndersizedTargetsAsync(page, minSize: 44);
                if (small.Length > 0)
                {
                    failures.Add($"[Mobile 390] {target.Name}:\n  " + string.Join("\n  ", small));
                }

                // ZA-1553: 44px mobile hit targets on stacked list names, recycle bin links, and dashboard titles
                // must use min-height (not line-height: 44px, which inflates wrapped text and title-to-meta spacing).
                var inflatedLineHeights = await page.EvaluateAsync<string[]>("""
                    () => {
                      const sels = '.zauber-list-row-text .zauber-list-name, .zauber-list-stack .zauber-plain-button, .zauber-dash-row-name, .zauber-bin-link';
                      const bad = [];
                      for (const el of document.querySelectorAll(sels)) {
                        const s = getComputedStyle(el);
                        if (s.display === 'none' || s.visibility === 'hidden') continue;
                        const r = el.getBoundingClientRect();
                        if (r.width <= 0 || r.height <= 0) continue;
                        const lh = parseFloat(s.lineHeight);
                        if (!Number.isNaN(lh) && lh > 28) {
                          bad.push(`${el.tagName.toLowerCase()}.${el.className} line-height=${Math.round(lh)}px`);
                        }
                      }
                      return bad.slice(0, 5);
                    }
                    """);
                if (inflatedLineHeights.Length > 0)
                {
                    failures.Add($"[Mobile 390] {target.Name} inflated line-height (ZA-1553):\n  " + string.Join("\n  ", inflatedLineHeights));
                }

                if (target.Name == "Home Info view")
                {
                    var minW = await page.EvaluateAsync<double>("() => { const a = document.querySelector('.zauber-link-row .rz-link'); return a ? parseFloat(getComputedStyle(a).minWidth) || 0 : -1; }");
                    if (minW < 44)
                    {
                        failures.Add($"[Mobile 390] Home Info view: .zauber-link-row .rz-link min-width={minW}px (need >=44px for root '/' URL)");
                    }
                }
            }

            // Also verify mobile drawer open (section tiles, tree rows, row action buttons >=44x44)
            await AdminPage.GotoAsync(adminPage, "/admin/content");
            await WaitDashboardAsync(adminPage, site.Data);
            await AdminPage.OpenSidebarAsync(adminPage);
            var drawerSmall = await FindUndersizedTargetsAsync(adminPage, minSize: 44);
            if (drawerSmall.Length > 0)
            {
                failures.Add("[Mobile 390] Navigation drawer open:\n  " + string.Join("\n  ", drawerSmall));
            }
        }

        // Installer: desktop >=24px & mobile >=44px
        await RunWithInstallerAsync(1440, 900, async instPage =>
        {
            var small = await FindUndersizedTargetsAsync(instPage, minSize: 24);
            if (small.Length > 0)
            {
                failures.Add("[Desktop 1440] Installer:\n  " + string.Join("\n  ", small));
            }
        });
        await RunWithInstallerAsync(390, 844, async instPage =>
        {
            var small = await FindUndersizedTargetsAsync(instPage, minSize: 44);
            if (small.Length > 0)
            {
                failures.Add("[Mobile 390] Installer:\n  " + string.Join("\n  ", small));
            }
        });

        Assert.True(failures.Count == 0,
            "WCAG 2.5.8 target size failures:\n" + string.Join("\n", failures));
    }

    private static Task<string[]> FindUndersizedTargetsAsync(IPage page, int minSize) =>
        page.EvaluateAsync<string[]>("""
            (minPx) => {
              const sel = 'a[href], button, input:not([type=hidden]), select, textarea, [role=button], [role=link], [role=tab], [role=radio], [role=checkbox], [role=switch], [role=menuitem]';
              const offenders = [];
              const inInert = el => !!el.closest('[inert], [aria-hidden="true"]');
              const isInlineProseLink = el => {
                if (el.tagName !== 'A') return false;
                const s = getComputedStyle(el);
                if (s.display !== 'inline') return false;
                const parent = el.parentElement;
                if (!parent) return false;
                // WCAG 2.5.8 inline exception: link embedded inside a sentence/paragraph of text
                for (const node of parent.childNodes) {
                  if (node.nodeType === Node.TEXT_NODE && node.textContent.trim().length > 0) return true;
                }
                return false;
              };
              const isVisible = el => {
                if (inInert(el)) return false;
                const s = getComputedStyle(el);
                if (s.display === 'none' || s.visibility === 'hidden' || parseFloat(s.opacity) === 0) return false;
                if (el.classList.contains('zauber-sr-only') || el.classList.contains('rz-sr-only') || el.classList.contains('zauber-skip-link')) return false;
                const r = el.getBoundingClientRect();
                if (r.width <= 1 && r.height <= 1) return false;
                // Skip off-screen elements inside closed mobile drawer
                if (r.right <= 0 || r.bottom <= 0) return false;
                return true;
              };
              // If a side panel dialog is open, only inspect interactive targets inside the topmost dialog
              const dialogs = [...document.querySelectorAll('[role=dialog]')].filter(d => {
                const s = getComputedStyle(d);
                return s.display !== 'none' && s.visibility !== 'hidden' && !inInert(d);
              });
              const scope = dialogs.length > 0 ? dialogs[dialogs.length - 1] : document;

              for (const el of scope.querySelectorAll(sel)) {
                if (!isVisible(el)) continue;
                if (el.disabled || el.getAttribute('aria-disabled') === 'true') continue;
                if (el.getAttribute('tabindex') === '-1' && !el.closest('.rz-treenode-content')) continue;
                if (isInlineProseLink(el)) continue;
                // Skip Radzen hidden internal helper inputs inside checkbox/switch/radiobutton/dropdown
                if (el.classList.contains('rz-helper-hidden-accessible') || el.closest('.rz-helper-hidden-accessible')) continue;
                // Native checkbox/radio hit area includes its wrapping or associated <label> (WCAG 2.5.8)
                let rect = el.getBoundingClientRect();
                if (el.tagName === 'INPUT' && (el.type === 'checkbox' || el.type === 'radio')) {
                  const lbl = el.closest('label') || (el.id ? document.querySelector(`label[for="${CSS.escape(el.id)}"]`) : null);
                  if (lbl) {
                    const lr = lbl.getBoundingClientRect();
                    rect = { width: Math.max(rect.width, lr.width), height: Math.max(rect.height, lr.height) };
                  }
                }
                // Radzen checkbox/switch inner role box is clickable via its parent wrapper + label
                if (el.matches('.rz-chkbox-box, .rz-radiobutton-box')) {
                  const wrap = el.closest('.rz-chkbox, .rz-radiobutton, label, .zauber-check-row');
                  if (wrap) {
                    const wr = wrap.getBoundingClientRect();
                    rect = { width: Math.max(rect.width, wr.width), height: Math.max(rect.height, wr.height) };
                  }
                }
                if (rect.width < minPx - 0.5 || rect.height < minPx - 0.5) {
                  const cls = typeof el.className === 'string' ? el.className.trim().split(/\s+/).slice(0, 3).join('.') : '';
                  const label = (el.getAttribute('aria-label') || el.innerText || el.getAttribute('title') || '').trim().slice(0, 35);
                  offenders.push(`${el.tagName.toLowerCase()}${cls ? '.' + cls : ''} "${label}" = ${Math.round(rect.width)}x${Math.round(rect.height)}px (need ${minPx}x${minPx})`);
                }
              }
              return offenders.slice(0, 15);
            }
            """, minSize);

    // ---- 3. Focus not obscured (WCAG 2.4.11) ----

    [Fact]
    public async Task Focus_not_obscured_when_tabbing_scrollable_workspaces()
    {
        var failures = new List<string>();

        // Use a 1280x560 viewport so every workspace, panel, account form and installer overflows vertically and scrolls on Tab
        await using (var ctx = await site.NewContextAsync(1280, 560, signedIn: true))
        {
            var page = await ctx.NewPageAsync();

            // Content workspace (Home has long form + block list)
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{site.Data.HomeId}");
            await WaitContentWorkspaceAsync(page, site.Data);
            failures.AddRange(await SweepFocusNotObscuredAsync(page, "Content workspace", ".zauber-ws-head input.zauber-name-input", steps: 40));

            // Type editor (ContentPageType has multiple properties)
            await AdminPage.GotoAsync(page, $"/admin/structure/updatecontentype/{site.Data.ContentPageTypeId}");
            await page.Locator(".zauber-type-prop").First.WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
            failures.AddRange(await SweepFocusNotObscuredAsync(page, "Type editor", ".zauber-ws-head input.zauber-name-input", steps: 40));

            // Global settings
            await AdminPage.GotoAsync(page, "/admin/settings/globalsettings");
            await page.Locator(".rz-tabview").WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
            failures.AddRange(await SweepFocusNotObscuredAsync(page, "Global settings", ".zauber-ws-scroll input, .zauber-ws-scroll button", steps: 30));

            // Media item
            await AdminPage.GotoAsync(page, $"/admin/media/updatemedia/{site.Data.HeroImageId}");
            await page.Locator(".zauber-ws-head .zauber-name-input").WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
            failures.AddRange(await SweepFocusNotObscuredAsync(page, "Media item", ".zauber-ws-head input.zauber-name-input", steps: 25));

            // Side panel (Your account is tall and scrollable inside .zauber-panel-body)
            await page.Locator(".rz-header button[aria-haspopup=\"menu\"]").ClickAsync();
            await page.GetByRole(AriaRole.Menuitem, new() { Name = "Your account" }).ClickAsync();
            await page.Locator("[data-zauber-panel] .zauber-panel-body").WaitForAsync();
            failures.AddRange(await SweepFocusNotObscuredAsync(page, "Side panel (Your account)", "[data-zauber-panel] input", steps: 25));
            await page.Keyboard.PressAsync("Escape");
        }

        // Mobile 390x568: wrapped sticky headers/footers & scrollable side panel (ZA-1555)
        await using (var mobileCtx = await site.NewContextAsync(390, 568, signedIn: true))
        {
            var page = await mobileCtx.NewPageAsync();

            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{site.Data.HomeId}");
            await WaitContentWorkspaceAsync(page, site.Data);
            failures.AddRange(await SweepFocusNotObscuredAsync(page, "[Mobile 390] Content workspace", ".zauber-ws-head input.zauber-name-input", steps: 35));

            await page.Locator(".rz-header button[aria-haspopup=\"menu\"]").ClickAsync();
            await page.GetByRole(AriaRole.Menuitem, new() { Name = "Your account" }).ClickAsync();
            await page.Locator("[data-zauber-panel] .zauber-panel-body").WaitForAsync();
            failures.AddRange(await SweepFocusNotObscuredAsync(page, "[Mobile 390] Side panel (Your account)", "[data-zauber-panel] input", steps: 25));
            await page.Keyboard.PressAsync("Escape");
        }

        // Account Login at short height
        await using (var anonCtx = await site.NewContextAsync(1280, 420, signedIn: false))
        {
            var page = await anonCtx.NewPageAsync();
            await page.GotoAsync("/Account/Login");
            await page.Locator("#email").WaitForAsync();
            failures.AddRange(await SweepFocusNotObscuredAsync(page, "Account Login", "#email", steps: 12));
        }

        // Installer at short height
        await RunWithInstallerAsync(1280, 420, async instPage =>
        {
            failures.AddRange(await SweepFocusNotObscuredAsync(instPage, "Installer", "input, button", steps: 15));
        });

        Assert.True(failures.Count == 0,
            "WCAG 2.4.11 focus-not-obscured failures:\n" + string.Join("\n", failures));
    }

    private static async Task<List<string>> SweepFocusNotObscuredAsync(IPage page, string screen, string startSelector, int steps)
    {
        var issues = new List<string>();
        await page.Locator(startSelector).First.FocusAsync();

        // Forward Tab then Shift+Tab back up so both bottom sticky footers and top sticky headers are tested!
        var directions = new[] { ("Tab", steps), ("Shift+Tab", steps) };
        foreach (var (key, count) in directions)
        {
            for (var i = 0; i < count; i++)
            {
                await page.Keyboard.PressAsync(key);
                var issue = await page.EvaluateAsync<string?>("""
                    () => {
                      const el = document.activeElement;
                      if (!el || el === document.body || el === document.documentElement) return null;
                      const r = el.getBoundingClientRect();
                      if (r.width === 0 || r.height === 0) return null;
                      // Verify focused element is within visible viewport bounds (ZA-1555: catches off-screen focus on Account Login, Installer, and mobile)
                      const vh = window.innerHeight;
                      if (r.height <= vh) {
                        if (r.top < -1 || r.bottom > vh + 1) {
                          const cls = typeof el.className === 'string' ? el.className.trim().split(/\s+/).slice(0, 3).join('.') : '';
                          const label = (el.getAttribute('aria-label') || el.getAttribute('name') || el.innerText || '').trim().slice(0, 30);
                          return `${el.tagName.toLowerCase()}${cls ? '.' + cls : ''} "${label}" outside viewport bounds (y=${Math.round(r.top)}..${Math.round(r.bottom)}, vh=${vh})`;
                        }
                      } else if (r.bottom <= 0 || r.top >= vh) {
                        const cls = typeof el.className === 'string' ? el.className.trim().split(/\s+/).slice(0, 3).join('.') : '';
                        return `${el.tagName.toLowerCase()}${cls ? '.' + cls : ''} completely off-screen (y=${Math.round(r.top)}..${Math.round(r.bottom)}, vh=${vh})`;
                      }
                      // Sticky/fixed chrome bars and toasts that could cover focused content (ZA-1555)
                      const bars = document.querySelectorAll('.rz-header, .zauber-ws-head, .zauber-panel-head, .zauber-footer-actions, .zauber-toasts, .zauber-toast, #blazor-error-ui');
                      for (const bar of bars) {
                        if (bar === el || bar.contains(el)) continue;
                        const bs = getComputedStyle(bar);
                        if (bs.display === 'none' || bs.visibility === 'hidden' || parseFloat(bs.opacity) === 0) continue;
                        // Only check bars in the same dialog/document scope
                        const elDialog = el.closest('[role=dialog]');
                        const barDialog = bar.closest('[role=dialog]');
                        if (elDialog !== barDialog) continue;
                        const br = bar.getBoundingClientRect();
                        if (br.width === 0 || br.height === 0) continue;
                        const overlapX = Math.min(r.right, br.right) - Math.max(r.left, br.left);
                        const overlapY = Math.min(r.bottom, br.bottom) - Math.max(r.top, br.top);
                        // Allow 1px hairline border rounding; confirm the bar actually paints ABOVE the focused element
                        // (e.g. skip-link floats above .rz-header at z-skip and is NOT obscured by it)
                        if (overlapX > 2 && overlapY > 2) {
                          const cx = Math.max(r.left, br.left) + overlapX / 2;
                          const cy = Math.max(r.top, br.top) + overlapY / 2;
                          const stack = document.elementsFromPoint(cx, cy);
                          const barIdx = stack.findIndex(n => n === bar || bar.contains(n));
                          const elIdx = stack.findIndex(n => n === el || el.contains(n));
                          if (barIdx !== -1 && (elIdx === -1 || barIdx < elIdx)) {
                            const cls = typeof el.className === 'string' ? el.className.trim().split(/\s+/).slice(0, 3).join('.') : '';
                            const bcls = typeof bar.className === 'string' ? bar.className.trim().split(/\s+/).slice(0, 2).join('.') : '';
                            const label = (el.getAttribute('aria-label') || el.getAttribute('name') || el.innerText || '').trim().slice(0, 30);
                            return `${el.tagName.toLowerCase()}${cls ? '.' + cls : ''} "${label}" (y=${Math.round(r.top)}..${Math.round(r.bottom)}) obscured by .${bcls} (y=${Math.round(br.top)}..${Math.round(br.bottom)}) by ${Math.round(overlapY)}px`;
                          }
                        }
                      }
                      return null;
                    }
                    """);
                if (issue != null)
                {
                    issues.Add($"{screen} [{key} #{i + 1}]: {issue}");
                    break; // one representative failure per direction per screen keeps output crisp
                }
            }
        }

        return issues;
    }

    // ---- 4. Axe WCAG 2.2 AA sweep across all screens ----

    [Fact]
    public async Task Axe_wcag22_aa_has_zero_violations_across_sweep_screens()
    {
        var failures = new List<string>();

        foreach (var dark in new[] { false, true })
        {
            var theme = dark ? "dark" : "light";
            await using var adminCtx = await site.NewContextAsync(1440, 900, signedIn: true, dark: dark);
            await using var anonCtx = await site.NewContextAsync(1440, 900, signedIn: false, dark: dark);
            await using var editorCtx = await site.NewContextAsync(1440, 900, signedIn: false, dark: dark);
            var editorSignedIn = false;

            var adminPage = await adminCtx.NewPageAsync();
            var anonPage = await anonCtx.NewPageAsync();
            var editorPage = await editorCtx.NewPageAsync();

            foreach (var target in AdminAndAccountTargets)
            {
                var page = target.IsEditor ? editorPage : target.SignedIn ? adminPage : anonPage;
                if (target.IsEditor && !editorSignedIn)
                {
                    await AdminPage.SignInAsync(editorPage, "erin@example.test", SampleSite.Password);
                    editorSignedIn = true;
                }

                if (target.SignedIn || target.IsEditor)
                {
                    await AdminPage.GotoAsync(page, target.Path(site.Data));
                }
                else
                {
                    await page.GotoAsync(target.Path(site.Data));
                }

                await target.Prepare(page, site.Data);
                var violations = await AxeReport.RunAsync(page);
                if (violations.Count > 0)
                {
                    failures.Add($"[{theme}] {target.Name}: " + string.Join("; ", violations.Select(v =>
                        $"{v.Rule} ({v.Impact}): {v.Help} [{string.Join(" | ", v.Nodes.Take(3).Select(n => n.Target))}]")));
                }
            }
        }

        await RunWithInstallerAsync(1440, 900, async instPage =>
        {
            var violations = await AxeReport.RunAsync(instPage);
            if (violations.Count > 0)
            {
                failures.Add("Installer: " + string.Join("; ", violations.Select(v =>
                    $"{v.Rule} ({v.Impact}): {v.Help} [{string.Join(" | ", v.Nodes.Take(3).Select(n => n.Target))}]")));
            }
        });

        Assert.True(failures.Count == 0,
            "Axe WCAG 2.2 AA violations:\n" + string.Join("\n", failures));
    }

    // ---- Helper: isolated empty-DB installer host ----

    private async Task RunWithInstallerAsync(int width, int height, Func<IPage, Task> check)
    {
        var root = Path.Combine(Path.GetTempPath(), "zauber-wcag-installer", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "wwwroot"));
        WebApplication? app = null;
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
            app = builder.Build();
            app.AddZauberCms<App>();
            await app.StartAsync(Ct);
            var url = app.Urls.First().TrimEnd('/');

            await using var context = await site.Browser.NewContextAsync(new BrowserNewContextOptions
            {
                BaseURL = url,
                ViewportSize = new ViewportSize { Width = width, Height = height },
                ReducedMotion = ReducedMotion.Reduce
            });
            var page = await context.NewPageAsync();
            await page.GotoAsync("/", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
            await page.Locator("h1").WaitForAsync();
            await check(page);
        }
        finally
        {
            if (app != null)
            {
                await app.StopAsync(Ct);
                await app.DisposeAsync();
            }

            SqliteConnection.ClearAllPools();
            try { Directory.Delete(root, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}
