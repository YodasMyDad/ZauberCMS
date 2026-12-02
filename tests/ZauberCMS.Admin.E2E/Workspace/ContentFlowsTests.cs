using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Languages.Interfaces;
using ZauberCMS.Core.Languages.Parameters;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Parameters;
using ZauberCMS.Core.Shared.Services;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Admin.E2E.Workspace;

/// <summary>
/// The content flows (Roadmap R3.16, guide §7.5; mock-ups workspace/c08–c12, screens-05-12/s09-*; RV-29): Create,
/// Copy, Move, Sort children, Public access, Culture and hostnames and the list view, each from the tree's "…" or the
/// page, run end to end and checked in the store. The pages a test changes are its own, under Legal (a node the
/// snapshot screens leave closed) or a root page of its own, deleted when it is done; so the class runs with the tree
/// tests that add pages (TreeDataChangesCollection), never beside a test that counts the sample site's pages.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class ContentFlowsTests(AdminSite site)
{
    // An in-page navigation changes the address without a load
    private static readonly PageWaitForURLOptions Commit = new() { WaitUntil = WaitUntilState.Commit };

    private async Task<IPage> OpenContentAsync(IBrowserContext context)
    {
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await SidebarTree.ExpandAsync(page, SidebarTree.Row(page, site.Data.HomeId));
        return page;
    }

    // A page's row under Legal in the sidebar, Legal opened
    private async Task<ILocator> LegalChildAsync(IPage page, Guid id)
    {
        await SidebarTree.ExpandAsync(page, SidebarTree.Row(page, site.Data.LegalId));
        var row = SidebarTree.Row(page, id);
        await row.WaitForAsync();
        return row;
    }

    private static async Task<ILocator> ChooseFromMenuAsync(IPage page, ILocator row, string action)
    {
        await (await SidebarTree.ActionAsync(row, "more")).ClickAsync();
        await SidebarTree.ChooseAsync(page, action);
        return await SidebarTree.PanelAsync(page);
    }

    // A tree row in a panel's place picker, by its item's id
    private static ILocator PlaceRow(ILocator panel, Guid id) =>
        panel.Locator(".zauber-place-pick .rz-treenode-content")
            .Filter(new LocatorFilterOptions { Has = panel.Page.Locator($"[data-zauber-tree-item=\"{id:D}\"]") });

    private static async Task ExpandPlaceAsync(ILocator panel, Guid id)
    {
        var row = PlaceRow(panel, id);
        await row.WaitForAsync();
        if (await row.GetAttributeAsync("aria-expanded") != "true")
        {
            await row.Locator(".rz-tree-toggler").ClickAsync();
            await Assertions.Expect(row).ToHaveAttributeAsync("aria-expanded", "true");
        }
    }

    private static ILocator Footer(ILocator panel) => panel.Locator(".zauber-footer-actions").Last;

    // What read gives once it gives expected, or what it gives after ten seconds
    private static async Task<string> EventuallyAsync(Func<Task<string>> read, string expected)
    {
        var value = await read();
        for (var i = 0; i < 50 && value != expected; i++)
        {
            await Task.Delay(200);
            value = await read();
        }

        return value;
    }

    private static ILocator Toast(IPage page, string title) =>
        page.Locator(".zauber-toasts > .zauber-toast").Filter(new LocatorFilterOptions { HasText = title });

    private Task<List<ContentItem>> ChildrenAsync(Guid parentId) =>
        site.Data.AsAdministratorAsync(async sp => (await sp.GetRequiredService<IContentService>()
                .QueryContentAsync(new QueryContentParameters
                    { WhereClause = c => c.ParentId == parentId, IncludeUnpublished = true, AmountPerPage = 100 }))
            .Items.OrderBy(c => c.SortOrder).ToList());

    private Task<ContentType> TypeAsync(string alias) =>
        site.Data.AsAdministratorAsync(async sp => (await sp.GetRequiredService<IContentService>()
            .QueryContentTypesAsync(new QueryContentTypesParameters { WhereClause = t => t.Alias == alias, AmountPerPage = 1 }))
            .Items.Single());

    // A page of the given type (the sample's helper makes Content pages only). At the top level, saved through the
    // service. Under a page (Legal: its type takes Content pages only), where a save refuses a type that isn't allowed
    // (ZA-915), it is saved as a Content page and given its type in the database: a page whose type the rules no
    // longer allow where it is, as a site has once its types change, which the pickers must grey out and the service
    // must refuse to move into (ZA-842)
    private async Task<ContentItem> PageOfTypeAsync(string name, Guid typeId, Guid? parentId)
    {
        if (parentId is not { } id)
        {
            return await site.Data.AsAdministratorAsync(async sp =>
            {
                var result = await sp.GetRequiredService<IContentService>().SaveContentAsync(new SaveContentParameters
                {
                    Content = new ContentItem { Name = name, ContentTypeId = typeId, IsRootContent = true, Published = true }
                });
                return result.Entity ?? throw new InvalidOperationException(string.Join("; ", result.Messages.Select(m => m.Message)));
            });
        }

        var page = await site.Data.CreatePageAsync(name, id);
        await site.Data.AsAdministratorAsync(async sp =>
        {
            var db = sp.GetRequiredService<IZauberDbContext>();
            var type = await db.ContentTypes.AsNoTracking().SingleAsync(t => t.Id == typeId);
            var row = await db.Contents.Include(c => c.PropertyData).SingleAsync(c => c.Id == page.Id);
            row.ContentTypeId = type.Id;
            row.ContentTypeAlias = type.Alias;
            // The Content page's values are not this type's
            db.ContentPropertyValues.RemoveRange(row.PropertyData);
            var saved = await db.SaveChangesAsync();
            sp.GetRequiredService<ICacheService>().ClearCachedItemsWithPrefix(nameof(ZauberCMS.Core.Content.Models.Content));
            return saved;
        });
        return await site.Data.GetPageAsync(page.Id) ?? throw new InvalidOperationException($"{name} not found");
    }

    [Fact]
    public async Task Create_offers_the_types_allowed_here_and_opens_the_editor_of_the_one_chosen()
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await OpenContentAsync(context);

        // Home's type allows three: the panel lists them, titled with where the page goes (c08-a)
        var home = SidebarTree.Row(page, site.Data.HomeId);
        await (await SidebarTree.ActionAsync(home, "create")).ClickAsync();
        var panel = await SidebarTree.PanelAsync(page);
        await Assertions.Expect(panel.Locator("h2")).ToHaveTextAsync("Create under Home");
        await Assertions.Expect(panel.Locator(".zauber-panel-subtitle")).ToHaveTextAsync("Choose a content type");
        var choices = panel.Locator(".zauber-choice");
        await Assertions.Expect(choices).ToHaveCountAsync(3);
        // Its card has the hairline every card has (guide §6.13; ZA-840: Radzen's filled card drew none)
        Assert.Equal("1px solid", await panel.Locator(".rz-card.zauber-box").First.EvaluateAsync<string>(
            "e => getComputedStyle(e).borderTopWidth + ' ' + getComputedStyle(e).borderTopStyle"));
        Assert.Equal(["Article list", "Content page", "Landing page"],
            (await panel.Locator(".zauber-choice-name").AllTextContentsAsync()).Select(t => t.Trim()).ToList());
        // Cancel only (RV-29)
        Assert.Equal(["Cancel"], (await Footer(panel).GetByRole(AriaRole.Button).AllTextContentsAsync()).Select(t => t.Trim()).ToList());

        // A row opens the editor of a new page of that type, under Home, and the panel closes
        await choices.Filter(new LocatorFilterOptions { HasText = "Content page" }).ClickAsync();
        await AdminPage.WaitForUrlAsync(page, url => url.Contains($"/admin/content/createcontent/{site.Data.HomeId}?contentType={site.Data.ContentPageTypeId}",
            StringComparison.OrdinalIgnoreCase), Commit);
        await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);
        await page.Locator("input.zauber-name-field").WaitForAsync();
        // The type's fields, not the list of types the page used to ask with
        await Assertions.Expect(page.Locator(".zauber-tabcard .zauber-prop-label").First).ToContainTextAsync("Heading");

        // One type allowed (Legal's, Content page): no panel, the editor at once
        page = await OpenContentAsync(context);
        var legal = SidebarTree.Row(page, site.Data.LegalId);
        await (await SidebarTree.ActionAsync(legal, "create")).ClickAsync();
        await AdminPage.WaitForUrlAsync(page, url => url.Contains($"/admin/content/createcontent/{site.Data.LegalId}?contentType={site.Data.ContentPageTypeId}",
            StringComparison.OrdinalIgnoreCase), Commit);
        await page.Locator("input.zauber-name-field").WaitForAsync();
        await AdminPage.AssertNoErrorAsync(page);
    }

    [Fact]
    public async Task Copy_puts_the_copy_and_its_descendants_where_it_is_chosen()
    {
        var source = await site.Data.CreatePageAsync("Copy source", site.Data.LegalId);
        await site.Data.CreatePageAsync("Copy source child", source.Id);
        var target = await site.Data.CreatePageAsync("Copy target", site.Data.LegalId);
        try
        {
            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await OpenContentAsync(context);
            var panel = await ChooseFromMenuAsync(page, await LegalChildAsync(page, source.Id), "Copy…");
            await Assertions.Expect(panel.Locator("h2")).ToHaveTextAsync("Copy");
            await Assertions.Expect(panel.Locator(".zauber-panel-subtitle")).ToHaveTextAsync("Copy source");

            // Nothing chosen yet: Copy waits, and the status line says why
            var copy = Footer(panel).GetByRole(AriaRole.Button, new() { Name = "Copy", Exact = true });
            await Assertions.Expect(copy).ToBeDisabledAsync();
            await Assertions.Expect(panel.Locator(".zauber-flow-status")).ToHaveTextAsync("Choose where the copy of Copy source goes.");

            await ExpandPlaceAsync(panel, site.Data.LegalId);
            await PlaceRow(panel, target.Id).ClickAsync();
            await Assertions.Expect(panel.Locator(".zauber-flow-status")).ToHaveTextAsync("The copy goes in Copy target.");
            await panel.GetByRole(AriaRole.Checkbox, new() { Name = "Include descendants", Exact = true }).ClickAsync();
            await Assertions.Expect(panel.GetByRole(AriaRole.Checkbox, new() { Name = "Include descendants", Exact = true }))
                .ToHaveAttributeAsync("aria-checked", "true");
            await copy.ClickAsync();

            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);
            await Assertions.Expect(Toast(page, "'Copy source' copied")).ToHaveCountAsync(1);
            var copied = Assert.Single(await ChildrenAsync(target.Id));
            Assert.Equal("Copy source (Copy)", copied.Name);
            Assert.Equal("Copy source child (Copy)", Assert.Single(await ChildrenAsync(copied.Id)).Name);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(source.Id);
            await site.Data.DeletePageAsync(target.Id);
        }
    }

    [Fact]
    public async Task Move_moves_the_page_only_when_Move_is_pressed()
    {
        var moved = await site.Data.CreatePageAsync("Move me", site.Data.LegalId);
        var target = await site.Data.CreatePageAsync("Move here", site.Data.LegalId);
        try
        {
            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await OpenContentAsync(context);
            var panel = await ChooseFromMenuAsync(page, await LegalChildAsync(page, moved.Id), "Move…");
            await Assertions.Expect(panel.Locator("h2")).ToHaveTextAsync("Move");

            await ExpandPlaceAsync(panel, site.Data.LegalId);
            await PlaceRow(panel, target.Id).ClickAsync();
            await Assertions.Expect(panel.Locator(".zauber-flow-status")).ToHaveTextAsync("Move me will be moved into Move here.");
            // Chosen, not moved (today "Move to root" moved at once)
            Assert.Equal(site.Data.LegalId, (await site.Data.GetPageAsync(moved.Id))!.ParentId);

            await Footer(panel).GetByRole(AriaRole.Button, new() { Name = "Move", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);
            await Assertions.Expect(Toast(page, "'Move me' moved")).ToHaveCountAsync(1);
            Assert.Equal(target.Id, (await site.Data.GetPageAsync(moved.Id))!.ParentId);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(target.Id);
            await site.Data.DeletePageAsync(moved.Id);
        }
    }

    [Fact]
    public async Task Move_to_the_top_level_after_a_page_was_chosen_leaves_no_page_chosen()
    {
        // A Home page type is allowed at the root, so its page may go to the top level
        var moved = await PageOfTypeAsync("Second home", (await TypeAsync("homePage")).Id, site.Data.LegalId);
        // A Landing page names no allowed child types, so it takes any page
        var landing = await PageOfTypeAsync("Any page here", (await TypeAsync("landingPage")).Id, site.Data.LegalId);
        try
        {
            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await OpenContentAsync(context);
            var panel = await ChooseFromMenuAsync(page, await LegalChildAsync(page, moved.Id), "Move…");

            await ExpandPlaceAsync(panel, site.Data.LegalId);
            await PlaceRow(panel, landing.Id).ClickAsync();
            await Assertions.Expect(PlaceRow(panel, landing.Id)).ToHaveAttributeAsync("aria-selected", "true");
            var top = panel.Locator(".zauber-place-top");
            await top.ClickAsync();
            await Assertions.Expect(top).ToHaveAttributeAsync("aria-pressed", "true");
            await Assertions.Expect(panel.Locator(".zauber-flow-status")).ToHaveTextAsync("Second home will be moved to the top level.");
            // The page chosen before is no longer shown chosen
            await Assertions.Expect(PlaceRow(panel, landing.Id)).Not.ToHaveAttributeAsync("aria-selected", "true");

            await Footer(panel).GetByRole(AriaRole.Button, new() { Name = "Move", Exact = true }).ClickAsync();
            await Assertions.Expect(Toast(page, "'Second home' moved")).ToHaveCountAsync(1);
            var stored = (await site.Data.GetPageAsync(moved.Id))!;
            Assert.Null(stored.ParentId);
            Assert.True(stored.IsRootContent);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(moved.Id);
            await site.Data.DeletePageAsync(landing.Id);
        }
    }

    [Fact]
    public async Task Move_picker_disables_places_that_refuse_the_page()
    {
        var moved = await site.Data.CreatePageAsync("Greyed source", site.Data.LegalId);
        var child = await site.Data.CreatePageAsync("Greyed source child", moved.Id);
        var articleList = await PageOfTypeAsync("Greyed article list", (await TypeAsync("articleList")).Id, site.Data.LegalId);
        try
        {
            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await OpenContentAsync(context);
            var panel = await ChooseFromMenuAsync(page, await LegalChildAsync(page, moved.Id), "Move…");

            // One line above the tree says why places are greyed out (c10-f), and the tree points to it
            await Assertions.Expect(panel.Locator(".zauber-flow-offhelp"))
                .ToHaveTextAsync("Greyed source can't go inside itself, or under a page whose type doesn't allow it: those places are greyed out.");
            var tree = panel.Locator(".zauber-place-pick .rz-tree");
            Assert.Equal(await panel.Locator(".zauber-flow-offhelp").GetAttributeAsync("id"),
                await tree.GetAttributeAsync("aria-describedby"));

            // The page itself, the pages under it, and a page whose type doesn't allow it are greyed out; Legal is not
            await ExpandPlaceAsync(panel, site.Data.LegalId);
            await ExpandPlaceAsync(panel, moved.Id);
            await Assertions.Expect(PlaceRow(panel, moved.Id)).ToHaveAttributeAsync("aria-disabled", "true");
            await Assertions.Expect(PlaceRow(panel, child.Id)).ToHaveAttributeAsync("aria-disabled", "true");
            await Assertions.Expect(PlaceRow(panel, articleList.Id)).ToHaveAttributeAsync("aria-disabled", "true");
            Assert.Null(await PlaceRow(panel, site.Data.LegalId).GetAttributeAsync("aria-disabled"));

            // Choosing a greyed place chooses nothing: Move still waits (a click a browser lets through, forced here)
            await PlaceRow(panel, articleList.Id).ClickAsync(new LocatorClickOptions { Force = true });
            await Assertions.Expect(panel.Locator(".zauber-flow-status")).ToHaveTextAsync("Choose where Greyed source goes.");
            await Assertions.Expect(Footer(panel).GetByRole(AriaRole.Button, new() { Name = "Move", Exact = true })).ToBeDisabledAsync();
            // The tree is drawn again from the value after the click: waited for, not read at once
            await Assertions.Expect(PlaceRow(panel, articleList.Id)).Not.ToHaveAttributeAsync("aria-selected", "true");

            // A Content page isn't allowed at the root: "The top level" is greyed out too, its tooltip says why (M3.9),
            // and choosing it chooses nothing
            var top = panel.Locator(".zauber-place-top");
            await Assertions.Expect(top).ToHaveAttributeAsync("aria-disabled", "true");
            await Assertions.Expect(top).ToHaveAttributeAsync("title", "Greyed source's content type isn't allowed at the top level");
            await top.ClickAsync(new LocatorClickOptions { Force = true });
            await Assertions.Expect(top).ToHaveAttributeAsync("aria-pressed", "false");
            await Assertions.Expect(panel.Locator(".zauber-flow-status")).ToHaveTextAsync("Choose where Greyed source goes.");
            await SidebarTree.ClosePanelAsync(page);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(moved.Id);
            await site.Data.DeletePageAsync(articleList.Id);
        }
    }

    [Fact]
    public async Task Move_to_a_place_that_refuses_the_page_since_the_panel_opened_says_why_in_the_error_toast()
    {
        // ZA-842: the server keeps the picker's rule. A Landing page takes any page, so the place is open in the panel;
        // then it becomes an Article list (whose type doesn't allow a Content page) before Move is pressed
        var moved = await site.Data.CreatePageAsync("Refused mover", site.Data.LegalId);
        var place = await PageOfTypeAsync("Refusing place", (await TypeAsync("landingPage")).Id, site.Data.LegalId);
        var articleList = await TypeAsync("articleList");
        try
        {
            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await OpenContentAsync(context);
            var panel = await ChooseFromMenuAsync(page, await LegalChildAsync(page, moved.Id), "Move…");
            await ExpandPlaceAsync(panel, site.Data.LegalId);
            await PlaceRow(panel, place.Id).ClickAsync();
            await Assertions.Expect(panel.Locator(".zauber-flow-status")).ToHaveTextAsync("Refused mover will be moved into Refusing place.");

            await site.Data.AsAdministratorAsync(async sp =>
            {
                var db = sp.GetRequiredService<IZauberDbContext>();
                var row = await db.Contents.SingleAsync(c => c.Id == place.Id);
                row.ContentTypeId = articleList.Id;
                row.ContentTypeAlias = articleList.Alias;
                return await db.SaveChangesAsync();
            });
            await Footer(panel).GetByRole(AriaRole.Button, new() { Name = "Move", Exact = true }).ClickAsync();

            // The panel closes with the error toast, the server's reason its text (c10-e); nothing moved
            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);
            var toast = Toast(page, "Error");
            await Assertions.Expect(toast).ToHaveCountAsync(1);
            await Assertions.Expect(toast).ToContainTextAsync(
                "Refused mover can't go under Refusing place, because the content type of Refusing place doesn't allow it");
            await Assertions.Expect(Toast(page, "'Refused mover' moved")).ToHaveCountAsync(0);
            Assert.Equal(site.Data.LegalId, (await site.Data.GetPageAsync(moved.Id))!.ParentId);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(moved.Id);
            await site.Data.DeletePageAsync(place.Id);
        }
    }

    [Fact]
    public async Task Sort_puts_the_children_in_the_order_chosen()
    {
        var parent = await site.Data.CreatePageAsync("Sort parent", site.Data.LegalId);
        await site.Data.CreatePageAsync("Bravo", parent.Id);
        await site.Data.CreatePageAsync("Charlie", parent.Id);
        await site.Data.CreatePageAsync("Alpha", parent.Id);
        try
        {
            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await OpenContentAsync(context);
            var panel = await ChooseFromMenuAsync(page, await LegalChildAsync(page, parent.Id), "Sort children…");
            await Assertions.Expect(panel.Locator("h2")).ToHaveTextAsync("Sort children");
            await Assertions.Expect(panel.Locator(".zauber-panel-subtitle")).ToHaveTextAsync("Sort parent");
            await Assertions.Expect(panel.Locator(".zauber-sort-row")).ToHaveCountAsync(3);

            await panel.GetByRole(AriaRole.Button, new() { Name = "Name, A to Z", Exact = true }).ClickAsync();
            await Footer(panel).GetByRole(AriaRole.Button, new() { Name = "Sort", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);

            // The menu saves the order once the panel has closed
            Assert.Equal("Alpha,Bravo,Charlie", await EventuallyAsync(
                async () => string.Join(",", (await ChildrenAsync(parent.Id)).Select(c => c.Name)), "Alpha,Bravo,Charlie"));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(parent.Id);
        }
    }

    [Fact]
    public async Task Sort_without_children_says_so()
    {
        var lonely = await site.Data.CreatePageAsync("No children here", site.Data.LegalId);
        try
        {
            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await OpenContentAsync(context);
            var panel = await ChooseFromMenuAsync(page, await LegalChildAsync(page, lonely.Id), "Sort children…");

            // The panel says so (c10-g), where a toast said "Hmmmm"; nothing to sort, so Cancel only
            await Assertions.Expect(panel.Locator(".zauber-empty h3")).ToHaveTextAsync("There are no children");
            await Assertions.Expect(panel.Locator(".zauber-empty-text"))
                .ToHaveTextAsync("When No children here has pages under it, you can sort them here.");
            Assert.Equal(["Cancel"], (await Footer(panel).GetByRole(AriaRole.Button).AllTextContentsAsync()).Select(t => t.Trim()).ToList());
            await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast")).ToHaveCountAsync(0);
            await SidebarTree.ClosePanelAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(lonely.Id);
        }
    }

    [Fact]
    public async Task Restrict_access_saves_the_roles_ticked_and_a_page_below_says_where_it_is_set()
    {
        var area = await site.Data.CreatePageAsync("Restricted area", site.Data.LegalId);
        var below = await site.Data.CreatePageAsync("Below the area", area.Id);
        try
        {
            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await OpenContentAsync(context);
            var panel = await ChooseFromMenuAsync(page, await LegalChildAsync(page, area.Id), "Public access…");
            await Assertions.Expect(panel.Locator("h2")).ToHaveTextAsync("Public access");

            // The roles as a checkbox list, with what ticking does (c11-a)
            await Assertions.Expect(panel.Locator(".zauber-flow-help"))
                .ToHaveTextAsync("Visitors must sign in with a ticked role to open Restricted area and the pages below it. Tick none to open them to everyone.");
            var roles = await site.Data.AsAdministratorAsync(async sp => (await sp.GetRequiredService<IMembershipService>()
                .QueryRolesAsync(new QueryRolesParameters { AmountPerPage = 250 })).Items.ToList());
            var member = roles.Single(r => r.Id == site.Data.MemberRoleId);
            var tick = panel.GetByRole(AriaRole.Checkbox, new() { Name = member.Name!, Exact = true });
            await tick.ClickAsync();
            await Assertions.Expect(tick).ToHaveAttributeAsync("aria-checked", "true");
            await Footer(panel).GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);
            await Assertions.Expect(Toast(page, "Public access updated")).ToHaveCountAsync(1);

            var stored = await site.Data.AsAdministratorAsync(sp => sp.GetRequiredService<IContentService>()
                .GetContentAsync(new GetContentParameters { Id = below.Id, IncludeContentRoles = true, IncludeUnpublished = true }));
            Assert.Equal([member.Id], stored!.ContentRoles.Select(r => r.RoleId).ToList());

            // The page below follows it: the panel says so on opening, the roles as text, nothing to save (c11-b)
            await SidebarTree.ExpandAsync(page, SidebarTree.Row(page, area.Id));
            panel = await ChooseFromMenuAsync(page, SidebarTree.Row(page, below.Id), "Public access…");
            await Assertions.Expect(panel.Locator(".zauber-alert-title")).ToContainTextAsync("Access is set on Restricted area");
            await Assertions.Expect(panel.Locator(".zauber-ro-list li")).ToHaveCountAsync(1);
            await Assertions.Expect(panel.Locator(".zauber-ro-list li")).ToContainTextAsync(member.Name!);
            Assert.Equal(["Cancel"], (await Footer(panel).GetByRole(AriaRole.Button).AllTextContentsAsync()).Select(t => t.Trim()).ToList());
            await SidebarTree.ClosePanelAsync(page);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(area.Id);
        }
    }

    [Fact]
    public async Task Domains_a_refused_domain_shows_the_summary_and_its_message_and_no_toast()
    {
        var root = await PageOfTypeAsync("Domains root", (await TypeAsync("homePage")).Id, null);
        try
        {
            var language = await site.Data.AsAdministratorAsync(async sp => (await sp.GetRequiredService<ILanguageService>()
                .QueryLanguageAsync(new QueryLanguageParameters { AmountPerPage = 1 })).Items.First());
            await site.Data.AsAdministratorAsync(sp => sp.GetRequiredService<IContentService>().SaveDomainAsync(
                new SaveDomainParameters { Domain = new Domain { ContentId = root.Id, Url = "taken.example.test", LanguageId = language.Id } }));

            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/content");
            var panel = await ChooseFromMenuAsync(page, SidebarTree.Row(page, root.Id), "Culture and hostnames…");
            // The one title on every page, the page under it (c12-a); a root page has its Domains
            await Assertions.Expect(panel.Locator("h2").First).ToHaveTextAsync("Culture and hostnames");
            await Assertions.Expect(panel.Locator(".zauber-panel-subtitle")).ToHaveTextAsync("Domains root");
            await Assertions.Expect(panel.Locator(".zauber-domain-row")).ToHaveCountAsync(1);

            // A second row with the address the first has: refused
            await panel.GetByRole(AriaRole.Button, new() { Name = "Add domain", Exact = true }).ClickAsync();
            await Assertions.Expect(panel.Locator(".zauber-domain-row")).ToHaveCountAsync(2);
            var row = panel.Locator(".zauber-domain-row").Nth(1);
            await row.GetByRole(AriaRole.Textbox).FillAsync("taken.example.test");
            await row.GetByRole(AriaRole.Combobox).ClickAsync();
            await page.Locator(".rz-dropdown-item:visible").First.ClickAsync();
            await Footer(panel).GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();

            // The summary and the field's message, the panel open, no toast (c12-b)
            await Assertions.Expect(panel.Locator(".zauber-form-errors, .zauber-alert-error").First).ToBeVisibleAsync();
            await Assertions.Expect(row.Locator(".zauber-field-message")).ToBeVisibleAsync();
            await Assertions.Expect(row.GetByRole(AriaRole.Textbox)).ToHaveAttributeAsync("aria-invalid", "true");
            await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast")).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(1);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(root.Id);
        }
    }

    [Fact]
    public async Task ListView_filters_by_name_and_moves_a_row_to_the_recycle_bin_from_its_menu()
    {
        var listType = await site.Data.AsAdministratorAsync(async sp =>
        {
            var saved = await sp.GetRequiredService<IContentService>().SaveContentTypeAsync(new SaveContentTypeParameters
            {
                ContentType = new ContentType
                {
                    Name = "Flow list", Alias = "flowList", Icon = "list", EnableListView = true,
                    AllowedChildContentTypes = [site.Data.ContentPageTypeId]
                }
            });
            return saved.Entity ?? throw new InvalidOperationException(string.Join("; ", saved.Messages.Select(m => m.Message)));
        });
        var list = await PageOfTypeAsync("Flow journal", listType.Id, site.Data.LegalId);
        await site.Data.CreatePageAsync("Lime plaster", list.Id);
        var binned = await site.Data.CreatePageAsync("Sash windows", list.Id);
        await site.Data.CreatePageAsync("Timber frames", list.Id);
        try
        {
            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{list.Id}");

            // The band (s09-a): the page's name as the h1, Actions, Edit and Create with the one type allowed
            await Assertions.Expect(page.Locator(".zauber-ws-head h1")).ToHaveTextAsync("Flow journal");
            await Assertions.Expect(page.GetByRole(AriaRole.Button, new() { Name = "Create content page", Exact = true })).ToBeVisibleAsync();
            var rows = page.Locator(".zauber-list-table tbody tr");
            await Assertions.Expect(rows).ToHaveCountAsync(3);

            // Filter by name, on the server: one match
            await page.GetByLabel("Filter Flow journal by name").FillAsync("sash");
            await Assertions.Expect(rows).ToHaveCountAsync(1);
            await Assertions.Expect(rows.First.GetByRole(AriaRole.Link, new() { Name = "Sash windows", Exact = true })).ToBeVisibleAsync();

            // The row's "…": Move to recycle bin, asked first with the tree's question (RV-115)
            await rows.First.GetByRole(AriaRole.Button, new() { Name = "Actions for Sash windows", Exact = true }).ClickAsync();
            await SidebarTree.ChooseAsync(page, "Move to recycle bin");
            var confirm = page.Locator(".rz-dialog");
            await Assertions.Expect(confirm).ToContainTextAsync("Move 'Sash windows' to the recycle bin?");
            await confirm.GetByRole(AriaRole.Button, new() { Name = "Move to recycle bin", Exact = true }).ClickAsync();
            await Assertions.Expect(Toast(page, "Moved to the recycle bin")).ToHaveCountAsync(1);
            var stored = await site.Data.AsAdministratorAsync(sp => sp.GetRequiredService<IContentService>().GetContentAsync(
                new GetContentParameters { Id = binned.Id, IncludeUnpublished = true, IncludeDeleted = true }));
            Assert.True(stored!.Deleted);
            await Assertions.Expect(rows).ToHaveCountAsync(0);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(list.Id);
            await site.Data.AsAdministratorAsync(sp => sp.GetRequiredService<IContentService>()
                .DeleteContentTypeAsync(new DeleteContentTypeParameters { ContentTypeId = listType.Id }));
        }
    }

    // ZA-967: the list view's Edit opens the page's editor in a side panel, where Ctrl Shift P does nothing (the script
    // leaves the keys alone under a panel): its Save and preview neither says nor shows them; the page's own does
    [Fact]
    public async Task ZA967_Save_and_preview_in_the_list_view_s_Edit_panel_has_no_keys()
    {
        var listType = await site.Data.AsAdministratorAsync(async sp =>
        {
            var saved = await sp.GetRequiredService<IContentService>().SaveContentTypeAsync(new SaveContentTypeParameters
            {
                ContentType = new ContentType
                {
                    Name = "Keys list", Alias = "keysList", Icon = "list", EnableListView = true,
                    AllowedChildContentTypes = [site.Data.ContentPageTypeId]
                }
            });
            return saved.Entity ?? throw new InvalidOperationException(string.Join("; ", saved.Messages.Select(m => m.Message)));
        });
        var list = await PageOfTypeAsync("Keys journal", listType.Id, site.Data.LegalId);
        try
        {
            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{list.Id}");
            await Assertions.Expect(page.Locator(".zauber-ws-head h1")).ToHaveTextAsync("Keys journal");

            await page.GetByRole(AriaRole.Button, new() { Name = "Edit Keys journal", Exact = true }).ClickAsync();
            var panel = page.Locator("[data-zauber-panel]");
            var button = panel.Locator("[data-zauber-preview]");
            await Assertions.Expect(button).ToHaveAccessibleNameAsync("Save and preview");
            Assert.Null(await button.GetAttributeAsync("aria-keyshortcuts"));
            await Assertions.Expect(panel.Locator(".zauber-preview-tip")).ToContainTextAsync("Save, then open the draft in a new tab");
            await Assertions.Expect(panel.Locator(".zauber-preview-tip .zauber-kbd")).ToHaveCountAsync(0);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(list.Id);
            await site.Data.AsAdministratorAsync(sp => sp.GetRequiredService<IContentService>()
                .DeleteContentTypeAsync(new DeleteContentTypeParameters { ContentTypeId = listType.Id }));
        }
    }
}
