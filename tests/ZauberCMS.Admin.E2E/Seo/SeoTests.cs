using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.RecycleBin;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Components.Seo.Models;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Data.Interfaces;
using ZauberCMS.Core.Data.Parameters;
using ZauberCMS.Core.Seo.Interfaces;
using ZauberCMS.Core.Seo.Models;
using ZauberCMS.Core.Seo.Parameters;

namespace ZauberCMS.Admin.E2E.Seo;

/// <summary>
/// UI redesign R7.5 (guide §7.5 C16, §7.10 H07–H09; mock-ups <c>admin/p23-*</c>, <c>p24-*</c>, <c>p25-*</c>,
/// <c>p26-a</c>; RV-43, RV-46): the SEO checker page, the redirects list and its panel, the sitemaps list and its
/// panel, and the SEO checker panel over a page. The tests change the site's redirects, sitemaps and pages (under
/// Legal) and put them back, so they run alone (<see cref="TreeDataChangesCollection"/>).
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class SeoTests(AdminSite site)
{
    private const string Redirects = "/admin/seo/redirects";
    private const string Sitemaps = "/admin/seo/sitemaps";
    private const string Checker = "/admin/seo/pagechecker";

    // ---- Redirects (p24-a, p24-b, p24-e) ----

    [Fact]
    public async Task Add_redirect_and_it_redirects()
    {
        const string from = "/e2e-retired-offer";
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, Redirects);

            // The title only, Create redirect in the header; the sample's redirects with their columns
            await Assertions.Expect(page.Locator(".zauber-ws-head h1")).ToHaveTextAsync("SEO redirects");
            // (a sortable column's text ends with its sort icon's name, which is hidden from screen readers)
            await Assertions.Expect(page.Locator(".zauber-list-wide thead th")).ToHaveTextAsync(
                [new Regex("^Domain"), new Regex("^From URL"), new Regex("^To URL"), new Regex("^Match$"), new Regex("^Type"),
                    new Regex("^Last updated"), new Regex("^Actions$")]);
            // Newest first, Match not sortable
            await Assertions.Expect(page.Locator(".zauber-list-wide thead th[aria-sort=descending]")).ToHaveCountAsync(1);
            await Assertions.Expect(page.Locator(".zauber-list-wide thead th[aria-sort=descending]")).ToContainTextAsync("Last updated");
            await Assertions.Expect(page.Locator(".zauber-list-wide thead th").Nth(3).Locator("button")).ToHaveCountAsync(0);
            var old = Row(page, "/old-about");
            await Assertions.Expect(old.Locator("td")).ToHaveTextAsync(
                [new Regex("^Any$"), new Regex("/old-about"), new Regex("/about-us"), new Regex("^Exact$"),
                    new Regex(@"^Permanent \(301\)$"), new Regex(@"^(Today|Yesterday), \d\d:\d\d$|\d{4}, \d\d:\d\d$"), new Regex(".*")]);
            await Assertions.Expect(Row(page, "/blog").Locator("td").Nth(4)).ToHaveTextAsync("Temporary (302)");
            await AdminSeoAxe.AssertNoViolationsAsync(page);

            // Create redirect: the panel, From URL and To URL required, Permanent on
            await page.Locator(".zauber-ws-actions").GetByRole(AriaRole.Button, new() { Name = "Create redirect" }).ClickAsync();
            var panel = await SidebarTree.PanelAsync(page);
            await Assertions.Expect(panel.Locator(".bm-title")).ToHaveTextAsync("Create redirect");
            await Assertions.Expect(panel.Locator("label.zauber-label .zauber-required-mark")).ToHaveCountAsync(2);
            await Assertions.Expect(panel.GetByRole(AriaRole.Switch, new() { Name = "Permanent redirect" })).ToBeCheckedAsync();
            await AdminSeoAxe.AssertNoViolationsAsync(page);
            await panel.GetByLabel("From URL").FillAsync(from);
            await panel.GetByLabel("To URL").FillAsync("/services");
            await panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save" }).ClickAsync();
            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast.ok .zauber-toast-title")).ToHaveTextAsync("Redirect saved");

            // Listed first (newest), and the filter on From URL finds it alone
            await Assertions.Expect(page.Locator(".zauber-list-wide tbody tr").First).ToContainTextAsync(from);
            await page.GetByRole(AriaRole.Textbox, new() { Name = "Filter redirects by From URL" }).FillAsync("e2e-retired");
            await Assertions.Expect(page.Locator(".zauber-list-wide tbody tr")).ToHaveCountAsync(1);
            await Assertions.Expect(Row(page, from)).ToContainTextAsync("Permanent (301)");

            // It redirects: the From URL answers with a permanent redirect to the To URL
            var response = await context.APIRequest.GetAsync(from, new() { MaxRedirects = 0 });
            Assert.Equal(301, response.Status);
            Assert.EndsWith("/services", response.Headers["location"], StringComparison.Ordinal);

            // Edit from its name: "Edit redirect" with the From URL under the title
            await Row(page, from).GetByRole(AriaRole.Button, new() { Name = from, Exact = true }).ClickAsync();
            panel = await SidebarTree.PanelAsync(page);
            await Assertions.Expect(panel.Locator(".bm-title")).ToHaveTextAsync("Edit redirect");
            await Assertions.Expect(panel.Locator(".zauber-panel-subtitle")).ToHaveTextAsync(from);
            await SidebarTree.ClosePanelAsync(page);

            // Its "…": the From URL, then Delete in red; Delete asks first (p24-e), a red Delete, then it is gone and
            // the focus goes to Create redirect (no row is left in the filtered list)
            var more = Row(page, from).GetByRole(AriaRole.Button, new() { Name = $"Actions for {from}" });
            await more.ClickAsync();
            await Assertions.Expect(page.Locator(".is-row-menu .zauber-menu-title")).ToHaveTextAsync(from);
            await Assertions.Expect(page.Locator(".is-row-menu .zauber-menu-item--danger")).ToContainTextAsync("Delete");
            await page.Locator(".is-row-menu").GetByRole(AriaRole.Menuitem, new() { Name = "Delete" }).ClickAsync();
            var confirm = await BinPage.ConfirmAsync(page);
            await Assertions.Expect(confirm.Locator("h2")).ToHaveTextAsync($"Delete '{from}'?");
            await Assertions.Expect(confirm.Locator(".zauber-dlg-text")).ToHaveTextAsync(
                $"Delete the redirect from {from} to /services? This can't be undone.");
            var buttons = confirm.Locator(".zauber-dlg-btns button");
            await Assertions.Expect(buttons).ToHaveTextAsync(["Cancel", "Delete"]);
            Assert.Contains("rz-danger", await buttons.Nth(1).GetAttributeAsync("class") ?? "");
            await buttons.Nth(1).ClickAsync();
            await Assertions.Expect(Row(page, from)).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator(".zauber-list .zauber-empty h2")).ToHaveTextAsync("No redirects match “e2e-retired”");
            await page.WaitForFunctionAsync("() => document.activeElement?.id === 'seoCreateRedirect'");
            Assert.Empty(await StoredRedirectsAsync(from));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteStoredRedirectsAsync(from);
        }
    }

    [Fact]
    public async Task Redirect_loop_refused_under_To_URL()
    {
        // The sample sends /old-about to /about-us: /about-us to /old-about would go round in circles (p24-d)
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, Redirects);
        await page.Locator(".zauber-ws-actions").GetByRole(AriaRole.Button, new() { Name = "Create redirect" }).ClickAsync();
        var panel = await SidebarTree.PanelAsync(page);
        await panel.GetByLabel("From URL").FillAsync("/about-us");
        await panel.GetByLabel("To URL").FillAsync("/old-about");
        await panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save" }).ClickAsync();

        // The summary and the message under To URL; the panel stays open; no toast
        var to = panel.GetByLabel("To URL");
        await Assertions.Expect(to).ToHaveAttributeAsync("aria-invalid", "true");
        var message = panel.Locator("#redirectToUrl-error");
        await Assertions.Expect(message).ToContainTextAsync("leads back to /about-us through other redirects");
        Assert.Contains("redirectToUrl-error", await to.GetAttributeAsync("aria-describedby") ?? "");
        await Assertions.Expect(panel.Locator(".zauber-form-errors")).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast")).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(1);
        await AdminSeoAxe.AssertNoViolationsAsync(page);
        Assert.DoesNotContain(await StoredRedirectsAsync("/about-us"), r => r.ToUrl == "/old-about");
        await AdminPage.AssertNoErrorAsync(page);
    }

    [Fact]
    public async Task Redirect_deleted_by_keyboard_gives_the_focus_to_the_next_row()
    {
        // Two of the test's own, the newest first; filtered to them
        var older = await SaveRedirectAsync("/e2e-keys-older", "/services");
        var newer = await SaveRedirectAsync("/e2e-keys-newer", "/services");
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, Redirects);
            await page.GetByRole(AriaRole.Textbox, new() { Name = "Filter redirects by From URL" }).FillAsync("e2e-keys");
            await Assertions.Expect(page.Locator(".zauber-list-wide tbody tr")).ToHaveCountAsync(2);

            // The row's "…" by keyboard: Enter opens its menu, Enter runs Delete, the confirm's focus is on Cancel, Tab
            // and Enter delete; the focus then is on the row now in its place (guide §9)
            var more = page.GetByRole(AriaRole.Button, new() { Name = $"Actions for {newer.FromUrl}" });
            await more.FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator(".is-row-menu")).ToBeVisibleAsync();
            await page.WaitForFunctionAsync("() => !!document.activeElement?.closest('.rz-context-menu')");
            await page.Keyboard.PressAsync("Enter");
            var confirm = await BinPage.ConfirmAsync(page);
            await Assertions.Expect(confirm.GetByRole(AriaRole.Button, new() { Name = "Cancel" })).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(confirm.GetByRole(AriaRole.Button, new() { Name = "Delete" })).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator(".zauber-list-wide tbody tr")).ToHaveCountAsync(1);
            await Assertions.Expect(page.GetByRole(AriaRole.Button, new() { Name = $"Actions for {older.FromUrl}" })).ToBeFocusedAsync();
            Assert.Empty(await StoredRedirectsAsync(newer.FromUrl!));

            // Enter on a From URL opens it; Escape closes the panel and the focus comes back to it
            var open = page.GetByRole(AriaRole.Button, new() { Name = older.FromUrl!, Exact = true });
            await open.FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            var panel = await SidebarTree.PanelAsync(page);
            await Assertions.Expect(panel.Locator(".bm-title")).ToHaveTextAsync("Edit redirect");
            await SidebarTree.ClosePanelAsync(page);
            await Assertions.Expect(open).ToBeFocusedAsync();
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteStoredRedirectsAsync(older.FromUrl!);
            await DeleteStoredRedirectsAsync(newer.FromUrl!);
        }
    }

    [Fact]
    public async Task At_390_the_lists_are_stacked_with_44px_targets()
    {
        await using var context = await site.NewContextAsync(390, 844);
        var page = await context.NewPageAsync();

        // Redirects (p24-g): the From URL, the arrow and To URL, then the type; a 44px "…"
        await AdminPage.GotoAsync(page, Redirects);
        var rows = page.Locator(".zauber-list-narrow li");
        await Assertions.Expect(rows.First).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator(".zauber-list-wide")).ToBeHiddenAsync();
        var old = rows.Filter(new() { HasText = "/old-about" });
        await Assertions.Expect(old).ToContainTextAsync("/about-us");
        await Assertions.Expect(old).ToContainTextAsync("Permanent (301)");
        var more = old.GetByRole(AriaRole.Button, new() { Name = "Actions for /old-about" });
        Assert.Equal(44, (await more.BoundingBoxAsync())!.Height, 0.5);
        Assert.True((await page.GetByRole(AriaRole.Textbox, new() { Name = "Filter redirects by From URL" }).BoundingBoxAsync())!.Height >= 44);
        await AdminSeoAxe.AssertNoViolationsAsync(page);

        // Sitemaps: the name, then the website root and the file
        await AdminPage.GotoAsync(page, Sitemaps);
        var sitemap = page.Locator(".zauber-list-narrow li").First;
        await Assertions.Expect(sitemap).ToContainTextAsync("Main sitemap");
        await Assertions.Expect(sitemap).ToContainTextAsync("Home · /main-sitemap.xml");
        await AdminSeoAxe.AssertNoViolationsAsync(page);

        // The SEO checker (p23-f): the box and a full-width Run stacked, 44px high
        await AdminPage.GotoAsync(page, Checker);
        var address = page.GetByRole(AriaRole.Textbox, new() { Name = "Page address" });
        var run = page.Locator("[data-zauber-seo-run]");
        var box = (await address.BoundingBoxAsync())!;
        var button = (await run.BoundingBoxAsync())!;
        Assert.True(box.Height >= 44 && button.Height >= 44, $"{box.Height} {button.Height}");
        Assert.True(button.Y > box.Y + box.Height - 1, "Run is not under the box");
        Assert.Equal(box.Width, button.Width, 1);
        await AdminSeoAxe.AssertNoViolationsAsync(page);
        await AdminPage.AssertNoErrorAsync(page);
    }

    [Fact]
    public async Task Page_checker_runs_by_keyboard()
    {
        var made = await CheckedPageAsync("SEO checker keys");
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, Checker);
            var address = page.GetByRole(AriaRole.Textbox, new() { Name = "Page address" });
            await address.FocusAsync();
            await page.Keyboard.TypeAsync(made.Url);
            await page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(page.Locator("[data-zauber-seo-run]")).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator("[data-zauber-seo-results] li[data-zauber-seo-status]")
                .Filter(new() { HasText = "Keyword match check" })).ToHaveCountAsync(1, new() { Timeout = 60_000 });
            // The focus stays on Run, which is idle again once the checks are done
            await Assertions.Expect(page.Locator("[data-zauber-seo-run]")).Not.ToHaveAttributeAsync("aria-busy", "true", new() { Timeout = 60_000 });
            await Assertions.Expect(page.Locator("[data-zauber-seo-run]")).ToBeFocusedAsync();
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(made.Id);
        }
    }

    // ZA-1218: Stop is drawn only while the checks run, so pressing it, or the run ending while it had the focus, took
    // the focused button away and the focus fell to the page. Run, beside it, takes the focus then
    [Fact]
    public async Task Page_checker_stop_by_keyboard_gives_the_focus_to_run()
    {
        var made = await CheckedPageAsync("SEO checker stop keys");
        HeldSeoCheck.Hold(made.Url);
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, Checker);
            var run = page.Locator("[data-zauber-seo-run]");
            var stop = page.Locator("[data-zauber-seo-stop]");
            await page.GetByRole(AriaRole.Textbox, new() { Name = "Page address" }).FocusAsync();
            await page.Keyboard.TypeAsync(made.Url);
            await page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(run).ToBeFocusedAsync();

            // Run, Tab to Stop beside it, Enter: stopped, and the focus on Run
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(stop).ToBeVisibleAsync(new() { Timeout = 30_000 });
            await page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(stop).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator(".zauber-seo-notice")).ToContainTextAsync("The checks were stopped.");
            await Assertions.Expect(stop).ToHaveCountAsync(0);
            await Assertions.Expect(run).ToBeFocusedAsync();

            // Run again; the checks end while Stop has the focus: the focus on Run
            HeldSeoCheck.Hold(made.Url);
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(stop).ToBeVisibleAsync(new() { Timeout = 30_000 });
            await page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(stop).ToBeFocusedAsync();
            HeldSeoCheck.Release(made.Url);
            await Assertions.Expect(stop).ToHaveCountAsync(0, new() { Timeout = 60_000 });
            await Assertions.Expect(run).ToBeFocusedAsync();
            await Assertions.Expect(page.Locator("[data-zauber-seo-results] li[data-zauber-seo-status]")
                .Filter(new() { HasText = "Keyword match check" })).ToHaveCountAsync(1);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            HeldSeoCheck.Release(made.Url);
            await site.Data.DeletePageAsync(made.Id);
        }
    }

    // ---- Sitemaps (p25-a…p25-d) ----

    [Fact]
    public async Task New_sitemap_lists_page()
    {
        var stored = await StoredSitemapsAsync();
        await SaveSitemapsAsync("[]");
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, Sitemaps);

            // No sitemaps: the title "Sitemaps", the empty state (p25-d)
            await Assertions.Expect(page.Locator(".zauber-ws-head h1")).ToHaveTextAsync("Sitemaps");
            await Assertions.Expect(page.Locator(".zauber-list .zauber-empty h2")).ToHaveTextAsync("No sitemaps yet");
            await AdminSeoAxe.AssertNoViolationsAsync(page);

            // Create sitemap: Save waits for a website root and says why (p25-c)
            await page.Locator(".zauber-ws-actions").GetByRole(AriaRole.Button, new() { Name = "Create sitemap" }).ClickAsync();
            var panel = await SidebarTree.PanelAsync(page);
            await Assertions.Expect(panel.Locator(".bm-title")).ToHaveTextAsync("Create sitemap");
            var save = panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save" });
            await Assertions.Expect(save).ToBeDisabledAsync();
            await Assertions.Expect(panel.Locator(".zauber-footer-actions")).ToContainTextAsync("Choose a website root first");
            await AdminSeoAxe.AssertNoViolationsAsync(page);

            // Website root: Home, from the content picker
            await panel.GetByRole(AriaRole.Button, new() { Name = "Add content" }).ClickAsync();
            var picker = page.Locator("[data-zauber-panel]").Last;
            await Assertions.Expect(picker.Locator(".bm-title")).ToHaveTextAsync("Choose content");
            await picker.Locator(".zauber-tree-name[title=\"Home\"]").ClickAsync();
            await picker.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Choose" }).ClickAsync();
            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(1);
            await Assertions.Expect(panel.Locator(".zauber-picked-name")).ToHaveTextAsync("Home");

            // The rest of the rows: the domain filled in, the file named as the name is typed, page types only
            await Assertions.Expect(panel.GetByLabel("Domain")).ToHaveValueAsync(site.BaseUrl);
            await panel.GetByLabel("Name").FillAsync("E2E sitemap");
            await Assertions.Expect(panel.Locator("#sitemapNameHelp")).ToHaveTextAsync("The file is named after it: /e2e-sitemap.xml.");
            var types = panel.Locator(".zauber-listbox");
            await Assertions.Expect(types.GetByRole(AriaRole.Option, new() { Name = "Content page", Exact = true })).ToHaveCountAsync(1);
            // An element type (a block) and a composition have no address: not listed (ZA-1183)
            await Assertions.Expect(types.GetByRole(AriaRole.Option, new() { Name = "Text block", Exact = true })).ToHaveCountAsync(0);
            await Assertions.Expect(types.GetByRole(AriaRole.Option, new() { Name = "SEO", Exact = true })).ToHaveCountAsync(0);
            await types.GetByRole(AriaRole.Option, new() { Name = "Content page", Exact = true }).ClickAsync();
            await AdminSeoAxe.AssertNoViolationsAsync(page);
            await save.ClickAsync();
            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);

            // The list: Name, Website root, File (p25-a)
            await Assertions.Expect(page.Locator(".zauber-list-wide thead th")).ToHaveTextAsync(["Name", "Website root", "File", "Actions"]);
            await Assertions.Expect(page.Locator(".zauber-list-wide tbody tr td").Nth(0)).ToHaveTextAsync("E2E sitemap");
            await Assertions.Expect(page.Locator(".zauber-list-wide tbody tr td").Nth(1)).ToHaveTextAsync("Home");
            await Assertions.Expect(page.Locator(".zauber-list-wide tbody tr td").Nth(2)).ToHaveTextAsync("/e2e-sitemap.xml");
            var saved = Assert.Single(JsonSerializer.Deserialize<List<SeoSitemap>>(await StoredSitemapsAsync())!);
            Assert.Equal(site.Data.HomeId, saved.RootContentId);
            Assert.Equal("e2e-sitemap", saved.FileName);
            Assert.Equal([site.Data.ContentPageTypeId], saved.ContentTypeIds);
            await AdminSeoAxe.AssertNoViolationsAsync(page);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await SaveSitemapsAsync(stored);
        }
    }

    // ---- The SEO checker page (p23-a…p23-e) and panel (p26-a) ----

    [Fact]
    public async Task Page_checker_runs()
    {
        var made = await CheckedPageAsync("SEO checker page");
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, Checker);

            // The title "SEO checker"; the address as a labelled row with its help; no results yet (p23-a)
            await Assertions.Expect(page.Locator(".zauber-ws-head h1")).ToHaveTextAsync("SEO checker");
            var address = page.GetByRole(AriaRole.Textbox, new() { Name = "Page address" });
            await Assertions.Expect(address).ToHaveAttributeAsync("inputmode", "url");
            await Assertions.Expect(page.Locator("[data-zauber-seo-results]")).ToHaveCountAsync(0);
            await AdminSeoAxe.AssertNoViolationsAsync(page);

            // An address without its scheme: the field's error, the focus on the box (p23-e)
            await address.FillAsync("example.com/about");
            await page.Locator("[data-zauber-seo-run]").ClickAsync();
            await Assertions.Expect(address).ToHaveAttributeAsync("aria-invalid", "true");
            await Assertions.Expect(page.Locator(".zauber-field-message")).ToContainTextAsync(
                "Enter the full address of the page, starting with http:// or https://");
            await Assertions.Expect(address).ToBeFocusedAsync();
            await AdminSeoAxe.AssertNoViolationsAsync(page);

            // The page's address: each check's result as a row, in the Results card (p23-c)
            await address.FillAsync(made.Url);
            await page.Locator("[data-zauber-seo-run]").ClickAsync();
            var results = page.Locator("[data-zauber-seo-results]");
            await Assertions.Expect(results.Locator("li[data-zauber-seo-status]").Filter(new() { HasText = "H1 checker" }))
                .ToHaveCountAsync(1, new() { Timeout = 60_000 });
            await Assertions.Expect(page.Locator("[data-zauber-seo-run]")).Not.ToHaveAttributeAsync("aria-busy", "true", new() { Timeout = 60_000 });
            await Assertions.Expect(page.Locator(".zauber-box h2").Filter(new() { HasText = "Results" })).ToHaveCountAsync(1);
            await Assertions.Expect(page.Locator(".zauber-field-message")).ToHaveCountAsync(0);
            // The kind in words for a screen reader; the word count check says it passed or why not (ZA-1182)
            await Assertions.Expect(results.Locator("li").Filter(new() { HasText = "Word count check" })).ToHaveCountAsync(1);
            await Assertions.Expect(results.Locator(".zauber-visually-hidden").First).ToHaveTextAsync(new Regex("^(Success|Warning|Error|Information):"));
            await AdminSeoAxe.AssertNoViolationsAsync(page);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(made.Id);
        }
    }

    [Fact]
    public async Task SeoChecker_panel_runs_on_open()
    {
        var made = await CheckedPageAsync("SEO checker panel");
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/content");
            await SidebarTree.ExpandAsync(page, SidebarTree.Row(page, site.Data.HomeId));
            await SidebarTree.ExpandAsync(page, SidebarTree.Row(page, site.Data.LegalId));
            var row = SidebarTree.Row(page, made.Id);
            await (await SidebarTree.ActionAsync(row, "more")).ClickAsync();
            await SidebarTree.ChooseAsync(page, "SEO checker");

            // The panel: "SEO checker" with the page's name under it, its address filled in, and the checks running
            // without Run being pressed (C16, p26-a)
            var panel = await SidebarTree.PanelAsync(page);
            await Assertions.Expect(panel.Locator(".bm-title")).ToHaveTextAsync("SEO checker");
            await Assertions.Expect(panel.Locator(".zauber-panel-subtitle")).ToHaveTextAsync(made.Name);
            await Assertions.Expect(panel.GetByRole(AriaRole.Textbox, new() { Name = "Page address" })).ToHaveValueAsync(made.Url);
            var results = panel.Locator("[data-zauber-seo-results]");
            await Assertions.Expect(results.Locator("li[data-zauber-seo-status]").Filter(new() { HasText = "H1 checker" }))
                .ToHaveCountAsync(1, new() { Timeout = 60_000 });
            await Assertions.Expect(panel.Locator("[data-zauber-seo-run]")).Not.ToHaveAttributeAsync("aria-busy", "true", new() { Timeout = 60_000 });
            // The results card's title is an h3 under the panel's h2
            await Assertions.Expect(panel.Locator(".zauber-box h3").Filter(new() { HasText = "Results" })).ToHaveCountAsync(1);
            await AdminSeoAxe.AssertNoViolationsAsync(page);

            // Close, in the footer
            await panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Close" }).ClickAsync();
            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(made.Id);
        }
    }

    // A published page with a view under Legal (the SEO checker's menu item needs one), and its address
    private async Task<(Guid Id, string Name, string Url)> CheckedPageAsync(string name)
    {
        var created = await site.Data.CreatePageAsync(name, site.Data.LegalId);
        var content = await site.Data.AsAdministratorAsync(async sp =>
        {
            var stored = await site.Data.GetPageAsync(created.Id);
            stored!.ViewComponent = "Sample.Views.ContentPageView";
            var saved = await sp.GetRequiredService<IContentService>().SaveContentAsync(
                new SaveContentParameters { Content = stored });
            return saved.Entity ?? stored;
        });
        return (created.Id, name, $"{site.BaseUrl}/{content.Url}");
    }

    private static ILocator Row(IPage page, string from) =>
        page.Locator(".zauber-list-wide tbody tr").Filter(new() { Has = page.Locator($"button[title=\"{from}\"]") });

    private Task<SeoRedirect> SaveRedirectAsync(string from, string to) =>
        site.Data.AsAdministratorAsync(async sp => (await sp.GetRequiredService<ISeoService>().SaveRedirectAsync(
            new SaveRedirectParameters { Redirect = new SeoRedirect { Name = from, FromUrl = from, ToUrl = to } })).Entity
            ?? throw new InvalidOperationException($"The redirect {from} was not saved"));

    private Task<List<SeoRedirect>> StoredRedirectsAsync(string from) =>
        site.Data.AsAdministratorAsync(async sp => (await sp.GetRequiredService<ISeoService>()
                .QueryRedirectsAsync(new QueryRedirectsParameters { Cached = false }))
            .Where(r => r.FromUrl == from).ToList());

    private async Task DeleteStoredRedirectsAsync(string from)
    {
        foreach (var redirect in await StoredRedirectsAsync(from))
        {
            await site.Data.AsAdministratorAsync(async sp =>
            {
                await sp.GetRequiredService<ISeoService>().DeleteRedirectAsync(new DeleteRedirectParameters { Id = redirect.Id });
                return true;
            });
        }
    }

    private Task<string> StoredSitemapsAsync() =>
        site.Data.AsAdministratorAsync(async sp => (await sp.GetRequiredService<IDataService>()
            .GetGlobalDataAsync(new GetGlobalDataParameters { Alias = SeoConstants.SeoSitemapName, Cached = false }))?.Data ?? "[]");

    private Task SaveSitemapsAsync(string json) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            await sp.GetRequiredService<IDataService>().SaveGlobalDataAsync(
                new SaveGlobalDataParameters { Alias = SeoConstants.SeoSitemapName, Data = json });
            return true;
        });
}

/// <summary>Axe (WCAG 2.2 AA) on the SEO screens, with the rule's nodes in the message.</summary>
internal static class AdminSeoAxe
{
    public static Task AssertNoViolationsAsync(IPage page) => RecycleBinPageTests.AssertNoAxeViolationsAsync(page);
}
