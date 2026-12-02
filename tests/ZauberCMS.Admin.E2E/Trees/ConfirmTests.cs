using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;

namespace ZauberCMS.Admin.E2E.Trees;

/// <summary>
/// Our confirm in the browser (Roadmap R3.9; UI-UX guide §6.6, §9; mock-ups <c>screens-05-12/s12-a</c>, <c>s12-d</c>),
/// through its first caller, a page's Move to recycle bin in the tree's "…": the title names the page and ends with
/// "?", the line says the bin gives it back, Cancel comes first and has the focus, the verb is the primary role (it
/// can be undone), Escape cancels (Radzen's dialog script) and the verb moves the page. At 390 it is a sheet at the
/// bottom with the verb on top, and the focus stays on Cancel when the menu it came from closes (ZA-770). The pages are
/// the test's own, under Legal, deleted when it is done.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class ConfirmTests(AdminSite site)
{
    [Fact]
    public async Task Move_to_recycle_bin_asks_with_the_focus_on_cancel_and_escape_cancels()
    {
        var item = await site.Data.CreatePageAsync("Lime plaster, explained", site.Data.LegalId);
        try
        {
            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await context.NewPageAsync();
            var confirm = await OpenConfirmAsync(page, item.Id);

            Assert.Equal("Move 'Lime plaster, explained' to the recycle bin?", (await confirm.Locator("h2").InnerTextAsync()).Trim());
            Assert.Equal("Move 'Lime plaster, explained' to the recycle bin?", await confirm.GetAttributeAsync("aria-label"));
            Assert.Equal("You can restore it from the recycle bin.", (await confirm.Locator(".zauber-dlg-text").InnerTextAsync()).Trim());
            var buttons = confirm.Locator(".zauber-dlg-btns button");
            Assert.Equal(["Cancel", "Move to recycle bin"], (await buttons.AllInnerTextsAsync()).Select(t => t.Trim()).ToList());
            Assert.Contains("rz-primary", await buttons.Nth(1).GetAttributeAsync("class") ?? "");

            // The focus starts on Cancel; Tab reaches the verb and stays in the dialog
            await Assertions.Expect(buttons.Nth(0)).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(buttons.Nth(1)).ToBeFocusedAsync();

            // Centred, the confirm's width, and clean for axe while it is open
            var box = await SettledBoxAsync(confirm);
            Assert.InRange(box.Width, 459, 461);
            Assert.InRange(box.X + box.Width / 2, 715, 725);
            // Over the scrim (color-scrim, at full strength: Radzen's mask is 50% otherwise)
            var scrim = await page.EvaluateAsync<string>(
                "() => { const m = document.querySelector('.rz-dialog-wrapper.zauber-dlg-wrap > .rz-dialog-mask'); " +
                "if (!m) return 'none: ' + document.querySelector('.rz-dialog-wrapper')?.outerHTML.slice(0, 300); " +
                "const s = getComputedStyle(m); return s.opacity + ' ' + s.backgroundColor; }");
            Assert.Equal("1 rgba(13, 15, 24, 0.48)", scrim);
            var violations = await AxeReport.RunAsync(page);
            Assert.True(violations.Count == 0, string.Join("\n", violations.Select(v =>
                $"{v.Rule} ({v.Impact}): {v.Help}\n  " + string.Join("\n  ", v.Nodes.Select(n => $"{n.Target} {n.Html}")))));

            // Escape cancels: the page stays where it is, and the focus goes back to the tree it was opened from (guide §9)
            await page.Keyboard.PressAsync("Escape");
            await confirm.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
            Assert.False((await site.Data.GetPageAsync(item.Id))!.Deleted);
            await AssertFocusInTreeAsync(page);

            // The verb moves it to the recycle bin
            confirm = await OpenConfirmAsync(page, item.Id);
            await confirm.Locator(".zauber-dlg-btns button").Nth(1).ClickAsync();
            await confirm.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
            await WaitUntilAsync(async () => (await BinnedAsync(item.Id))?.Deleted == true);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(item.Id);
        }
    }

    [Fact]
    public async Task ZA770_at_390_a_confirm_from_the_tree_menu_is_a_sheet_and_keeps_the_focus_on_cancel()
    {
        var item = await site.Data.CreatePageAsync("Confirm at 390", site.Data.LegalId);
        try
        {
            await using var context = await site.NewContextAsync(width: 390, height: 844);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/content");
            await AdminPage.OpenSidebarAsync(page);
            var confirm = await OpenConfirmAsync(page, item.Id, opened: true);

            var box = await SettledBoxAsync(confirm);
            Assert.InRange(box.X, 11, 13);
            Assert.InRange(box.Width, 365, 367);
            Assert.InRange(box.Y + box.Height, 844 - 13, 844 - 11);
            var cancel = (await confirm.Locator(".zauber-dlg-btns button").Nth(0).BoundingBoxAsync())!;
            var verb = (await confirm.Locator(".zauber-dlg-btns button").Nth(1).BoundingBoxAsync())!;
            Assert.True(verb.Y < cancel.Y, "The verb is on top at 390");
            Assert.True(cancel.Height >= 44 && verb.Height >= 44, "44px targets at 390");
            await Assertions.Expect(confirm.Locator(".zauber-dlg-btns button").Nth(0)).ToBeFocusedAsync();

            await page.Keyboard.PressAsync("Escape");
            await confirm.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
            Assert.False((await site.Data.GetPageAsync(item.Id))!.Deleted);
            await AssertFocusInTreeAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(item.Id);
        }
    }

    // ZA-1258: a keyboard user who has moved on from Cancel before the confirm's script has come keeps their place. The
    // script took the focus back to Cancel as it started, so Tab then Enter on the verb pressed Cancel: under load
    // SeoTests.Redirect_deleted_by_keyboard_gives_the_focus_to_the_next_row saw its row stay. The script is held back
    // here, as a slow circuit holds it
    [Fact]
    public async Task ZA1258_a_focus_moved_on_before_the_confirm_s_script_comes_stays_where_it_is()
    {
        var item = await site.Data.CreatePageAsync("Confirm script late", site.Data.LegalId);
        try
        {
            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await context.NewPageAsync();
            IRoute? held = null;
            await page.RouteAsync("**/Shared/AdminConfirm.*js", route =>
            {
                held = route;
                return Task.CompletedTask;
            });
            var confirm = await OpenConfirmAsync(page, item.Id);
            var buttons = confirm.Locator(".zauber-dlg-btns button");
            await Assertions.Expect(buttons.Nth(0)).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(buttons.Nth(1)).ToBeFocusedAsync();

            // The script (its fingerprinted name, AdminConfirm.{hash}.razor.js) comes and starts: the verb keeps the focus
            for (var i = 0; i < 100 && held == null; i++)
            {
                await page.WaitForTimeoutAsync(100);
            }

            Assert.NotNull(held);
            var loaded = page.WaitForRequestFinishedAsync(new PageWaitForRequestFinishedOptions
            {
                Predicate = r => r.Url.Contains("/Shared/AdminConfirm.", StringComparison.Ordinal)
            });
            await held.ContinueAsync();
            await loaded;
            await page.WaitForTimeoutAsync(1000);
            await Assertions.Expect(buttons.Nth(1)).ToBeFocusedAsync();

            await page.Keyboard.PressAsync("Escape");
            await confirm.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
            Assert.False((await site.Data.GetPageAsync(item.Id))!.Deleted);
        }
        finally
        {
            await site.Data.DeletePageAsync(item.Id);
        }
    }

    // The tree's "…" on the page, then Move to recycle bin: the confirm, once it shows
    private async Task<ILocator> OpenConfirmAsync(IPage page, Guid id, bool opened = false)
    {
        if (!opened && !page.Url.Contains("/admin/content", StringComparison.OrdinalIgnoreCase))
        {
            await AdminPage.GotoAsync(page, "/admin/content");
        }

        var legal = SidebarTree.Row(page, site.Data.LegalId);
        if (await legal.CountAsync() == 0 || !await legal.IsVisibleAsync())
        {
            await SidebarTree.ExpandAsync(page, SidebarTree.Row(page, site.Data.HomeId));
        }

        var row = SidebarTree.Row(page, id);
        if (await row.CountAsync() == 0 || !await row.IsVisibleAsync())
        {
            await SidebarTree.ExpandAsync(page, SidebarTree.Row(page, site.Data.LegalId));
        }

        await row.WaitForAsync();
        await (await SidebarTree.ActionAsync(row, "more")).ClickAsync();
        await SidebarTree.ChooseAsync(page, "Move to recycle bin");
        var confirm = page.Locator(".rz-dialog.zauber-dlg");
        await confirm.WaitForAsync();
        return confirm;
    }

    // The focus is back in the tree (on the row's "…", which the menu gave it to), not lost to the page's body
    private static async Task AssertFocusInTreeAsync(IPage page)
    {
        var where = string.Empty;
        for (var tries = 0; tries < 20; tries++)
        {
            where = await page.EvaluateAsync<string>(
                "() => { const a = document.activeElement; return a && a.closest('.rz-tree') ? 'tree' : (a ? a.outerHTML.slice(0, 200) : 'none'); }");
            if (where == "tree")
            {
                return;
            }

            await page.WaitForTimeoutAsync(100);
        }

        Assert.Fail("The focus did not go back to the tree: " + where);
    }

    // Where the dialog is once Radzen's opening animation (a scale from the centre) has ended
    private static async Task<LocatorBoundingBoxResult> SettledBoxAsync(ILocator dialog)
    {
        var box = (await dialog.BoundingBoxAsync())!;
        for (var tries = 0; tries < 30; tries++)
        {
            await Task.Delay(100);
            var next = (await dialog.BoundingBoxAsync())!;
            if (Math.Abs(next.Width - box.Width) < 0.5 && Math.Abs(next.Y - box.Y) < 0.5)
            {
                return next;
            }

            box = next;
        }

        return box;
    }

    // The page as stored, in the recycle bin too
    private Task<ZauberCMS.Core.Content.Models.Content?> BinnedAsync(Guid id) =>
        site.Data.AsAdministratorAsync(sp => sp.GetRequiredService<ZauberCMS.Core.Content.Interfaces.IContentService>()
            .GetContentAsync(new ZauberCMS.Core.Content.Parameters.GetContentParameters
                { Id = id, IncludeDeleted = true, IncludeUnpublished = true, Cached = false }));

    private static async Task WaitUntilAsync(Func<Task<bool>> condition)
    {
        for (var tries = 0; tries < 50; tries++)
        {
            if (await condition())
            {
                return;
            }

            await Task.Delay(100);
        }

        Assert.Fail("The page did not go to the recycle bin");
    }
}
