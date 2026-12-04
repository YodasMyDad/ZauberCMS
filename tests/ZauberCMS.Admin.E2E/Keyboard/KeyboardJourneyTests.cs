using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Core.Data.Interfaces;
using ZauberCMS.Core.Extensions;

namespace ZauberCMS.Admin.E2E.Keyboard;

/// <summary>
/// End-to-end keyboard-only journeys (UI redesign R9.1; guide §9, §14.2):
/// <list type="number">
/// <item><b>Shell journey</b>: skip link → sections → tree → Shift+F10 menu → Escape focus return (+ Ctrl+[ sidebar toggle).</item>
/// <item><b>Workspace journey</b>: name → tabs → fields → Ctrl+S → publish menu (Alt+ArrowDown / Escape focus return) → side panel open &amp; Escape focus return.</item>
/// <item><b>Settings form journey</b>: Global settings tabs, fields, Ctrl+S save with focus preserved.</item>
/// </list>
/// Every Tab asserts focus moves (zero keyboard traps) and key stops assert a visible focus ring.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class KeyboardJourneyTests(AdminSite site)
{
    private static async Task TabUntilAsync(IPage page, string predicate, int presses = 45)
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
                "A Tab left focus where it was (keyboard trap): " +
                await page.EvaluateAsync<string>("() => document.activeElement?.outerHTML?.slice(0, 140) ?? 'none'"));
        }

        Assert.True(await page.EvaluateAsync<bool>(predicate),
            $"Not reached by Tab ({presses} presses): {predicate}. Active: " +
            await page.EvaluateAsync<string>("() => document.activeElement?.outerHTML?.slice(0, 140) ?? 'none'"));
    }

    private static async Task AssertFocusVisibleAsync(IPage page, string what)
    {
        var result = await page.EvaluateAsync<JsonElement>(
            """
            () => {
                const el = document.activeElement;
                if (!el || el === document.body || el === document.documentElement) {
                    return { ok: false, reason: 'activeElement is body/document' };
                }
                // Tree draws its focus ring on the active descendant row (.rz-treenode-content.rz-state-focused)
                let target = el;
                if (el.getAttribute('role') === 'tree') {
                    const activeId = el.getAttribute('aria-activedescendant');
                    target = (activeId ? document.getElementById(activeId) : el.querySelector('.rz-state-focused')) ?? el;
                }
                const readIndicator = e => {
                    const s = getComputedStyle(e);
                    const ow = parseFloat(s.outlineWidth) || 0;
                    const oc = s.outlineColor || '';
                    const outlineVisible = s.outlineStyle !== 'none' && ow >= 2 && oc !== 'rgba(0, 0, 0, 0)' && oc !== 'transparent';
                    return {
                        outlineVisible,
                        outline: `${s.outlineWidth} ${s.outlineStyle} ${s.outlineColor}`,
                        boxShadow: s.boxShadow || 'none'
                    };
                };
                const focused = readIndicator(target);
                if (focused.outlineVisible) {
                    return { ok: true, reason: '' };
                }
                // ZA-1557: when focus is indicated via box-shadow (e.g. inputs) instead of a >=2px outline,
                // verify the box-shadow actually changes between focused and blurred states (no resting-shadow false positives).
                if (target === el && focused.boxShadow !== 'none') {
                    el.blur();
                    const blurred = readIndicator(el);
                    el.focus({ preventScroll: true });
                    if (blurred.boxShadow !== focused.boxShadow) {
                        return { ok: true, reason: '' };
                    }
                }
                const cls = typeof target.className === 'string' ? target.className.trim().split(/\s+/).slice(0, 3).join('.') : '';
                return { ok: false, reason: `${target.tagName.toLowerCase()}${cls ? '.' + cls : ''} outline="${focused.outline}" boxShadow="${focused.boxShadow}"` };
            }
            """);
        Assert.True(result.GetProperty("ok").GetBoolean(),
            $"Expected visible focus indicator on {what} ({result.GetProperty("reason").GetString()})");
    }

    [Fact]
    public async Task Shell_journey_skip_link_sections_tree_and_menu()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await SidebarTree.Row(page, site.Data.HomeId).WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);

        // 1. First Tab reaches the skip link ("Skip to content"), visible on focus; Enter moves focus to main
        await page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(page.Locator("a.zauber-skip")).ToBeFocusedAsync();
        await Assertions.Expect(page.Locator("a.zauber-skip")).ToBeVisibleAsync();
        await AssertFocusVisibleAsync(page, "Skip to content link");

        await page.Keyboard.PressAsync("Enter");
        await page.WaitForFunctionAsync(
            "() => { const m = document.querySelector('main, [role=main]'); return !!m && (document.activeElement === m || m.contains(document.activeElement)); }");

        // 2. Reload to walk from the header: section links -> tree
        await AdminPage.GotoAsync(page, "/admin/content");
        await SidebarTree.Row(page, site.Data.HomeId).WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);

        await TabUntilAsync(page,
            "() => document.activeElement?.tagName === 'A' && document.activeElement?.getAttribute('aria-current') === 'page' && !!document.activeElement?.closest('nav[aria-label=\"Sections\"]')");
        await AssertFocusVisibleAsync(page, "Active Content section link");

        // Tab through the remaining section links to Media, press Enter to switch section, then back to Content
        await TabUntilAsync(page,
            "() => document.activeElement?.tagName === 'A' && (document.activeElement?.innerText || '').trim() === 'Media'",
            presses: 8);
        await AssertFocusVisibleAsync(page, "Media section link");
        await page.Keyboard.PressAsync("Enter");
        await AdminPage.WaitForUrlAsync(page, u => new Uri(u).AbsolutePath.StartsWith("/admin/media", StringComparison.Ordinal));
        await Assertions.Expect(page.Locator("#zauber-drawer")).ToHaveAttributeAsync("aria-label", "Media tree");
        await AdminPage.WaitForLoadedAsync(page);

        // ZA-1557: on navigation, focus moves to the new view's heading/main (guide §9); then return to header to Tab back to Content
        await page.WaitForFunctionAsync(
            "() => { const m = document.querySelector('main, [role=main]'); return !!m && (document.activeElement === m || m.contains(document.activeElement)); }");
        await page.Locator(".rz-header .zauber-brand").FocusAsync();
        await TabUntilAsync(page,
            "() => document.activeElement?.tagName === 'A' && (document.activeElement?.innerText || '').trim() === 'Content'",
            presses: 8);
        await page.Keyboard.PressAsync("Enter");
        await AdminPage.WaitForUrlAsync(page, u => new Uri(u).AbsolutePath.StartsWith("/admin/content", StringComparison.Ordinal));
        await Assertions.Expect(page.Locator("#zauber-drawer")).ToHaveAttributeAsync("aria-label", "Content tree");
        await SidebarTree.Row(page, site.Data.HomeId).WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);

        // 3. Return to header, Tab into the Content tree, arrow to a node, open its actions menu with Shift+F10, arrow inside, Escape returns focus to tree
        await page.Locator(".rz-header .zauber-brand").FocusAsync();
        await TabUntilAsync(page,
            "() => document.activeElement?.getAttribute('role') === 'tree' && !!document.activeElement?.closest('.rz-sidebar')",
            presses: 25);
        await AssertFocusVisibleAsync(page, "Content tree");

        var activeBefore = await page.EvaluateAsync<string>(
            "() => document.querySelector('.rz-sidebar [role=tree]')?.getAttribute('aria-activedescendant') ?? ''");
        await page.Keyboard.PressAsync("ArrowDown");
        await page.WaitForFunctionAsync(
            "b => { const t = document.querySelector('.rz-sidebar [role=tree]'); const id = t?.getAttribute('aria-activedescendant') ?? ''; const el = id ? document.getElementById(id) : null; return id !== '' && id !== b && !!el && !!el.querySelector('.zauber-tree-name'); }",
            activeBefore);

        await page.Keyboard.PressAsync("Shift+F10");
        var menu = SidebarTree.Menu(page);
        await menu.WaitForAsync();
        await page.WaitForFunctionAsync("() => !!document.activeElement?.closest('.rz-context-menu')");

        // ZA-1557: verify ArrowDown actually changes the active menu item in the tree context menu
        const string activeTreeMenuItem = "(() => document.activeElement?.closest('.rz-menu')?.getAttribute('aria-activedescendant') ?? null)()";
        await page.WaitForFunctionAsync(activeTreeMenuItem + " != null");
        var treeMenuBefore = await page.EvaluateAsync<string?>(activeTreeMenuItem);
        await page.Keyboard.PressAsync("ArrowDown");
        await page.WaitForFunctionAsync($"b => ({activeTreeMenuItem}) != null && ({activeTreeMenuItem}) !== b", treeMenuBefore);
        Assert.True(await page.EvaluateAsync<bool>("() => !!document.activeElement?.closest('.rz-context-menu')"));

        await page.Keyboard.PressAsync("Escape");
        await menu.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
        await page.WaitForFunctionAsync(
            "() => { const t = document.querySelector('.rz-sidebar [role=tree]'); return !!t && (document.activeElement === t || t.contains(document.activeElement)); }");

        // 4. Ctrl+[ collapses and re-expands the sidebar
        await page.Keyboard.PressAsync("Control+BracketLeft");
        await page.WaitForFunctionAsync("() => document.querySelector('.rz-sidebar')?.getBoundingClientRect().width <= 60");
        await page.Keyboard.PressAsync("Control+BracketLeft");
        await page.WaitForFunctionAsync("() => document.querySelector('.rz-sidebar')?.getBoundingClientRect().width > 120");
        await AdminPage.AssertNoErrorAsync(page);
    }

    [Fact]
    public async Task Workspace_journey_name_tabs_fields_ctrl_s_publish_menu_and_side_panel()
    {
        const string initialName = "Keyboard journey page";
        var created = await site.Data.CreatePageAsync(initialName, site.Data.LegalId, published: true);
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{created.Id}");
            await page.Locator(".zauber-ws-head input.zauber-name-input").WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);

            // 1. Name input: focus via Tab from workspace Back button, verify visible ring, edit name
            await page.Locator(".zauber-ws-head .rz-button").First.FocusAsync();
            await TabUntilAsync(page, "() => document.activeElement?.classList?.contains('zauber-name-input') === true", presses: 5);
            await AssertFocusVisibleAsync(page, "Workspace name input");
            await page.Keyboard.PressAsync("Control+a");
            await page.Keyboard.TypeAsync(initialName + " edited");

            // 2. Tab to content-type tabs (tablist), navigate tabs with ArrowRight/ArrowLeft + Enter
            await TabUntilAsync(page,
                "() => document.activeElement?.getAttribute('role') === 'tablist' && !!document.activeElement?.closest('.zauber-ws-tabs')",
                presses: 15);
            await AssertFocusVisibleAsync(page, "Content workspace tablist");

            var tabs = page.Locator(".zauber-ws-tabs [role=tab]");
            if (await tabs.CountAsync() > 1)
            {
                await page.Keyboard.PressAsync("ArrowRight");
                await page.Keyboard.PressAsync("Enter");
                await Assertions.Expect(tabs.Nth(1)).ToHaveAttributeAsync("aria-selected", "true");

                await page.Keyboard.PressAsync("ArrowLeft");
                await page.Keyboard.PressAsync("Enter");
                await Assertions.Expect(tabs.First).ToHaveAttributeAsync("aria-selected", "true");
            }

            // 3. Tab into first property field, type value, press Ctrl+S -> saves and keeps focus on the field
            await TabUntilAsync(page,
                "() => !!document.activeElement?.closest('.zauber-ws-scroll [role=tabpanel]') && document.activeElement?.tagName === 'INPUT'",
                presses: 15);
            await AssertFocusVisibleAsync(page, "First content property input");
            await page.Keyboard.PressAsync("Control+a");
            await page.Keyboard.TypeAsync("Saved via keyboard journey");

            await page.Keyboard.PressAsync("Control+s");
            var saveBtn = page.Locator(".zauber-ws > .zauber-footer-actions [data-zauber-save]");
            await Assertions.Expect(saveBtn).ToHaveAccessibleNameAsync("Saved");
            // ContentEditor redraws its fields on save (ZA-821) and AdminFooterActions.keepFocus restores focus to the
            // field in the same slot: verify the active element is that input with the saved value.
            await page.WaitForFunctionAsync(
                "() => document.activeElement?.tagName === 'INPUT' && document.activeElement?.value === 'Saved via keyboard journey'");

            // 4. Tab to Publish menu toggle (Alt+ArrowDown on Save and publish or Enter on toggle), open menu, Escape returns focus
            var publishToggle = page.Locator(".zauber-ws > .zauber-footer-actions .zauber-publish-toggle");
            await TabUntilAsync(page,
                "() => document.activeElement?.classList?.contains('zauber-publish-main') === true || document.activeElement?.classList?.contains('zauber-publish-toggle') === true",
                presses: 45);
            await AssertFocusVisibleAsync(page, "Save and publish control");

            if (await page.EvaluateAsync<bool>("() => document.activeElement?.classList?.contains('zauber-publish-main') === true"))
            {
                await page.Keyboard.PressAsync("Alt+ArrowDown");
            }
            else
            {
                await page.Keyboard.PressAsync("Enter");
            }

            var publishMenu = page.Locator(".zauber-ws > .zauber-footer-actions .zauber-publish-menu");
            await Assertions.Expect(publishMenu).ToBeVisibleAsync();
            await page.WaitForFunctionAsync("() => !!document.activeElement?.closest('.zauber-publish-menu [role=menuitem]')");
            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(publishMenu).ToHaveCountAsync(0);
            await page.WaitForFunctionAsync(
                "() => document.activeElement?.classList?.contains('zauber-publish-toggle') === true || document.activeElement?.classList?.contains('zauber-publish-main') === true");

            // 5. Open a side panel from Actions menu by keyboard (ArrowDown to "Copy…" -> Enter) -> focus moves into panel -> Escape returns focus to Actions button
            var actionsBtn = page.Locator(".zauber-ws-head [data-zauber-actions]").First;
            await actionsBtn.FocusAsync();
            await AssertFocusVisibleAsync(page, "Workspace Actions button");
            await page.Keyboard.PressAsync("ArrowDown");
            var actionsMenu = page.Locator(".rz-context-menu .zauber-action-menu:visible").First;
            await Assertions.Expect(actionsMenu).ToBeVisibleAsync();
            const string activeMenuItem = "(() => document.activeElement?.closest('.rz-menu')?.getAttribute('aria-activedescendant') ?? null)()";
            await page.WaitForFunctionAsync(activeMenuItem + " != null");

            // Arrow down through the menu until aria-activedescendant is "Copy…"
            var reachedCopy = false;
            for (var i = 0; i < 12; i++)
            {
                if (await page.EvaluateAsync<bool>(
                        "() => { const m = document.activeElement?.closest('.rz-menu'); const id = m?.getAttribute('aria-activedescendant'); const item = id ? document.getElementById(id) : null; const label = item?.querySelector('.rz-navigation-item-text')?.textContent?.trim() ?? ''; return label.startsWith('Copy'); }"))
                {
                    reachedCopy = true;
                    break;
                }

                var beforeItem = await page.EvaluateAsync<string?>(activeMenuItem);
                await page.Keyboard.PressAsync("ArrowDown");
                await page.WaitForFunctionAsync($"b => ({activeMenuItem}) !== b", beforeItem);
            }

            Assert.True(reachedCopy, "Expected to reach 'Copy…' in Actions menu using ArrowDown");
            await page.Keyboard.PressAsync("Enter");

            var panel = page.Locator("[role=\"dialog\"]").Last;
            await Assertions.Expect(panel).ToBeVisibleAsync();
            await page.WaitForFunctionAsync(
                "() => { const d = document.querySelector('[role=dialog]'); return !!d && d.contains(document.activeElement); }");

            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(page.Locator("[role=\"dialog\"]")).ToHaveCountAsync(0);
            await Assertions.Expect(actionsBtn).ToBeFocusedAsync();
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(created.Id);
        }
    }

    [Fact]
    public async Task Settings_form_journey_tabs_fields_and_ctrl_s()
    {
        var originalSettings = await site.Data.AsAdministratorAsync(sp =>
            sp.GetRequiredService<IDataService>().GetGlobalSettings());
        var originalSiteName = originalSettings.SiteName;
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/settings/globalsettings");
            await page.Locator(".rz-tabview").WaitForAsync();
            await page.WaitForFunctionAsync(
                "name => [...document.querySelectorAll('input')].some(i => i.value === name)", SampleSite.SiteName);
            await AdminPage.WaitForLoadedAsync(page);

            // 1. Tab to Global settings header tabs and switch General -> Media -> Identity -> General by keyboard (ZA-1557: no non-focusable .zauber-ws-head FocusAsync)
            await TabUntilAsync(page,
                "() => document.activeElement?.getAttribute('role') === 'tablist' && !!document.activeElement?.closest('.zauber-ws-tabs')",
                presses: 25);
            await AssertFocusVisibleAsync(page, "Global settings tablist");

            var tabs = page.Locator(".zauber-ws-tabs [role=tab]");
            await page.Keyboard.PressAsync("ArrowRight");
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(tabs.Nth(1)).ToHaveAttributeAsync("aria-selected", "true");

            await page.Keyboard.PressAsync("ArrowRight");
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(tabs.Nth(2)).ToHaveAttributeAsync("aria-selected", "true");

            await page.Keyboard.PressAsync("ArrowLeft");
            await page.Keyboard.PressAsync("ArrowLeft");
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(tabs.First).ToHaveAttributeAsync("aria-selected", "true");

            // 2. Tab to Site name input, edit value, press Ctrl+S -> saves and keeps focus on the input
            await TabUntilAsync(page, "() => document.activeElement?.getAttribute('name') === 'globalSettingsSiteName'", presses: 15);
            await AssertFocusVisibleAsync(page, "Global settings Site name input");
            var editedName = originalSiteName + " kbd";
            await page.Keyboard.PressAsync("Control+a");
            await page.Keyboard.TypeAsync(editedName);

            await page.Keyboard.PressAsync("Control+s");
            var toast = page.Locator(".zauber-toasts .zauber-toast-title").Filter(new() { HasText = "Global settings saved" });
            await Assertions.Expect(toast).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator("input[name=globalSettingsSiteName]")).ToBeFocusedAsync();

            var updated = await site.Data.AsAdministratorAsync(sp =>
                sp.GetRequiredService<IDataService>().GetGlobalSettings());
            Assert.Equal(editedName, updated.SiteName);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            var current = await site.Data.AsAdministratorAsync(sp =>
                sp.GetRequiredService<IDataService>().GetGlobalSettings());
            if (current.SiteName != originalSiteName)
            {
                current.SiteName = originalSiteName;
                await site.Data.AsAdministratorAsync(sp =>
                    sp.GetRequiredService<IDataService>().SaveGlobalSettings(current));
            }
        }
    }
}
