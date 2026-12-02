using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Core.Audit.Interfaces;
using ZauberCMS.Core.Audit.Parameters;

namespace ZauberCMS.Admin.E2E.Trees;

/// <summary>
/// Roadmap R2.6 and R2.7 (guide §7.2, mock-ups <c>shell/b03-a</c>, <c>02-shell-tree</c>): a node's "…" lists only the
/// actions ZauberCMS has, in their parts (Create; copy, move and sort; the rest; what removes, last and in red), and
/// every one of them runs from the tree: a side panel, a page, a confirm or a reload. The tree's Publish and Unpublish
/// take the editor's save path and audit. The pages a test changes are its own, under Legal (a node the snapshot screens
/// leave closed), and are deleted when it is done.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class TreeActionsTests(AdminSite site)
{
    // An in-page navigation changes the address without a load
    private static readonly PageWaitForURLOptions Commit = new() { WaitUntil = WaitUntilState.Commit };

    // A page with every content action: published, with a view (Public access and the SEO checker need one) and two
    // children (Sort children has something to sort)
    private async Task<Guid> ActionsPageAsync(string name)
    {
        var page = await site.Data.CreatePageAsync(name, site.Data.LegalId);
        await site.Data.AsAdministratorAsync(async sp =>
        {
            var content = await site.Data.GetPageAsync(page.Id);
            content!.ViewComponent = "Sample.Views.ContentPageView";
            await sp.GetRequiredService<ZauberCMS.Core.Content.Interfaces.IContentService>().SaveContentAsync(
                new ZauberCMS.Core.Content.Parameters.SaveContentParameters { Content = content });
            return true;
        });
        await site.Data.CreatePageAsync(name + " child one", page.Id);
        await site.Data.CreatePageAsync(name + " child two", page.Id);
        return page.Id;
    }

    private async Task<ILocator> OpenLegalChildAsync(IPage page, Guid id)
    {
        await AdminPage.GotoAsync(page, "/admin/content");
        await SidebarTree.ExpandAsync(page, SidebarTree.Row(page, site.Data.HomeId));
        await SidebarTree.ExpandAsync(page, SidebarTree.Row(page, site.Data.LegalId));
        var row = SidebarTree.Row(page, id);
        await row.WaitForAsync();
        return row;
    }

    [Fact]
    public async Task A_content_node_s_menu_lists_its_real_actions_in_their_parts()
    {
        var id = await ActionsPageAsync("Menu parts page");
        try
        {
            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await context.NewPageAsync();
            var row = await OpenLegalChildAsync(page, id);
            await (await SidebarTree.ActionAsync(row, "more")).ClickAsync();

            Assert.Equal(["Create…", "Copy…", "Move…", "Sort children…", "Unpublish", "Public access…",
                "Culture and hostnames…", "SEO checker", "Move to recycle bin"], await SidebarTree.MenuItemsAsync(page));
            var menu = SidebarTree.Menu(page);
            // Its title row is the node's name, and a separator goes between each part
            Assert.Equal("Menu parts page", (await menu.Locator(".zauber-menu-title").InnerTextAsync()).Trim());
            Assert.Equal(3, await menu.Locator("[role=separator]").CountAsync());
            // Only the destructive item is red
            Assert.Equal(["Move to recycle bin"], (await menu.Locator(".zauber-menu-item--danger .rz-navigation-item-text").AllTextContentsAsync())
                .Select(t => t.Trim()).ToList());
            // The "…" stays pressed while its menu is open
            Assert.Equal("true", await row.Locator("[data-zauber-node-action=more]").GetAttributeAsync("aria-expanded"));
            Assert.Contains("is-open", await row.Locator("[data-zauber-node-action=more]").GetAttributeAsync("class") ?? "");
            await SidebarTree.CloseMenuAsync(page);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(id);
        }
    }

    public static TheoryData<string> ContentActions =>
        ["Create…", "Copy…", "Move…", "Sort children…", "Public access…", "Culture and hostnames…", "SEO checker",
            "Move to recycle bin"];

    [Theory]
    [MemberData(nameof(ContentActions))]
    public async Task Every_menu_action_runs_content(string action)
    {
        var id = await ActionsPageAsync("Runs " + action.TrimEnd('…'));
        try
        {
            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await context.NewPageAsync();
            var row = await OpenLegalChildAsync(page, id);
            await (await SidebarTree.ActionAsync(row, "more")).ClickAsync();
            await SidebarTree.ChooseAsync(page, action);

            switch (action)
            {
                case "Create…":
                    await AdminPage.WaitForUrlAsync(page, url => url.Contains($"/admin/content/createcontent/{id}", StringComparison.OrdinalIgnoreCase), Commit);
                    break;
                case "Move to recycle bin":
                    // Asked first; No leaves the page where it is
                    await SidebarTree.CancelConfirmAsync(page);
                    Assert.False((await site.Data.GetPageAsync(id))!.Deleted);
                    break;
                default:
                    // A side panel
                    await SidebarTree.PanelAsync(page);
                    await SidebarTree.ClosePanelAsync(page);
                    break;
            }

            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(id);
        }
    }

    [Fact]
    public async Task Every_menu_action_runs_refresh()
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        var home = SidebarTree.Row(page, site.Data.HomeId);
        await (await SidebarTree.ActionAsync(home, "more")).ClickAsync();
        Assert.Contains("Refresh", await SidebarTree.MenuItemsAsync(page));
        await SidebarTree.ChooseAsync(page, "Refresh");
        await SidebarTree.Menu(page).WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
        await SidebarTree.Row(page, site.Data.HomeId).WaitForAsync();
        await AdminPage.AssertNoErrorAsync(page);
    }

    public static TheoryData<string> MediaActions =>
        ["Create folder…", "Upload media…", "Move…", "Sort children…", "Refresh", "Move to recycle bin"];

    [Theory]
    [MemberData(nameof(MediaActions))]
    public async Task Every_menu_action_runs_media(string action)
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/media");
        var images = SidebarTree.Row(page, site.Data.ImagesFolderId);
        await (await SidebarTree.ActionAsync(images, "more")).ClickAsync();
        Assert.Equal(["Create folder…", "Upload media…", "Move…", "Sort children…", "Refresh", "Move to recycle bin"],
            await SidebarTree.MenuItemsAsync(page));
        await SidebarTree.ChooseAsync(page, action);
        switch (action)
        {
            case "Refresh":
                await SidebarTree.Row(page, site.Data.ImagesFolderId).WaitForAsync();
                break;
            case "Move to recycle bin":
                await SidebarTree.CancelConfirmAsync(page);
                break;
            case "Create folder…":
                // Its name box has the focus (R6.4, g06-a), and a field being typed in keeps Escape (ZA-317): Cancel
                var panel = await SidebarTree.PanelAsync(page);
                await panel.GetByRole(AriaRole.Button, new() { Name = "Cancel" }).ClickAsync();
                await page.Locator("[data-zauber-panel]").WaitForAsync(new() { State = WaitForSelectorState.Detached });
                break;
            default:
                await SidebarTree.PanelAsync(page);
                await SidebarTree.ClosePanelAsync(page);
                break;
        }

        await AdminPage.AssertNoErrorAsync(page);
    }

    [Fact]
    public async Task ZA722_a_panel_opened_from_a_row_s_menu_with_the_mouse_gives_the_focus_back_to_the_tree()
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/media");
        await AdminPage.WaitForLoadedAsync(page);
        var images = SidebarTree.Row(page, site.Data.ImagesFolderId);

        // The row's "…" with the mouse, then an item whose panel the action does not wait for (Upload media: Create
        // folder's name box takes the focus, and a field keeps Escape, ZA-317). Once first, so the panels' script,
        // which the page loads as it starts, is there before the "…" takes the focus
        for (var round = 0; round < 2; round++)
        {
            await (await SidebarTree.ActionAsync(images, "more")).ClickAsync();
            await SidebarTree.ChooseAsync(page, "Upload media…");
            await SidebarTree.PanelAsync(page);
            await page.WaitForFunctionAsync("() => !!document.activeElement?.closest('[data-zauber-panel]')");
            if (round == 0)
            {
                await SidebarTree.ClosePanelAsync(page);
            }
        }

        // The pointer leaves the row: its "…" is hidden; the panel closes
        await page.Mouse.MoveAsync(1400, 880);
        await SidebarTree.ClosePanelAsync(page);

        // The "…" that opened it shows no more: the focus is in its tree, not lost to the page
        await page.WaitForFunctionAsync("() => !!document.activeElement?.closest('.rz-sidebar [role=tree]')",
            null, new() { Timeout = 5000 });
        await AdminPage.AssertNoErrorAsync(page);
    }

    [Fact]
    public async Task ZA738_a_row_s_menu_focused_before_the_panels_script_came_still_gives_the_focus_back()
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        // The panels' script is held until a row's "…" has the focus, as on a slow fresh page
        var release = new TaskCompletionSource();
        await page.RouteAsync(url => IsPanelsScript(url), async route =>
        {
            await release.Task;
            await route.ContinueAsync();
        });
        await AdminPage.GotoAsync(page, "/admin/media");
        await AdminPage.WaitForLoadedAsync(page);
        var images = SidebarTree.Row(page, site.Data.ImagesFolderId);
        var more = await SidebarTree.ActionAsync(images, "more");
        await more.FocusAsync();

        var loaded = page.WaitForResponseAsync(r => IsPanelsScript(r.Url));
        release.SetResult();
        await loaded;
        await page.WaitForFunctionAsync("() => new Promise(r => setTimeout(() => r(true), 200))");

        // The "…" already has the focus: the click opens its menu without a focus event (Upload media: Create folder's
        // name box takes the focus, and a field keeps Escape, ZA-317)
        await more.ClickAsync();
        await SidebarTree.ChooseAsync(page, "Upload media…");
        await SidebarTree.PanelAsync(page);
        await page.WaitForFunctionAsync("() => !!document.activeElement?.closest('[data-zauber-panel]')");
        await page.Mouse.MoveAsync(1400, 880);
        await SidebarTree.ClosePanelAsync(page);

        await page.WaitForFunctionAsync("() => !!document.activeElement?.closest('.rz-sidebar [role=tree]')",
            null, new() { Timeout = 5000 });
        await AdminPage.AssertNoErrorAsync(page);
    }

    // ZA-740: a panel chosen from a row's menu, Escape pressed as soon as it is drawn. The menu gives the focus back to
    // its "…" as it closes (Radzen), after the panel has taken it, and the panel is handed over a round trip later
    // (held here until after the Escape): the Escape went to the tree and the panel stayed open
    [Fact]
    public async Task ZA740_Escape_as_soon_as_a_menu_s_panel_is_drawn_closes_it()
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        var held = new HeldFrames("panelOpened");
        await page.RouteWebSocketAsync(new System.Text.RegularExpressions.Regex("/_blazor"), held.Route);
        await AdminPage.GotoAsync(page, "/admin/media");
        await AdminPage.WaitForLoadedAsync(page);
        var images = SidebarTree.Row(page, site.Data.ImagesFolderId);
        await (await SidebarTree.ActionAsync(images, "more")).ClickAsync();
        await SidebarTree.MenuItemsAsync(page);

        held.Reset();
        await SidebarTree.ChooseAsync(page, "Sort children…");
        await held.Holding.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);
        await SidebarTree.PanelAsync(page);
        await page.WaitForFunctionAsync("() => !!document.activeElement?.closest('[data-zauber-panel]')", null,
            new() { Timeout = 5_000 });
        await page.Keyboard.PressAsync("Escape");
        held.Release();
        await page.Locator("[data-zauber-panel]").WaitForAsync(new() { State = WaitForSelectorState.Detached });
        await page.WaitForFunctionAsync("() => !!document.activeElement?.closest('.rz-sidebar')");
        await AdminPage.AssertNoErrorAsync(page);
    }

    // ZA-747: a row's "…" pressed before the tree's script came (an import and a round trip after the tree is drawn)
    // opened its menu in the window's corner: the script that reads the button's place was not there. The script is
    // held here until after the press
    [Fact]
    public async Task ZA747_a_row_s_menu_pressed_before_the_tree_s_script_came_opens_below_its_button()
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        var script = await HeldScript.HoldAsync(page, "/Trees/BaseTree.");
        try
        {
            await AdminPage.GotoAsync(page, "/admin/media");
            var more = await SidebarTree.ActionAsync(SidebarTree.Row(page, site.Data.ImagesFolderId), "more");
            var button = (await more.BoundingBoxAsync())!;
            await more.ClickAsync();
            await page.EvaluateAsync("() => new Promise(r => setTimeout(r, 300))");
            script.Release();

            var menu = SidebarTree.Menu(page);
            await menu.Locator("[role=menuitem]").First.WaitForAsync();
            var box = (await menu.BoundingBoxAsync())!;
            Assert.True(Math.Abs(box.X - button.X) <= 16 && Math.Abs(box.Y - (button.Y + button.Height)) <= 16,
                $"The menu is at ({box.X}, {box.Y}), not below the button at ({button.X}, {button.Y + button.Height})");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            script.Release();
        }
    }

    // The panels' module, under its fingerprinted name (BlazoredModal.<hash>.razor.js)
    private static bool IsPanelsScript(string url) =>
        url.Contains("/Modal/BlazoredModal.", StringComparison.Ordinal) &&
        url.Split('?')[0].EndsWith(".razor.js", StringComparison.Ordinal);

    [Fact]
    public async Task ZA726_at_390_a_picker_tree_in_its_full_screen_panel_has_44px_rows()
    {
        await using var context = await site.NewContextAsync(width: 390, height: 844);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await AdminPage.OpenSidebarAsync(page);

        // Copy… opens its chooser of where to: a content tree in the panel's full-screen sheet
        await page.Locator($"[data-zauber-tree-item=\"{site.Data.HomeId}\"]").First
            .ClickAsync(new LocatorClickOptions { Button = MouseButton.Right });
        await SidebarTree.ChooseAsync(page, "Copy…");
        var panel = await SidebarTree.PanelAsync(page);
        var row = panel.Locator(".rz-tree .rz-treenode-content").First;
        await row.WaitForAsync();

        var box = (await row.BoundingBoxAsync())!;
        Assert.True(box.Height >= 44, $"A picker's tree row is {box.Height}px high at 390");
        await SidebarTree.ClosePanelAsync(page);
    }

    [Fact]
    public async Task A_media_file_has_move_and_bin_and_no_create()
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/media");
        await SidebarTree.ExpandAsync(page, SidebarTree.Row(page, site.Data.ImagesFolderId));
        var hero = SidebarTree.Row(page, site.Data.HeroImageId);
        await (await SidebarTree.ActionAsync(hero, "more")).ClickAsync();
        Assert.Equal(["Move…", "Move to recycle bin"], await SidebarTree.MenuItemsAsync(page));
        // Nothing is created under a file: no "+"
        Assert.Equal(0, await hero.Locator("[data-zauber-node-action=create]").CountAsync());
        await SidebarTree.CloseMenuAsync(page);
    }

    public static TheoryData<string> StructureActions => ["Copy…", "Move…", "Export", "Delete"];

    [Theory]
    [MemberData(nameof(StructureActions))]
    public async Task Every_menu_action_runs_structure(string action)
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/structure");
        var type = SidebarTree.Row(page, "Content page");
        await (await SidebarTree.ActionAsync(type, "more")).ClickAsync();
        Assert.Equal(["Copy…", "Move…", "Export", "Delete"], await SidebarTree.MenuItemsAsync(page));
        // No "+" on a type: types are created in a folder or from the caption (SC-6)
        Assert.Equal(0, await type.Locator("[data-zauber-node-action=create]").CountAsync());
        if (action == "Export")
        {
            // R5.18 (t36-a): the type's file at once, no dialog
            var download = await page.RunAndWaitForDownloadAsync(() => SidebarTree.ChooseAsync(page, action));
            Assert.Equal("contentPage.json", download.SuggestedFilename);
            await AdminPage.AssertNoErrorAsync(page);
            return;
        }

        await SidebarTree.ChooseAsync(page, action);
        switch (action)
        {
            case "Copy…":
                await AdminPage.WaitForUrlAsync(page, url => url.Contains("/admin/structure/copycontentype/", StringComparison.OrdinalIgnoreCase), Commit);
                break;
            case "Delete":
                // The sample's pages use it: refused before any red confirm, Close only (R5.16, t32-a)
                var refusal = page.Locator(".rz-dialog.zauber-dlg");
                await Assertions.Expect(refusal.Locator("h2")).ToHaveTextAsync("Content page can't be deleted yet");
                await refusal.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Close" }).ClickAsync();
                await Assertions.Expect(refusal).ToHaveCountAsync(0);
                break;
            default:
                await SidebarTree.PanelAsync(page);
                await SidebarTree.ClosePanelAsync(page);
                break;
        }

        await AdminPage.AssertNoErrorAsync(page);
    }

    [Fact]
    public async Task A_settings_node_without_items_has_no_menu_and_one_create_runs_from_plus()
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/settings/auditlog");
        var audit = SidebarTree.Row(page, "Audit log");
        await audit.HoverAsync();
        Assert.Equal(0, await audit.Locator("[data-zauber-node-action]").CountAsync());

        // Dictionary has one Create item: its "+" runs it (the Dictionary page with its Create panel)
        var dictionary = SidebarTree.Row(page, "Dictionary");
        await (await SidebarTree.ActionAsync(dictionary, "more")).ClickAsync();
        Assert.Equal(["Create dictionary item…"], await SidebarTree.MenuItemsAsync(page));
        await SidebarTree.CloseMenuAsync(page);
        await (await SidebarTree.ActionAsync(dictionary, "create")).ClickAsync();
        await AdminPage.WaitForUrlAsync(page, url => url.Contains("/admin/settings/languagedictionaries", StringComparison.OrdinalIgnoreCase), Commit);
        await SidebarTree.PanelAsync(page);
        await SidebarTree.ClosePanelAsync(page);
        // Once the panel is closed the question leaves the address, so Back and a reload don't open it again
        await AdminPage.WaitForUrlAsync(page, url => !url.Contains("create=", StringComparison.OrdinalIgnoreCase), Commit);
        await AdminPage.AssertNoErrorAsync(page);
    }

    [Fact]
    public async Task Publish_from_tree_publishes_and_audits()
    {
        var draft = await site.Data.CreatePageAsync("Publish from tree", site.Data.LegalId, published: false);
        try
        {
            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await context.NewPageAsync();
            var row = await OpenLegalChildAsync(page, draft.Id);
            var audits = await AuditCountAsync("Publish from tree");

            // A draft has Publish and no Unpublish
            await (await SidebarTree.ActionAsync(row, "more")).ClickAsync();
            var items = await SidebarTree.MenuItemsAsync(page);
            Assert.Contains("Publish", items);
            Assert.DoesNotContain("Unpublish", items);
            await SidebarTree.ChooseAsync(page, "Publish");
            await page.Locator(".rz-notification-item").Filter(new LocatorFilterOptions { HasText = "'Publish from tree' published" })
                .First.WaitForAsync();
            Assert.True((await site.Data.GetPageAsync(draft.Id))!.Published);
            Assert.Equal(audits + 1, await AuditCountAsync("Publish from tree"));
            // The tree reloads: the name is no longer a draft's (italic)
            await page.WaitForFunctionAsync(
                $"() => !document.querySelector('[data-zauber-tree-item=\"{draft.Id:D}\"]')?.classList.contains('zauber-tree-pending')");

            // Published: Unpublish and no Publish
            row = SidebarTree.Row(page, draft.Id);
            await (await SidebarTree.ActionAsync(row, "more")).ClickAsync();
            items = await SidebarTree.MenuItemsAsync(page);
            Assert.Contains("Unpublish", items);
            Assert.DoesNotContain("Publish", items);
            await SidebarTree.ChooseAsync(page, "Unpublish");
            await page.Locator(".rz-notification-item").Filter(new LocatorFilterOptions { HasText = "'Publish from tree' unpublished" })
                .First.WaitForAsync();
            Assert.False((await site.Data.GetPageAsync(draft.Id))!.Published);
            // Unpublish is not a save of the page (ZA-902): its own row, "… Unpublished …"
            Assert.Equal(audits + 1, await AuditCountAsync("Publish from tree"));
            Assert.Equal(1, await AuditCountAsync("Publish from tree", "Unpublished"));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(draft.Id);
        }
    }

    // ZA-902: the tree's Unpublish takes the stored page off the site with no field validation, as Umbraco's does, so a
    // page stored with its required Heading empty (made required later, or saved by code) can be taken off
    [Fact]
    public async Task ZA902_unpublish_from_tree_takes_a_stored_page_with_an_empty_required_field_off_the_site()
    {
        const string name = "Unpublish invalid from tree";
        var created = await site.Data.CreatePageAsync(name, site.Data.LegalId);
        try
        {
            await site.Data.AsAdministratorAsync(async sp =>
            {
                var content = await site.Data.GetPageAsync(created.Id);
                content!.PropertyData.Single(p => p.Alias == "heading").Value = string.Empty;
                var saved = await sp.GetRequiredService<ZauberCMS.Core.Content.Interfaces.IContentService>().SaveContentAsync(
                    new ZauberCMS.Core.Content.Parameters.SaveContentParameters { Content = content });
                Assert.True(saved.Success, string.Join("; ", saved.Messages.Select(m => m.Message)));
                return true;
            });

            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await context.NewPageAsync();
            var row = await OpenLegalChildAsync(page, created.Id);
            await (await SidebarTree.ActionAsync(row, "more")).ClickAsync();
            await SidebarTree.ChooseAsync(page, "Unpublish");

            await page.Locator(".rz-notification-item").Filter(new LocatorFilterOptions { HasText = $"'{name}' unpublished" })
                .First.WaitForAsync();
            var stored = await site.Data.GetPageAsync(created.Id);
            Assert.False(stored!.Published);
            Assert.Equal(string.Empty, stored.PropertyData.Single(p => p.Alias == "heading").Value ?? string.Empty);
            Assert.Equal(1, await AuditCountAsync(name, "Unpublished"));
            // The tree reloads: the name is a draft's (italic)
            await page.WaitForFunctionAsync(
                $"() => document.querySelector('[data-zauber-tree-item=\"{created.Id:D}\"]')?.classList.contains('zauber-tree-pending')");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(created.Id);
        }
    }

    /// <summary>
    /// ZA-743: a menu's rows are 32px, as the mock-ups draw them (<c>02</c>, <c>shell/b03-a</c>; guide §6.13), and 44px
    /// targets at 768px and below (guide §10). Radzen's context-menu rule (five classes) padded each row by
    /// <c>--rz-menu-item-padding-block</c> (8px) over ours, so a row was 36px at every width. A node's "…" and the
    /// section's "…" at the sidebar's head (the same menu, <c>ActionMenu</c>).
    /// </summary>
    [Theory]
    [InlineData(1440, 32)]
    [InlineData(768, 44)]
    [InlineData(390, 44)]
    public async Task ZA743_a_menu_s_rows_are_32px_and_44px_at_768_and_below(int width, int rowHeight)
    {
        await using var context = await site.NewContextAsync(width, width > 768 ? 900 : 844);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await AdminPage.OpenSidebarAsync(page);

        var row = SidebarTree.Row(page, site.Data.HomeId);
        await row.WaitForAsync();
        await (await SidebarTree.ActionAsync(row, "more")).ClickAsync();
        Assert.All(await MenuRowHeightsAsync(page), height => Assert.Equal(rowHeight, height));
        await SidebarTree.CloseMenuAsync(page);

        await page.Locator(".rz-sidebar button[aria-label=\"Actions for Content\"]").ClickAsync();
        Assert.All(await MenuRowHeightsAsync(page), height => Assert.Equal(rowHeight, height));
        await SidebarTree.CloseMenuAsync(page);
    }

    /// <summary>
    /// ZA-750: a menu's row is 10px in from its sides, as the mock-ups' <c>.zauber-menu .item</c>; it was the theme's
    /// <c>--rz-menu-item-padding-inline</c>, 12px. A node's "…" and the section's "…".
    /// </summary>
    [Fact]
    public async Task ZA750_a_menu_s_rows_are_10px_in_from_their_sides()
    {
        await using var context = await site.NewContextAsync();
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");

        var row = SidebarTree.Row(page, site.Data.HomeId);
        await row.WaitForAsync();
        await (await SidebarTree.ActionAsync(row, "more")).ClickAsync();
        Assert.All(await MenuRowPaddingsAsync(page), padding => Assert.Equal("10px 10px", padding));
        await SidebarTree.CloseMenuAsync(page);

        await page.Locator(".rz-sidebar button[aria-label=\"Actions for Content\"]").ClickAsync();
        Assert.All(await MenuRowPaddingsAsync(page), padding => Assert.Equal("10px 10px", padding));
        await SidebarTree.CloseMenuAsync(page);
    }

    // The open menu's rows' padding at their start and end
    private static async Task<string[]> MenuRowPaddingsAsync(IPage page)
    {
        Assert.NotEmpty(await SidebarTree.MenuItemsAsync(page));
        return await SidebarTree.Menu(page).EvaluateAsync<string[]>(
            "m => [...m.querySelectorAll('.rz-navigation-item-link')].map(e => " +
            "`${getComputedStyle(e).paddingInlineStart} ${getComputedStyle(e).paddingInlineEnd}`)");
    }

    // The heights of the open menu's rows, as laid out (Radzen grows the popup in: its box is scaled until it is done)
    private static async Task<int[]> MenuRowHeightsAsync(IPage page)
    {
        Assert.NotEmpty(await SidebarTree.MenuItemsAsync(page));
        return await SidebarTree.Menu(page).EvaluateAsync<int[]>(
            "m => [...m.querySelectorAll('.rz-navigation-item-link')].map(e => e.offsetHeight)");
    }

    // The audit rows of a page by the signed-in administrator: the content save's "{user} Updated {name}", or
    // another action's ("Unpublished")
    private Task<int> AuditCountAsync(string pageName, string action = "Updated") =>
        site.Data.AsAdministratorAsync(async sp => (await sp.GetRequiredService<IAuditService>().QueryAuditsAsync(
            new QueryAuditsParameters
            {
                AmountPerPage = 1000,
                WhereClause = a => a.Description == $"{SampleSite.AdminName} {action} {pageName}"
            })).Items.Count());
}
