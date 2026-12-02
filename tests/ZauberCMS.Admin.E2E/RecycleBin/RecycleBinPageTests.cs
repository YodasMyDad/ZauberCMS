using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;

namespace ZauberCMS.Admin.E2E.RecycleBin;

/// <summary>
/// Roadmap R3.22 and R3.16's C15 (guide §7.5; mock-ups <c>admin/p08-g</c>, <c>p08-c</c>, <c>p08-l</c>, <c>p08-m</c>,
/// <c>p08-n</c>, <c>p08-o</c>, <c>p08-h</c>, <c>workspace/c15-a</c>; RV-28): the content recycle bin's page. The title
/// only in its header, Empty recycle bin while the bin has items, Name and Last updated, 50 rows a page, an item's
/// pages opened in its row, each row's "…" the bin's tree context menus (a plugin's among them), and the plugin items
/// for the bin's top level in the header's Actions. The tests bin pages of their own (under Legal) and empty the bin,
/// so they run alone, after the tests that run in parallel (TreeDataChangesCollection).
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class RecycleBinPageTests(AdminSite site)
{
    [Fact]
    public async Task Lists_nested_restores_and_empties()
    {
        // "Materials" binned with its three articles, and a page binned on its own (the sample story, p08-l)
        var materials = await site.Data.CreatePageAsync("Materials", site.Data.LegalId);
        var lime = await site.Data.CreatePageAsync("Lime plaster, explained", materials.Id);
        var hemp = await site.Data.CreatePageAsync("Hempcrete in practice", materials.Id);
        var wood = await site.Data.CreatePageAsync("Wood-fibre insulation, compared", materials.Id);
        await BinPage.BinAsync(site, materials.Id);
        var party = await BinPage.BinnedPageAsync(site, "Summer party 2025", site.Data.LegalId);
        try
        {
            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/content");

            // The link at the sidebar's foot opens the page, which marks it current
            var link = BinPage.Link(page);
            await link.ClickAsync();
            await AdminPage.WaitForUrlAsync(page, url => url.EndsWith(BinPage.ContentBin, StringComparison.OrdinalIgnoreCase));
            await Assertions.Expect(link).ToHaveAttributeAsync("aria-current", "page");

            // The header: the title only, and Empty recycle bin (light red) while the bin has items
            await Assertions.Expect(page.Locator(".zauber-ws-head h1")).ToHaveTextAsync("Recycle bin");
            var empty = page.Locator(".zauber-ws-actions [data-zauber-empty-bin]");
            await Assertions.Expect(empty).ToContainTextAsync("Empty recycle bin");
            Assert.Contains("rz-danger", await empty.GetAttributeAsync("class") ?? "");
            Assert.Contains("rz-shade-lighter", await empty.GetAttributeAsync("class") ?? "");
            // No Actions: the sample has no plugin items for the bin's top level
            await Assertions.Expect(page.Locator(".zauber-ws-actions [data-zauber-actions]")).ToHaveCountAsync(0);

            await AssertNoAxeViolationsAsync(page);

            // Name and Last updated, no sorting; the most recently binned first
            await Assertions.Expect(page.Locator(".zauber-bin-table thead th")).ToHaveTextAsync(["Name", "Last updated", "Actions"]);
            await Assertions.Expect(page.Locator(".zauber-bin-table thead button")).ToHaveCountAsync(0);
            await Assertions.Expect(BinPage.Rows(page).First.Locator("a.zauber-bin-link")).ToHaveTextAsync("Summer party 2025");
            // Last updated as Humanize() writes it for the last week ("Now", "2 hours ago"; RV-202)
            await Assertions.Expect(BinPage.Row(page, "Summer party 2025").Locator("td.zauber-bin-when"))
                .ToHaveTextAsync(new System.Text.RegularExpressions.Regex("^(Now|.+ ago)$"));

            // Materials' pages open inside its row, one level in
            var toggle = BinPage.Row(page, "Materials").Locator(".zauber-bin-toggle");
            await Assertions.Expect(toggle).ToHaveAttributeAsync("aria-expanded", "false");
            await toggle.ClickAsync();
            await Assertions.Expect(toggle).ToHaveAttributeAsync("aria-expanded", "true");
            var names = BinPage.Rows(page).Locator("a.zauber-bin-link");
            var materialsAt = (await names.AllInnerTextsAsync()).ToList().IndexOf("Materials");
            await Assertions.Expect(BinPage.Row(page, lime.Name!).Locator(".zauber-bin-indent")).ToHaveCountAsync(1);
            Assert.Equal(
                new[] { "Materials", wood.Name!, hemp.Name!, lime.Name! }.Order().ToList(),
                (await names.AllInnerTextsAsync()).Skip(materialsAt).Take(4).Order().ToList());

            // A row's "…": the name, Restore, then Delete in red after a separator (p08-l)
            Assert.Equal(["Restore", "Delete"], await BinPage.OpenRowMenuAsync(page, lime.Name!));
            var menu = SidebarTree.Menu(page);
            await Assertions.Expect(menu.Locator(".zauber-menu-title")).ToHaveTextAsync(lime.Name!);
            await Assertions.Expect(menu.Locator(".zauber-menu-sep")).ToHaveCountAsync(1);
            await Assertions.Expect(menu.Locator(".zauber-menu-item--danger")).ToHaveTextAsync(new System.Text.RegularExpressions.Regex("Delete"));
            await Assertions.Expect(BinPage.Row(page, lime.Name!).Locator(".zauber-bin-act button")).ToHaveAttributeAsync("aria-expanded", "true");
            // Once Radzen's popup has finished showing (it fades in), as TreeAccessibilityTests waits
            await page.WaitForFunctionAsync(
                "() => !document.querySelector('.rz-context-menu')?.closest('.rz-tooltip, [id]')?.getAnimations({ subtree: true }).some(a => a.playState === 'running')");
            await page.WaitForTimeoutAsync(300);
            await AssertNoAxeViolationsAsync(page);

            // Restore under Materials, which is in the bin: asked where (p08-b), restored under Legal
            await SidebarTree.ChooseAsync(page, "Restore");
            var panel = await SidebarTree.PanelAsync(page);
            await RestoreToLegalAsync(page, panel);
            await BinPage.WaitUntilAsync(async () => await BinPage.StoredAsync(site, lime.Id) is { Deleted: false } live &&
                                                     live.ParentId == site.Data.LegalId, "The page was not restored under Legal");
            await Assertions.Expect(BinPage.Row(page, lime.Name!)).ToHaveCountAsync(0);
            // Materials stays open, with its two pages left
            await Assertions.Expect(BinPage.Row(page, hemp.Name!)).ToHaveCountAsync(1);

            // Empty recycle bin: asked, red, then everything goes for good (p08-n)
            await empty.ClickAsync();
            var confirm = await BinPage.ConfirmAsync(page);
            var total = await BinPage.CountAsync(site);
            await Assertions.Expect(confirm.Locator("h2")).ToHaveTextAsync("Empty recycle bin?");
            await Assertions.Expect(confirm.Locator(".zauber-dlg-text")).ToHaveTextAsync(
                $"Permanently delete the {total} items in the recycle bin, and everything below them? This action cannot be undone.");
            var buttons = confirm.Locator(".zauber-dlg-btns button");
            await Assertions.Expect(buttons).ToHaveTextAsync(["Cancel", "Empty recycle bin"]);
            Assert.Contains("rz-danger", await buttons.Nth(1).GetAttributeAsync("class") ?? "");
            await buttons.Nth(1).ClickAsync();

            // The empty bin: its help line, no action; the link loses its count
            var emptyState = page.Locator(".zauber-ws .zauber-empty");
            await Assertions.Expect(emptyState.Locator("h2")).ToHaveTextAsync("The recycle bin is empty");
            await Assertions.Expect(emptyState.Locator(".zauber-empty-text")).ToHaveTextAsync(
                "Pages you move to the recycle bin wait here until you restore them or delete them for good.");
            await Assertions.Expect(emptyState.Locator("button")).ToHaveCountAsync(0);
            // In a card with its 1px divider edge (guide §6.13; ZA-870: Radzen drew none on a filled card)
            Assert.Equal("1px", await page.Locator(".zauber-ws .rz-card.zauber-box").EvaluateAsync<string>(
                "e => getComputedStyle(e).borderTopWidth"));
            await Assertions.Expect(page.Locator(".zauber-ws-actions")).ToHaveCountAsync(0);
            await Assertions.Expect(link.Locator(".zauber-count")).ToHaveCountAsync(0);
            await AssertNoAxeViolationsAsync(page);
            Assert.Null(await BinPage.StoredAsync(site, party.Id));
            Assert.Null(await BinPage.StoredAsync(site, materials.Id));
            Assert.Null(await BinPage.StoredAsync(site, hemp.Id));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            foreach (var id in new[] { lime.Id, hemp.Id, wood.Id, materials.Id, party.Id })
            {
                await BinPage.DeleteAsync(site, id);
            }
        }
    }

    [Fact]
    public async Task Delete_asks_with_the_page_s_name_and_what_goes_with_it()
    {
        // C15 (c15-a, p08-o): "Delete '{0}'?", with the with-children text for a page with pages below it
        var materials = await site.Data.CreatePageAsync("Materials", site.Data.LegalId);
        var article = await site.Data.CreatePageAsync("Lime plaster, explained", materials.Id);
        await BinPage.BinAsync(site, materials.Id);
        var single = await BinPage.BinnedPageAsync(site, "Old careers page", site.Data.LegalId);
        try
        {
            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await context.NewPageAsync();
            await BinPage.OpenAsync(page);

            await BinPage.OpenRowMenuAsync(page, "Materials");
            await SidebarTree.ChooseAsync(page, "Delete");
            var confirm = await BinPage.ConfirmAsync(page);
            await Assertions.Expect(confirm.Locator("h2")).ToHaveTextAsync("Delete 'Materials'?");
            await Assertions.Expect(confirm.Locator(".zauber-dlg-text")).ToHaveTextAsync(
                "Permanently delete this page and the pages below it? This can't be undone.");
            var buttons = confirm.Locator(".zauber-dlg-btns button");
            await Assertions.Expect(buttons).ToHaveTextAsync(["Cancel", "Delete"]);
            Assert.Contains("rz-danger", await buttons.Nth(1).GetAttributeAsync("class") ?? "");
            await Assertions.Expect(buttons.Nth(0)).ToBeFocusedAsync();

            // Cancel keeps it
            await buttons.Nth(0).ClickAsync();
            await confirm.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
            Assert.True((await BinPage.StoredAsync(site, materials.Id))!.Deleted);

            // A page with nothing below it: the plain text; Delete takes it away for good, and the focus goes on
            await BinPage.OpenRowMenuAsync(page, single.Name!);
            await SidebarTree.ChooseAsync(page, "Delete");
            confirm = await BinPage.ConfirmAsync(page);
            await Assertions.Expect(confirm.Locator("h2")).ToHaveTextAsync("Delete 'Old careers page'?");
            await Assertions.Expect(confirm.Locator(".zauber-dlg-text")).ToHaveTextAsync(
                "Permanently delete this page? This can't be undone.");
            await confirm.Locator(".zauber-dlg-btns button").Nth(1).ClickAsync();
            await Assertions.Expect(BinPage.Row(page, single.Name!)).ToHaveCountAsync(0);
            Assert.Null(await BinPage.StoredAsync(site, single.Id));
            // The focus goes to a neighbouring row's "…", not to the page (guide §9: after a delete, the next item)
            await Assertions.Expect(page.Locator(".zauber-bin-act button:focus")).ToHaveCountAsync(1);
            await Assertions.Expect(page.Locator(".zauber-toasts .zauber-toast-title").Last).ToHaveTextAsync("'Old careers page' deleted");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            foreach (var id in new[] { article.Id, materials.Id, single.Id })
            {
                await BinPage.DeleteAsync(site, id);
            }
        }
    }

    [Fact]
    public async Task Pages_50_rows()
    {
        // 52 pages binned one by one (each at the top of the bin), so the bin has two pages of rows (p08-m)
        var parent = await site.Data.CreatePageAsync("Many binned", site.Data.LegalId);
        var binned = new List<Guid>();
        try
        {
            for (var i = 0; i < 52; i++)
            {
                binned.Add((await BinPage.BinnedPageAsync(site, $"Binned {i:00}", parent.Id)).Id);
            }

            var total = await BinPage.CountAsync(site);
            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await context.NewPageAsync();
            await BinPage.OpenAsync(page);

            await Assertions.Expect(BinPage.Rows(page)).ToHaveCountAsync(50);
            await Assertions.Expect(page.Locator(".zauber-bin-range")).ToHaveTextAsync($"1–50 of {total}");
            await Assertions.Expect(BinPage.Link(page).Locator(".zauber-count")).ToHaveTextAsync(total.ToString(System.Globalization.CultureInfo.InvariantCulture));
            // The newest first: the last one binned heads the first page
            await Assertions.Expect(BinPage.Rows(page).First.Locator("a.zauber-bin-link")).ToHaveTextAsync("Binned 51");

            // The next page: the rest
            await page.Locator(".zauber-bin-pager .rz-pager-next").ClickAsync();
            await Assertions.Expect(page.Locator(".zauber-bin-range")).ToHaveTextAsync($"51–{total} of {total}");
            await Assertions.Expect(BinPage.Rows(page)).ToHaveCountAsync(total - 50);
            await Assertions.Expect(page.Locator(".zauber-bin-pager .rz-pager-page.rz-state-active")).ToHaveTextAsync("2");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            foreach (var id in binned)
            {
                await BinPage.DeleteAsync(site, id);
            }

            await BinPage.DeleteAsync(site, parent.Id);
        }
    }

    [Fact]
    public async Task Plugin_bin_menu_shows_on_row()
    {
        var item = await BinPage.BinnedPageAsync(site, "Press kit 2024", site.Data.LegalId);
        TestBinMenus.Enabled = true;
        try
        {
            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await context.NewPageAsync();
            await BinPage.OpenAsync(page);

            // The plugin's item with the built-in ones, in its part: Restore and it, then Delete after a separator
            Assert.Equal(["Restore", TestBinMenus.RowText, "Delete"], await BinPage.OpenRowMenuAsync(page, item.Name!));
            await SidebarTree.ChooseAsync(page, TestBinMenus.RowText);

            // It ran on the row's item, given as the bin's tree gave it (a TreeBranch with the page's id)
            var toast = page.Locator(".zauber-toasts .zauber-toast").Last;
            await Assertions.Expect(toast.Locator(".zauber-toast-title")).ToHaveTextAsync($"{TestBinMenus.RowText}: {item.Name}");
            await Assertions.Expect(toast).ToContainTextAsync(item.Id.ToString("D"));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            TestBinMenus.Enabled = false;
            await BinPage.DeleteAsync(site, item.Id);
        }
    }

    [Fact]
    public async Task Plugin_root_menu_shows_in_header_actions()
    {
        var item = await BinPage.BinnedPageAsync(site, "Open studio 2024", site.Data.LegalId);
        try
        {
            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await context.NewPageAsync();

            // Without a plugin item for the bin's top level, no Actions
            await BinPage.OpenAsync(page);
            await Assertions.Expect(page.Locator(".zauber-ws-actions [data-zauber-empty-bin]")).ToHaveCountAsync(1);
            await Assertions.Expect(page.Locator(".zauber-ws-actions [data-zauber-actions]")).ToHaveCountAsync(0);

            // With one: an Actions menu after Empty recycle bin, with the plugin's item and not Empty recycle bin,
            // which is the button (RV-28)
            TestBinMenus.Enabled = true;
            await BinPage.OpenAsync(page);
            var actions = page.Locator(".zauber-ws-actions [data-zauber-actions]");
            await Assertions.Expect(actions).ToHaveTextAsync(new System.Text.RegularExpressions.Regex("^Actions"));
            await actions.ClickAsync();
            var menu = page.Locator(".rz-context-menu");
            await Assertions.Expect(menu.Locator("[role=menuitem] .rz-navigation-item-text")).ToHaveTextAsync([TestBinMenus.RootText]);
            await menu.Locator("[role=menuitem]").First.ClickAsync();
            var toast = page.Locator(".zauber-toasts .zauber-toast").Last;
            await Assertions.Expect(toast.Locator(".zauber-toast-title")).ToHaveTextAsync(TestBinMenus.RootText);
            await Assertions.Expect(toast).ToContainTextAsync("Recycle bin");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            TestBinMenus.Enabled = false;
            await BinPage.DeleteAsync(site, item.Id);
        }
    }

    // A binned page opens from its row in the content workspace, read-only (p08-a; guide §6.2, §7.5 C14): Back goes to
    // the bin's page, "Back to Recycle bin" (RV-100); no status badge; the name and every value to read, not to change;
    // the view bar, Actions and the notice with Restore; no footer, so no Save
    [Fact]
    public async Task Binned_page_opens_read_only_with_Back_to_the_bin()
    {
        const string name = "Lime plaster in the bin";
        var item = await BinPage.BinnedPageAsync(site, name, site.Data.LegalId);
        try
        {
            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await context.NewPageAsync();
            await BinPage.OpenAsync(page);
            await BinPage.Row(page, name).Locator("a.zauber-bin-link").ClickAsync();
            await AdminPage.WaitForUrlAsync(page, url => url.EndsWith($"/admin/content/updatecontent/{item.Id}",
                StringComparison.OrdinalIgnoreCase));

            // The header band: Back to the bin's page, the name to read, the view bar and Actions, no status badge
            var head = page.Locator(".zauber-ws-head");
            var back = head.GetByRole(AriaRole.Button, new() { Name = "Back to Recycle bin", Exact = true });
            await Assertions.Expect(back).ToHaveCountAsync(1);
            var nameBox = head.GetByRole(AriaRole.Textbox, new() { Name = "Name", Exact = true });
            await Assertions.Expect(nameBox).ToHaveValueAsync(name);
            await Assertions.Expect(nameBox).Not.ToBeEditableAsync();
            await Assertions.Expect(head.Locator(".zauber-viewbar")).ToHaveCountAsync(1);
            await Assertions.Expect(head.Locator(".zauber-ws-actions")).ToHaveCountAsync(1);
            await Assertions.Expect(head.Locator(".zauber-status-badge, .zauber-unsaved-status")).ToHaveCountAsync(0);

            // The notice with Restore, then the values to read: each editor's read-only state, nothing to change
            await Assertions.Expect(page.Locator(".zauber-recycled-notice")).ToHaveCountAsync(1);
            var card = page.Locator(".zauber-ws-scroll [role=tabpanel]:not([hidden]) .zauber-tabcard");
            foreach (var field in new[] { "Heading", "Intro" })
            {
                var box = card.GetByRole(AriaRole.Textbox, new() { Name = field, Exact = true });
                await Assertions.Expect(box).ToHaveCountAsync(1);
                await Assertions.Expect(box).Not.ToBeEditableAsync();
            }

            // No footer: no Save, no Save and publish, and the canvas ends a step under its last card
            await Assertions.Expect(page.Locator(".zauber-ws > .zauber-footer-actions")).ToHaveCountAsync(0);
            await Assertions.Expect(page.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true })).ToHaveCountAsync(0);
            await Assertions.Expect(page.GetByRole(AriaRole.Button, new() { Name = "Save and publish" })).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator(".zauber-ws-scroll.no-foot")).ToHaveCountAsync(1);
            await AssertNoAxeViolationsAsync(head);

            // Back goes to the bin's page
            await back.ClickAsync();
            await AdminPage.WaitForUrlAsync(page, url => url.EndsWith(BinPage.ContentBin, StringComparison.OrdinalIgnoreCase));
            await Assertions.Expect(BinPage.Row(page, name)).ToHaveCountAsync(1);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await BinPage.DeleteAsync(site, item.Id);
        }
    }

    /// <summary>No axe violation (WCAG 2.2 AA) on the page.</summary>
    internal static async Task AssertNoAxeViolationsAsync(IPage page) => AssertNone(await AxeReport.RunAsync(page));

    /// <summary>No axe violation in one part of the page (a content page's notice or panel: its rich text editor's
    /// "Headings" button is ZA-654, open, R3.18's).</summary>
    internal static async Task AssertNoAxeViolationsAsync(ILocator part) => AssertNone(await AxeReport.RunAsync(part));

    private static void AssertNone(List<AxeViolation> violations) =>
        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations.Select(v =>
            $"{v.Rule} ({v.Impact}): {v.Help} " + string.Join(" | ", v.Nodes.Select(n => $"{n.Target} {n.Html}")))));

    // In the Restore panel: Legal (under Home) chosen, then Restore
    internal static async Task RestoreToLegalAsync(IPage page, ILocator panel)
    {
        var restore = panel.Locator(".zauber-footer-actions button").Filter(new LocatorFilterOptions { HasText = "Restore" });
        // Restore waits for a place (the footer's real condition, guide §2.1)
        Assert.True(await restore.IsDisabledAsync() || await restore.GetAttributeAsync("aria-disabled") == "true");
        var home = panel.Locator(".rz-treenode-content").Filter(new LocatorFilterOptions
            { Has = page.Locator(".zauber-tree-name[title=\"Home\"]") });
        await SidebarTree.ExpandAsync(page, home);
        var legal = panel.Locator(".rz-treenode-content").Filter(new LocatorFilterOptions
            { Has = page.Locator(".zauber-tree-name[title=\"Legal\"]") });
        await legal.ClickAsync();
        await Assertions.Expect(panel.Locator(".zauber-restore-status")).ToContainTextAsync("will be restored in Legal.");
        await restore.ClickAsync();
        await panel.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
    }
}
