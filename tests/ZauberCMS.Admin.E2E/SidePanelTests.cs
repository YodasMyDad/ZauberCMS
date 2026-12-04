using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;

namespace ZauberCMS.Admin.E2E;

/// <summary>
/// The one side-panel shell (UI redesign R3.1, UI guide §6.6, mock-ups K04: <c>screens-05-12/s05-*</c>). Every panel
/// has one width, <c>min(size-panel, window − space-10)</c>; a panel opened over another stacks, the one under it
/// moving 64px left a level with its edge as a peek (level and name, back to it), at most three and only those that
/// fit; the focus moves into the top panel, stays there, and goes back to what opened a panel when it closes. The
/// stack is Home's blocks, nested three deep (Welcome › Our approach › Level three text), each opened in its panel.
/// </summary>
public class SidePanelTests(AdminSite site)
{
    // The panels' dialogs, the first one opened first; their sheets (the part that moves) and peeks
    private const string Dialogs = "[data-zauber-panel]";
    private const string Sheets = ".bm-container.side-panel .zauber-panel-sheet";
    private const string Peeks = ".zauber-panel-peek";

    // Where the focus is: the index of the panel holding it (in opening order), -1 when it is on the page
    private const string FocusedPanel =
        "() => { const panels = [...document.querySelectorAll('[data-zauber-panel]')]; " +
        "const a = document.activeElement; return a ? panels.indexOf(a.closest('[data-zauber-panel]')) : -1; }";

    private static Task FocusInPanelAsync(IPage page, int panel) =>
        page.WaitForFunctionAsync($"panel => ({FocusedPanel})() === panel", panel);

    [Fact]
    public async Task Stacked_panels_trap_and_return_focus()
    {
        var logMark = SiteLog.Instance.Mark();
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await HomeAsync(context);

        // The page's block opens its panel from the keyboard; the focus moves into it
        var welcome = PageEditButton(page);
        var welcomeLabel = await welcome.GetAttributeAsync("aria-label");
        await OpenWithKeyboardAsync(page, welcome, level: 1);
        await FocusInPanelAsync(page, 0);

        // Its nested block opens a second panel over it; the focus moves into that one
        var approach = PanelEditButton(page, 0);
        var approachLabel = await approach.GetAttributeAsync("aria-label");
        await OpenWithKeyboardAsync(page, approach, level: 2);
        await FocusInPanelAsync(page, 1);

        // The panel under it is inert: nothing in it can take the focus or a click
        Assert.True(await page.Locator(".zauber-panel-frame").Nth(0).EvaluateAsync<bool>("f => f.inert"));
        Assert.False(await page.Locator(".zauber-panel-frame").Nth(1).EvaluateAsync<bool>("f => f.inert"));

        // Tab and Shift+Tab go round the top panel and never leave it
        for (var i = 0; i < 40; i++)
        {
            await page.Keyboard.PressAsync("Tab");
            Assert.Equal(1, await page.EvaluateAsync<int>(FocusedPanel));
        }

        for (var i = 0; i < 15; i++)
        {
            await page.Keyboard.PressAsync("Shift+Tab");
            Assert.Equal(1, await page.EvaluateAsync<int>(FocusedPanel));
        }

        // Back (R4.4; the × closes every block panel), the focus goes back to what opened it, in the panel under it,
        // which is no longer inert
        await TopDialog(page).GetByRole(AriaRole.Button, new() { Name = "Back to the level above, keeping changes", Exact = true }).ClickAsync();
        await Assertions.Expect(page.Locator(Dialogs)).ToHaveCountAsync(1);
        await page.WaitForFunctionAsync("label => document.activeElement?.getAttribute('aria-label') === label", approachLabel);
        Assert.False(await page.Locator(".zauber-panel-frame").EvaluateAsync<bool>("f => f.inert"));

        // Escape (on a button: a field keeps its Escape) closes the top panel only, and the focus is back on the page
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(page.Locator(Dialogs)).ToHaveCountAsync(0);
        await page.WaitForFunctionAsync("label => document.activeElement?.getAttribute('aria-label') === label", welcomeLabel);

        await AdminPage.AssertNoErrorAsync(page);
        var logged = SiteLog.Instance.ErrorsSince(logMark);
        Assert.True(logged.Count == 0, "The site logged errors:\n" + string.Join("\n", logged));
    }

    // ZA-740: the panel's keys and focus came with a call the server sends a round trip after the panel is drawn
    // (panelOpened): an Escape in between was lost, so the panel stayed open, and the focus stayed on the page. The
    // round trip is held here until after the Escape.
    [Fact]
    public async Task ZA740_Escape_as_soon_as_the_panel_is_drawn_closes_it()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        var held = new HeldFrames("panelOpened");
        await page.RouteWebSocketAsync(new System.Text.RegularExpressions.Regex("/_blazor"), held.Route);
        await HomeAsync(page);

        var welcome = PageEditButton(page);
        var welcomeLabel = await welcome.GetAttributeAsync("aria-label");
        await welcome.FocusAsync();
        held.Reset();
        await page.Keyboard.PressAsync("Enter");
        await held.Holding.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);

        // Drawn, and not handed over yet: the focus is in it, and Escape closes it once the server hears
        await Assertions.Expect(page.Locator(Dialogs)).ToHaveCountAsync(1);
        await page.WaitForFunctionAsync($"() => ({FocusedPanel})() === 0", null, new() { Timeout = 5_000 });
        await page.Keyboard.PressAsync("Escape");
        held.Release();
        await Assertions.Expect(page.Locator(Dialogs)).ToHaveCountAsync(0);
        await page.WaitForFunctionAsync("label => document.activeElement?.getAttribute('aria-label') === label", welcomeLabel);
        await AdminPage.AssertNoErrorAsync(page);
    }

    // ZA-740: a panel opened before the server had the panels' script (a page used as it loads, on a slow connection)
    // never took the focus or Escape, and its close left the focus on the page: the calls made without it were
    // dropped. The script is held here until the panel is drawn.
    [Fact]
    public async Task ZA740_a_panel_opened_before_its_script_came_still_takes_the_focus_and_Escape()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await page.RouteAsync(url => IsPanelsScript(url), async route =>
        {
            await release.Task;
            await route.ContinueAsync();
        });
        await HomeAsync(page);

        var welcome = PageEditButton(page);
        var welcomeLabel = await welcome.GetAttributeAsync("aria-label");
        await welcome.FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await PanelOpenedAsync(page, level: 1);

        release.SetResult();
        await page.WaitForFunctionAsync($"() => ({FocusedPanel})() === 0", null, new() { Timeout = 5_000 });
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(page.Locator(Dialogs)).ToHaveCountAsync(0);
        await page.WaitForFunctionAsync("label => document.activeElement?.getAttribute('aria-label') === label", welcomeLabel);
        await AdminPage.AssertNoErrorAsync(page);
    }

    // Regression: Radzen's asynchronous restoreContextMenuFocus arriving after a panel opened from a context menu
    // (and after panelOpened cleared holdFocusUntilHandedOver) must not steal focus back to the menu trigger behind
    // the panel, while dismissing a menu without opening a panel still restores focus to its trigger.
    [Fact]
    public async Task Late_context_menu_focus_restore_does_not_steal_focus_from_side_panel()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/structure");

        var actionsBtn = page.Locator(".rz-sidebar button[aria-label=\"Actions for Content types\"]");
        await actionsBtn.FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await Trees.SidebarTree.CloseMenuAsync(page);
        await Assertions.Expect(actionsBtn).ToBeFocusedAsync();

        await actionsBtn.ClickAsync();
        await Trees.SidebarTree.ChooseAsync(page, "Import…");
        var panel = await Trees.SidebarTree.PanelAsync(page);
        await page.WaitForFunctionAsync("() => !!document.activeElement?.closest('[data-zauber-panel]')");

        // Simulate a late Radzen.restoreContextMenuFocus arriving after panelOpened has finished.
        await page.EvaluateAsync("""
            () => {
                const btn = document.querySelector('.rz-sidebar button[aria-label="Actions for Content types"]');
                window.Radzen['late-menu-testcontextMenuInvoker'] = btn;
                window.Radzen.restoreContextMenuFocus('late-menu-test');
            }
            """);

        Assert.True(await page.EvaluateAsync<bool>("() => !!document.activeElement?.closest('[data-zauber-panel]')"),
            "Late Radzen.restoreContextMenuFocus stole focus out of the open side panel.");
        Assert.True(await page.EvaluateAsync<bool>("() => window.Radzen['late-menu-testcontextMenuInvoker'] === null"));

        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(page.Locator(Dialogs)).ToHaveCountAsync(0);
        await Assertions.Expect(actionsBtn).ToBeFocusedAsync();
        await AdminPage.AssertNoErrorAsync(page);
    }

    // Regression: when a confirm dialog's child OnAfterRenderAsync focuses its Stay/Cancel button before
    // Radzen.openDialog captures document.activeElement, Escape must still restore focus to the opener button even
    // before the secondary trapCloseAllDialog script round-trip finishes.
    [Fact]
    public async Task Confirm_dialog_restores_opener_focus_when_child_focuses_before_openDialog()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        var held = new HeldFrames("trapCloseAllDialog");
        await page.RouteWebSocketAsync(new System.Text.RegularExpressions.Regex("/_blazor"), held.Route);
        await HomeAsync(page);

        await OpenWithKeyboardAsync(page, PageEditButton(page), level: 1);
        await FocusInPanelAsync(page, 0);
        var panel = TopDialog(page);
        var firstInput = panel.Locator("[data-zauber-property] input[type=text], [data-zauber-property] input:not([type])").First;
        await firstInput.FillAsync("Changed title for close-all focus test");

        var closeAll = panel.Locator(".bm-close");
        await closeAll.FocusAsync();
        held.Reset();
        await page.Keyboard.PressAsync("Enter");
        var dialog = page.Locator(".rz-dialog");
        var stay = dialog.Locator(".zauber-dlg-btns .rz-button").First;
        await Assertions.Expect(stay).ToBeFocusedAsync();
        await held.Holding.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);

        // Before trapCloseAllDialog arrives, Radzen.openDialog must still have captured .bm-close as its opener even
        // though the child confirm focused Stay first, so Escape restores focus back to .bm-close immediately.
        Assert.True(await page.EvaluateAsync<bool>(
                "() => window.Radzen.dialogInvokerElement === document.querySelector('[data-zauber-panel] .bm-close')"),
            "Radzen.openDialog lost dialogInvokerElement when child OnAfterRenderAsync focused Stay first.");

        await page.Keyboard.PressAsync("Escape");
        held.Release();
        await Assertions.Expect(dialog).ToHaveCountAsync(0);
        await Assertions.Expect(closeAll).ToBeFocusedAsync();
        await AdminPage.AssertNoErrorAsync(page);
    }

    // The panels' module, under its fingerprinted name (BlazoredModal.<hash>.razor.js)
    private static bool IsPanelsScript(string url) =>
        url.Contains("/Modal/BlazoredModal.", StringComparison.Ordinal) &&
        url.Split('?')[0].EndsWith(".razor.js", StringComparison.Ordinal);

    [Theory]
    [InlineData(1920, 1080, 1200)]
    [InlineData(1440, 900, 1200)]
    [InlineData(1280, 800, 1200)]
    [InlineData(1024, 768, 960)]
    [InlineData(390, 844, 390)]
    public async Task A_panel_has_the_one_width(int width, int height, int panelWidth)
    {
        await using var context = await site.NewContextAsync(width, height);
        var page = await HomeAsync(context);
        await OpenAsync(page, PageEditButton(page), level: 1);

        // min(1200px, window − 64px), docked to the right; at 768 and below a full-screen sheet
        var sheet = await Box(page.Locator(Sheets));
        Assert.Equal(panelWidth, sheet.Width, 0.5);
        Assert.Equal(width, sheet.X + sheet.Width, 0.5);
        Assert.Equal(0, sheet.Y, 0.5);
        Assert.Equal(height, sheet.Height, 0.5);
        Assert.Equal(0, await page.Locator(Peeks).CountAsync());
    }

    public static TheoryData<string> OtherPanels => ["property-settings", "copy-content", "change-password"];

    [Theory]
    [MemberData(nameof(OtherPanels))]
    public async Task Every_kind_of_panel_opens_in_the_one_shell(string panel)
    {
        // The type editor's property settings, the tree menu's Copy and a user's Change password: each a form whose
        // AdminFooterActions is the panel's footer, at the one width
        await using var context = await site.NewContextAsync(1280, 800);
        var page = await context.NewPageAsync();
        switch (panel)
        {
            case "property-settings":
                await AdminPage.GotoAsync(page, $"/admin/structure/updatecontentype/{site.Data.ContentPageTypeId}");
                await page.Locator("button[aria-label^=\"Edit the settings of\"]").First.ClickAsync();
                break;
            case "copy-content":
                await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{site.Data.AboutId}");
                await page.Locator("input.zauber-name-field").WaitForAsync();
                await AdminPage.OpenSidebarAsync(page);
                await page.Locator($"[data-zauber-tree-item=\"{site.Data.AboutId}\"]").First
                    .ClickAsync(new LocatorClickOptions { Button = MouseButton.Right });
                await page.Locator(".rz-context-menu").GetByText("Copy…", new() { Exact = true }).ClickAsync();
                break;
            default:
                await AdminPage.GotoAsync(page, $"/admin/users/edit/{site.Data.EditorUserId}");
                // Change password is an item of the user's Actions (R7.7, p11-h)
                await page.Locator(".zauber-ws-actions [data-zauber-actions]").ClickAsync();
                await page.Locator(".rz-context-menu .rz-navigation-item-text").GetByText("Change password…", new() { Exact = true }).ClickAsync();
                break;
        }

        await Assertions.Expect(page.Locator(Dialogs)).ToHaveCountAsync(1);
        await AdminPage.WaitForLoadedAsync(page);
        await AdminPage.AssertNoErrorAsync(page);

        var sheet = await Box(page.Locator(Sheets));
        Assert.Equal(80, sheet.X, 0.5);
        Assert.Equal(1200, sheet.Width, 0.5);
        var footer = await Box(page.Locator(".zauber-panel-body .zauber-footer-actions"));
        Assert.Equal(sheet.X, footer.X, 0.5);
        Assert.Equal(sheet.Width, footer.Width, 0.5);
        Assert.Equal(sheet.Y + sheet.Height, footer.Y + footer.Height, 0.5);
    }

    [Fact]
    public async Task Stacked_panels_move_a_level_left_and_peek_where_they_fit()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await HomeAsync(context);
        await OpenThreeAsync(page);

        // Each panel under the top one moves 64px left a level: its edge, 64px, is its peek
        var sheets = page.Locator(Sheets);
        Assert.Equal(240, (await Box(sheets.Nth(2))).X, 0.5);
        Assert.Equal(176, (await Box(sheets.Nth(1))).X, 0.5);
        Assert.Equal(112, (await Box(sheets.Nth(0))).X, 0.5);

        // The top panel's header: its breadcrumb (36px) over its title row (60px), a hairline under them (K04, s05-c)
        Assert.Equal(97, (await Box(TopDialog(page).Locator(".zauber-panel-head"))).Height, 0.5);

        // The peeks name their level and panel, the first panel's furthest left
        var peeks = page.Locator(Peeks);
        await Assertions.Expect(peeks).ToHaveCountAsync(2);
        var first = await Box(peeks.Nth(0));
        var second = await Box(peeks.Nth(1));
        Assert.Equal(112, first.X, 0.5);
        Assert.Equal(64, first.Width, 0.5);
        Assert.Equal(176, second.X, 0.5);
        Assert.Equal(64, second.Width, 0.5);
        var titles = await page.Locator(".bm-title").AllTextContentsAsync();
        await Assertions.Expect(peeks.Nth(0).Locator("button")).ToHaveAttributeAsync("aria-label", $"Back to level 1, {titles[0]}");
        await Assertions.Expect(peeks.Nth(1).Locator("button")).ToHaveAttributeAsync("aria-label", $"Back to level 2, {titles[1]}");
        await Assertions.Expect(peeks.Nth(1).Locator(".zauber-panel-peek-name")).ToHaveTextAsync(titles[1]);

        // At 1280 there is room for one peek beside the panel (80px): the second panel's edge is not drawn
        await page.SetViewportSizeAsync(1280, 800);
        await page.WaitForFunctionAsync("() => !document.querySelector('.zauber-panel-sheet')?.getAnimations?.().some(a => a.playState === 'running')");
        Assert.Equal(80, (await Box(sheets.Nth(2))).X, 0.5);
        Assert.Equal(16, (await Box(peeks.Nth(1))).X, 0.5);
        var hidden = await Box(peeks.Nth(0));
        Assert.True(hidden.X + hidden.Width <= 0, $"The first panel's peek is in the window at {hidden.X}");

        // At 390 a panel is a full-screen sheet with no peeks; its breadcrumb is "… / parent / current" (R4.4, bl-24):
        // the page and the first panel fold into the "…"
        await page.SetViewportSizeAsync(390, 844);
        await Assertions.Expect(peeks.Nth(1)).ToBeHiddenAsync();
        var crumbs = TopDialog(page).Locator(".zauber-panel-crumb");
        await Assertions.Expect(crumbs).ToHaveCountAsync(3);
        await Assertions.Expect(crumbs.Nth(0)).ToBeHiddenAsync();
        await Assertions.Expect(crumbs.Nth(1)).ToBeHiddenAsync();
        await Assertions.Expect(crumbs.Nth(2)).ToBeVisibleAsync();
        await Assertions.Expect(TopDialog(page).GetByRole(AriaRole.Button, new() { Name = "Show the levels above", Exact = true })).ToBeVisibleAsync();
        Assert.Equal(0, (await Box(sheets.Nth(2))).X, 0.5);
    }

    [Fact]
    public async Task The_peek_the_breadcrumb_and_Back_go_back_a_level()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await HomeAsync(context);
        await OpenThreeAsync(page);
        var titles = await page.Locator(".bm-title").AllTextContentsAsync();

        // The top panel's breadcrumb: the page, the panels under it, then itself (R4.4); Back keeps the level's changes
        var top = TopDialog(page);
        await Assertions.Expect(top.Locator(".zauber-panel-crumb")).ToHaveTextAsync(["Home", titles[0], titles[1]]);
        await Assertions.Expect(top.Locator(".zauber-panel-crumb-current")).ToHaveTextAsync(titles[2]);
        await Assertions.Expect(top.Locator(".zauber-panel-crumbs")).ToHaveAttributeAsync("aria-label", "Where you are");

        // Back closes the top panel only
        await top.GetByRole(AriaRole.Button, new() { Name = "Back to the level above, keeping changes", Exact = true }).ClickAsync();
        await Assertions.Expect(page.Locator(Dialogs)).ToHaveCountAsync(2);

        // The first panel's peek goes back to it: every panel over it closes
        await OpenAsync(page, PanelEditButton(page, 1), level: 3);
        await page.Locator(Peeks).Nth(0).Locator("button").ClickAsync();
        await Assertions.Expect(page.Locator(Dialogs)).ToHaveCountAsync(1);
        await Assertions.Expect(page.Locator(Peeks)).ToHaveCountAsync(0);

        // A crumb goes back to its panel too; a level-1 block panel's breadcrumb is the page and itself (bl-03)
        await OpenAsync(page, PanelEditButton(page, 0), level: 2);
        await TopDialog(page).Locator(".zauber-panel-crumb").Nth(1).ClickAsync();
        await Assertions.Expect(page.Locator(Dialogs)).ToHaveCountAsync(1);
        await Assertions.Expect(TopDialog(page).Locator(".zauber-panel-crumb")).ToHaveTextAsync(["Home"]);

        // A click on the scrim beside the panels closes the top one, as a click beside a single panel does
        await OpenAsync(page, PanelEditButton(page, 0), level: 2);
        await page.Mouse.ClickAsync(20, 450);
        await Assertions.Expect(page.Locator(Dialogs)).ToHaveCountAsync(1);
        await page.Mouse.ClickAsync(20, 450);
        await Assertions.Expect(page.Locator(Dialogs)).ToHaveCountAsync(0);
        await AdminPage.AssertNoErrorAsync(page);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task The_panel_has_its_own_surfaces(bool dark)
    {
        await using var context = await site.NewContextAsync(1440, 900, dark: dark);
        var page = await HomeAsync(context);
        await OpenAsync(page, PageEditButton(page), level: 1);

        // The header and the footer on color-surface, the body on color-canvas: never the dialogs' raised surface,
        // which differs from color-surface in dark (guide §6.6, R3.1)
        var surface = dark ? "rgb(24, 24, 27)" : "rgb(255, 255, 255)";
        var canvas = dark ? "rgb(9, 9, 11)" : "rgb(244, 245, 247)";
        Assert.Equal(surface, await Background(page, ".zauber-panel-head"));
        Assert.Equal(canvas, await Background(page, ".zauber-panel-body"));
        Assert.Equal(canvas, await Background(page, Dialogs));
        Assert.Equal(surface, await Background(page, ".zauber-panel-body .zauber-footer-actions"));

        // The footer spans the panel at its bottom, 64px high, over the body as it scrolls
        var sheet = await Box(page.Locator(Sheets));
        var footer = await Box(page.Locator(".zauber-panel-body .zauber-footer-actions"));
        Assert.Equal(sheet.X, footer.X, 0.5);
        Assert.Equal(sheet.Width, footer.Width, 0.5);
        Assert.Equal(sheet.Y + sheet.Height, footer.Y + footer.Height, 0.5);
        Assert.Equal(64, footer.Height, 0.5);

        // The header as bl-03 draws a block's level 1: its breadcrumb (36px: the page, then itself, and its level) over
        // a 60px row (title, close), with a hairline under them (R4.4)
        Assert.Equal(97, (await Box(page.Locator(".zauber-panel-head"))).Height, 0.5);
    }

    [Theory]
    [InlineData(1440, false)]
    [InlineData(1440, true)]
    [InlineData(390, false)]
    public async Task Axe_finds_nothing_with_panels_open(int width, bool dark)
    {
        await using var context = await site.NewContextAsync(width, width == 390 ? 844 : 900, dark: dark);
        var page = await HomeAsync(context);

        await OpenAsync(page, PageEditButton(page), level: 1);
        var one = await AxeReport.RunAsync(page);
        Assert.True(one.Count == 0, "One panel:\n" + Describe(one));

        await OpenAsync(page, PanelEditButton(page, 0), level: 2);
        var two = await AxeReport.RunAsync(page);
        Assert.True(two.Count == 0, "Two panels:\n" + Describe(two));
    }

    /// <summary>
    /// ZA-742: at 768px and below a panel's footer buttons are 44px targets, as <c>s05-d</c> draws them (guide §10);
    /// they were the desktop's 36px. A desktop keeps 36px (md, guide §6.1).
    /// </summary>
    [Theory]
    [InlineData(390, 44)]
    [InlineData(768, 44)]
    [InlineData(1440, 36)]
    public async Task ZA742_a_panel_s_footer_buttons_are_44px_targets_at_768_and_below(int width, int height)
    {
        await using var context = await site.NewContextAsync(width, width > 768 ? 900 : 844);
        var page = await HomeAsync(context);
        await OpenAsync(page, PageEditButton(page), level: 1);

        var heights = await TopDialog(page).Locator(".zauber-footer-actions").EvaluateAsync<double[]>(
            "f => [...f.querySelectorAll('.rz-button')].map(b => b.getBoundingClientRect().height)");
        Assert.NotEmpty(heights);
        Assert.All(heights, h => Assert.Equal(height, h, 0.5));
    }

    /// <summary>
    /// ZA-745: the panel's close is drawn as Back is, a tertiary icon button (<c>shell/a08-b</c>, <c>s05-c</c>): its
    /// icon 18px in color-text-secondary, a color-surface-hover fill under the pointer with the icon at 3:1 or more on
    /// it, and the one focus ring (2px at a 2px offset, guide §4.8). It was a 20px icon in color-text, with an inset
    /// ring.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ZA745_the_close_is_drawn_as_Back_is(bool dark)
    {
        await using var context = await site.NewContextAsync(1440, 900, dark: dark);
        var page = await HomeAsync(context);
        await OpenAsync(page, PageEditButton(page), level: 1);
        await OpenAsync(page, PanelEditButton(page, 0), level: 2);

        var title = TopDialog(page).Locator(".zauber-panel-title");
        var close = title.Locator(".bm-close");
        var back = title.Locator(".rz-button[aria-label^=\"Back to \"]");
        var secondary = await TokenColourAsync(page, "--zauber-color-text-secondary");
        Assert.Equal(secondary, await IconStyleAsync(back, "color"));
        Assert.Equal(secondary, await IconStyleAsync(close, "color"));
        Assert.Equal(await IconStyleAsync(back, "fontSize"), await IconStyleAsync(close, "fontSize"));
        Assert.Equal(36, (await Box(close)).Height, 0.5);

        // Under the pointer: the hover fill, the icon still readable on it
        await close.HoverAsync();
        var hover = await TokenColourAsync(page, "--zauber-color-surface-hover");
        Assert.Equal(hover, await close.EvaluateAsync<string>("e => getComputedStyle(e).backgroundColor"));
        Assert.True(Contrast(await IconStyleAsync(close, "color"), hover) >= 3, "The close icon on its hover fill is under 3:1");

        // The keyboard's ring: the one ring, outside the button, as Back's
        await back.FocusAsync();
        await page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(close).ToBeFocusedAsync();
        var ring = await close.EvaluateAsync<string>(
            "e => { const s = getComputedStyle(e); return `${s.outlineStyle} ${s.outlineWidth} ${s.outlineOffset} ${s.outlineColor}`; }");
        Assert.Equal($"solid 2px 2px {await TokenColourAsync(page, "--zauber-color-focus")}", ring);
    }

    // A token's colour as the browser computes it (rgb(…))
    private static Task<string> TokenColourAsync(IPage page, string token) => page.EvaluateAsync<string>(
        "t => { const e = document.createElement('i'); e.style.color = `var(${t})`; document.body.append(e); " +
        "const c = getComputedStyle(e).color; e.remove(); return c; }", token);

    // A computed style of a button's icon (Radzen's .rzi)
    private static Task<string> IconStyleAsync(ILocator button, string property) =>
        button.Locator(".rzi").EvaluateAsync<string>("(e, p) => getComputedStyle(e)[p]", property);

    private static double Contrast(string a, string b)
    {
        static double Luminance(string rgb)
        {
            var c = System.Text.RegularExpressions.Regex.Matches(rgb, @"\d+(\.\d+)?").Take(3)
                .Select(m => double.Parse(m.Value, System.Globalization.CultureInfo.InvariantCulture) / 255)
                .Select(v => v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4)).ToArray();
            return 0.2126 * c[0] + 0.7152 * c[1] + 0.0722 * c[2];
        }

        var (x, y) = (Luminance(a), Luminance(b));
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
    }

    private async Task<IPage> HomeAsync(IBrowserContext context)
    {
        var page = await context.NewPageAsync();
        await HomeAsync(page);
        return page;
    }

    private async Task HomeAsync(IPage page)
    {
        // A page left with unsaved changes asks before it unloads: leave
        page.Dialog += (_, dialog) => _ = dialog.AcceptAsync();
        await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{site.Data.HomeId}");
        await page.Locator("input.zauber-name-field").First.WaitForAsync();
        await page.Locator(".block-list-editor").First.WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
    }

    // The page's first block's Edit (Welcome), and the first nested block's Edit in a panel
    private static ILocator PageEditButton(IPage page) =>
        page.Locator(".block-list-editor button[aria-label^=\"Edit \"]").First;

    private static ILocator PanelEditButton(IPage page, int panel) =>
        page.Locator(Dialogs).Nth(panel).Locator(".block-list-editor button[aria-label^=\"Edit \"]").First;

    private static ILocator TopDialog(IPage page) => page.Locator(Dialogs).Last;

    private static async Task OpenAsync(IPage page, ILocator button, int level)
    {
        await button.ClickAsync();
        await PanelOpenedAsync(page, level);
    }

    private static async Task OpenWithKeyboardAsync(IPage page, ILocator button, int level)
    {
        await button.FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await PanelOpenedAsync(page, level);
    }

    // The panel is drawn and its block editor loaded
    private static async Task PanelOpenedAsync(IPage page, int level)
    {
        await Assertions.Expect(page.Locator(Dialogs)).ToHaveCountAsync(level);
        // A block panel has no name box (R4.4): its fields' rows show it loaded
        await page.Locator(Dialogs).Nth(level - 1).Locator("[data-zauber-property]").First.WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
        await AdminPage.AssertNoErrorAsync(page);
    }

    private static async Task OpenThreeAsync(IPage page)
    {
        await OpenAsync(page, PageEditButton(page), level: 1);
        await OpenAsync(page, PanelEditButton(page, 0), level: 2);
        await OpenAsync(page, PanelEditButton(page, 1), level: 3);
    }

    private static async Task<LocatorBoundingBoxResult> Box(ILocator locator) =>
        await locator.BoundingBoxAsync() ?? throw new InvalidOperationException("The element is not drawn.");

    private static Task<string> Background(IPage page, string selector) =>
        page.Locator(selector).First.EvaluateAsync<string>("e => getComputedStyle(e).backgroundColor");

    private static string Describe(List<AxeViolation> violations) => string.Join("\n", violations.Select(v =>
        $"{v.Rule} ({v.Impact}): {v.Help}\n  " + string.Join("\n  ", v.Nodes.Select(n => $"{n.Target} {n.Html}"))));
}
