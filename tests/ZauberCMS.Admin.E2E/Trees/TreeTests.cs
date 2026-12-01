using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;

namespace ZauberCMS.Admin.E2E.Trees;

/// <summary>
/// Roadmap R2.5 and R2.8 (guide §7.2, mock-ups <c>02b-tree-states</c>, <c>shell/b05-a</c>…<c>b07-a</c>): the tree's
/// states on the running admin. "Show N more" loads a level's next page; the page open in the editor with changes not
/// saved has the amber dot until it is saved; a draft's name is italic, a protected page has a lock, each said in words;
/// a long name has its tooltip; Global settings, a link, is marked as the current page; the rows run the sidebar's
/// width. Pages a test changes are its own, under Legal, deleted when it is done.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class TreeTests(AdminSite site)
{
    private static async Task OpenLegalAsync(IPage page, AdminSite site)
    {
        await SidebarTree.ExpandAsync(page, SidebarTree.Row(page, site.Data.HomeId));
        await SidebarTree.ExpandAsync(page, SidebarTree.Row(page, site.Data.LegalId));
    }

    [Fact]
    public async Task Show_more_loads_next_page()
    {
        // A level of 102 pages: the first 100, then "Show 2 more (2 not shown)"
        var parent = await site.Data.CreatePageAsync("Many children", site.Data.LegalId);
        try
        {
            var children = new List<Guid>();
            for (var i = 0; i < 102; i++)
            {
                children.Add((await site.Data.CreatePageAsync($"Child {i:000}", parent.Id)).Id);
            }

            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/content");
            await OpenLegalAsync(page, site);
            await SidebarTree.ExpandAsync(page, SidebarTree.Row(page, parent.Id));

            var more = page.Locator(".rz-sidebar .zauber-tree-load-more");
            await more.WaitForAsync();
            Assert.Equal("Show 2 more (2 not shown)", (await more.InnerTextAsync()).Trim());
            Assert.Equal(0, await SidebarTree.Row(page, children[100]).CountAsync());
            // The row may wrap: it is not kept on one line (R2.5)
            Assert.Equal("normal", await more.EvaluateAsync<string>("e => getComputedStyle(e).whiteSpace"));

            await more.ClickAsync();
            await SidebarTree.Row(page, children[101]).WaitForAsync();
            Assert.Equal(0, await page.Locator(".rz-sidebar .zauber-tree-load-more").CountAsync());
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(parent.Id);
        }
    }

    [Fact]
    public async Task Editing_shows_unsaved_dot_and_save_clears_it()
    {
        var edited = await site.Data.CreatePageAsync("Unsaved dot page", site.Data.LegalId);
        try
        {
            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{edited.Id}");
            var row = SidebarTree.Row(page, edited.Id);
            await row.WaitForAsync();
            Assert.Equal(0, await row.Locator(".zauber-tree-unsaved").CountAsync());

            // A change, sent when the name box is left: the dot, said as ", unsaved changes"
            var name = page.Locator("input.zauber-name-field");
            await name.FillAsync("Unsaved dot page, edited");
            await name.PressAsync("Tab");
            var dot = row.Locator(".zauber-tree-unsaved");
            await dot.WaitForAsync();
            Assert.Equal(", unsaved changes", (await dot.InnerTextAsync()).Trim());

            // Saved (as a draft, Save): no dot
            await page.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
            await page.WaitForFunctionAsync("() => !document.querySelector('.rz-sidebar .zauber-tree-unsaved')");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(edited.Id);
        }
    }

    [Fact]
    public async Task Draft_and_protected_pages_say_so_and_long_names_have_a_tooltip()
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await SidebarTree.ExpandAsync(page, SidebarTree.Row(page, site.Data.HomeId));

        // Never published: italic, in the secondary text colour, ", draft" (ZA-702: no status dot is drawn any more)
        var draft = SidebarTree.Row(page, "Upcoming event");
        Assert.Contains(", draft", await draft.InnerTextAsync());
        var name = draft.Locator(".zauber-tree-name");
        Assert.Equal("italic", await name.EvaluateAsync<string>("e => getComputedStyle(e).fontStyle"));
        Assert.Equal(0, await page.Locator(".rz-sidebar .zauber-status-mark").CountAsync());
        // Published with a saved draft: the same treatment, said as such
        Assert.Contains(", published, with changes", await SidebarTree.Row(page, "Pricing").InnerTextAsync());

        // Public access set: a lock at the row's end, ", protected" (ZA-703: the type icon is no longer recoloured)
        var members = SidebarTree.Row(page, site.Data.MembersAreaId);
        Assert.Equal(1, await members.Locator(".zauber-tree-state .rzi").CountAsync());
        Assert.Contains(", protected", await members.InnerTextAsync());

        // Every name carries its whole text as its tooltip
        Assert.Equal("Members area", await members.Locator(".zauber-tree-name").GetAttributeAsync("title"));

        // ZA-704: the rows run the sidebar's width (the tree is not as narrow as its widest name)
        var widths = await page.EvaluateAsync<double[]>(
            "() => [document.querySelector('.zauber-sidebar-scroll').clientWidth, document.querySelector('.rz-sidebar .rz-tree').getBoundingClientRect().width]");
        Assert.True(widths[1] >= widths[0] - 32, $"The tree is {widths[1]}px in a {widths[0]}px sidebar");
        await AdminPage.AssertNoErrorAsync(page);
    }

    [Fact]
    public async Task Global_settings_is_the_current_page_when_it_is_open()
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/settings/globalsettings");
        var link = page.Locator(".rz-sidebar a.zauber-tree-button");
        await link.WaitForAsync();
        Assert.Equal("page", await link.GetAttributeAsync("aria-current"));
        Assert.Contains("rz-treenode-content-selected", await link.GetAttributeAsync("class") ?? "");

        await AdminPage.GotoAsync(page, "/admin/settings/auditlog");
        await page.WaitForFunctionAsync("() => !document.querySelector('.rz-sidebar a.zauber-tree-button[aria-current]')");
    }

    [Fact]
    public async Task Each_section_has_its_actions_where_the_mock_ups_put_them()
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();

        // One nav group: its "…" and "+" on the section's header; no caption repeats the section's name
        foreach (var (path, section) in new[] { ("/admin/content", "Content"), ("/admin/media", "Media"), ("/admin/users", "Users") })
        {
            await AdminPage.GotoAsync(page, path);
            var head = page.Locator(".rz-sidebar .zauber-sidebar-head");
            await head.WaitForAsync();
            Assert.Equal(section, (await head.Locator(".zauber-sidebar-title").InnerTextAsync()).Trim());
            Assert.Equal(1, await head.Locator($"button[aria-label=\"Actions for {section}\"]").CountAsync());
            Assert.Equal(1, await head.Locator($"button[aria-label=\"Create in {section}\"]").CountAsync());
            Assert.Equal(0, await page.Locator(".rz-sidebar .zauber-group-head .zauber-group-actions").CountAsync());
        }

        // Users' one group is captioned Roles
        Assert.Equal("Roles", (await page.Locator(".rz-sidebar .zauber-group-head").InnerTextAsync()).Trim());

        // Several groups: none on the header, each caption has its own (Settings: only Languages has actions)
        await AdminPage.GotoAsync(page, "/admin/structure");
        await page.Locator(".rz-sidebar .zauber-group-head").First.WaitForAsync();
        Assert.Equal(0, await page.Locator(".rz-sidebar .zauber-sidebar-head button").CountAsync());
        Assert.Equal(3, await page.Locator(".rz-sidebar .zauber-group-head .zauber-group-actions").CountAsync());

        await AdminPage.GotoAsync(page, "/admin/settings/auditlog");
        await page.Locator(".rz-sidebar .zauber-group-head").First.WaitForAsync();
        Assert.Equal(["Languages"], (await page.Locator(".rz-sidebar .zauber-group-head:has(.zauber-group-actions) .zauber-group-label")
            .AllInnerTextsAsync()).Select(t => t.Trim()).ToList());
        await AdminPage.AssertNoErrorAsync(page);
    }
}
