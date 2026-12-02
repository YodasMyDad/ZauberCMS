using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;

namespace ZauberCMS.Admin.E2E.Media;

/// <summary>
/// The Media section's flows (UI redesign R6.4; guide §7.8; RV-40; mock-ups media/g06-a create folder, g06-c and g06-d
/// the upload panel, g07-a and g07-b move): Create folder a side panel from every place that offers it, Move choosing a
/// place before it moves with the item, its subtree and every file greyed out, and Move to recycle bin asked first with
/// our confirm. Each test's media are its own, at the top level, deleted when it is done.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class MediaFlowsTests(AdminSite site)
{
    private static ILocator Toast(IPage page, string title) =>
        page.Locator(".zauber-toasts > .zauber-toast").Filter(new() { HasText = title });

    private static ILocator Footer(ILocator panel) => panel.Locator(".zauber-footer-actions").Last;

    // A tree row in the move panel, by its item's id
    private static ILocator PlaceRow(ILocator panel, Guid id) =>
        panel.Locator(".zauber-place-pick .rz-treenode-content")
            .Filter(new() { Has = panel.Page.Locator($"[data-zauber-tree-item=\"{id:D}\"]") });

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

    private static async Task<IPage> OpenAsync(IBrowserContext context, string path)
    {
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, path);
        await AdminPage.WaitForLoadedAsync(page);
        return page;
    }

    // The page's Actions ▾ and one of its items
    private static async Task ChooseActionAsync(IPage page, string action)
    {
        await page.Locator("[data-zauber-actions]").ClickAsync();
        await page.Locator(".rz-context-menu .rz-navigation-item-text").GetByText(action, new() { Exact = true }).ClickAsync();
    }

    [Fact]
    public async Task Create_move_and_bin()
    {
        await using var data = new MediaTestData(site);
        var folder = await data.FolderAsync($"Flows {data.Tag}");
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await OpenAsync(context, $"/admin/media/folder/{folder.Id}");
        await page.Locator(".zauber-media-toolbar").WaitForAsync();

        // Create folder: the band's primary opens the panel over the page (g06-a), its name box focused
        await page.Locator(".zauber-ws-actions .rz-splitbutton").GetByRole(AriaRole.Button, new() { Name = "Create folder" }).ClickAsync();
        var panel = await SidebarTree.PanelAsync(page);
        await Assertions.Expect(panel.Locator("h2")).ToHaveTextAsync("Create folder");
        await Assertions.Expect(panel).ToContainTextAsync($"In Flows {data.Tag}");
        var name = panel.GetByRole(AriaRole.Textbox, new() { Name = "Name" });
        await Assertions.Expect(name).ToBeFocusedAsync();

        // A name left empty: the summary and the field's message, no toast (g06-b)
        await Footer(panel).GetByRole(AriaRole.Button, new() { Name = "Create folder" }).ClickAsync();
        await Assertions.Expect(name).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast")).ToHaveCountAsync(0);

        var made = $"Made {data.Tag}";
        await name.FillAsync(made);
        await Footer(panel).GetByRole(AriaRole.Button, new() { Name = "Create folder" }).ClickAsync();
        await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);
        await Assertions.Expect(Toast(page, $"'{made}' created")).ToHaveCountAsync(1);
        // The folder's page shows it; it is stored in the folder
        await Assertions.Expect(page.Locator(".zauber-media-grid .zauber-mcard-name")).ToHaveTextAsync([made]);
        var created = Assert.Single(await data.ChildrenAsync(folder.Id));
        Assert.Equal(made, created.Name);

        // Move it to the top level from its own page: chosen, then moved when Move is pressed (g07-b)
        await AdminPage.GotoAsync(page, $"/admin/media/folder/{created.Id}");
        await page.Locator(".zauber-media-toolbar").WaitForAsync();
        await ChooseActionAsync(page, "Move…");
        panel = await SidebarTree.PanelAsync(page);
        await Assertions.Expect(panel.Locator("h2")).ToHaveTextAsync("Move");
        await Assertions.Expect(panel.Locator(".zauber-flow-status")).ToHaveTextAsync($"Choose where {made} goes.");
        var move = Footer(panel).GetByRole(AriaRole.Button, new() { Name = "Move", Exact = true });
        await Assertions.Expect(move).ToBeDisabledAsync();
        await panel.Locator(".zauber-place-top").ClickAsync();
        await Assertions.Expect(panel.Locator(".zauber-place-top")).ToHaveAttributeAsync("aria-pressed", "true");
        await Assertions.Expect(panel.Locator(".zauber-flow-status")).ToHaveTextAsync($"{made} will be moved to the top level.");
        Assert.Equal(folder.Id, (await data.StoredAsync(created.Id))!.ParentId);
        await move.ClickAsync();
        await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);
        await Assertions.Expect(Toast(page, $"'{made}' moved")).ToHaveCountAsync(1);
        Assert.Null((await data.StoredAsync(created.Id))!.ParentId);
        data.Owns(created.Id);
        // The band says where it is now
        await Assertions.Expect(page.Locator(".zauber-ws-meta")).ToHaveTextAsync($"Media folder · {made}");

        // Move to recycle bin, asked first with our confirm (the verb, not red; s12-a)
        await ChooseActionAsync(page, "Move to recycle bin");
        var confirm = page.Locator(".rz-dialog");
        await Assertions.Expect(confirm).ToContainTextAsync($"Move '{made}' and everything in it to the recycle bin?");
        await confirm.GetByRole(AriaRole.Button, new() { Name = "Move to recycle bin" }).ClickAsync();
        await Assertions.Expect(Toast(page, "Moved to the recycle bin")).ToHaveCountAsync(1);
        Assert.True((await data.StoredAsync(created.Id))!.Deleted);
        // The page leaves the binned folder for the section's start
        await AdminPage.WaitForUrlAsync(page, url => !url.Contains(created.Id.ToString(), StringComparison.OrdinalIgnoreCase));
        await AdminPage.AssertNoErrorAsync(page);
    }

    [Fact]
    public async Task Move_disables_files_and_own_subtree()
    {
        await using var data = new MediaTestData(site);
        var moved = await data.FolderAsync($"Greyed {data.Tag}");
        var inside = await data.FolderAsync($"Inside {data.Tag}", moved.Id);
        var file = await data.ImageAsync($"photo-{data.Tag}.png", moved.Id);
        var target = await data.FolderAsync($"Target {data.Tag}");
        var targetFile = await data.ImageAsync($"target-{data.Tag}.png", target.Id);

        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await OpenAsync(context, "/admin/media");
        var row = SidebarTree.Row(page, moved.Id);
        await (await SidebarTree.ActionAsync(row, "more")).ClickAsync();
        await SidebarTree.ChooseAsync(page, "Move…");
        var panel = await SidebarTree.PanelAsync(page);

        // Why places are greyed out, and the tree described by it (g07-a)
        var offHelp = panel.Locator(".zauber-flow-offhelp");
        await Assertions.Expect(offHelp).ToHaveTextAsync($"Greyed {data.Tag} can't go inside itself, or into a file: those places are greyed out.");
        Assert.Equal(await offHelp.GetAttributeAsync("id"), await panel.Locator(".zauber-place-pick .rz-tree").GetAttributeAsync("aria-describedby"));

        // The item, everything below it and every file are greyed out; another folder is not
        await ExpandPlaceAsync(panel, moved.Id);
        await ExpandPlaceAsync(panel, target.Id);
        await Assertions.Expect(PlaceRow(panel, moved.Id)).ToHaveAttributeAsync("aria-disabled", "true");
        await Assertions.Expect(PlaceRow(panel, inside.Id)).ToHaveAttributeAsync("aria-disabled", "true");
        await Assertions.Expect(PlaceRow(panel, file.Id)).ToHaveAttributeAsync("aria-disabled", "true");
        await Assertions.Expect(PlaceRow(panel, targetFile.Id)).ToHaveAttributeAsync("aria-disabled", "true");
        Assert.Null(await PlaceRow(panel, target.Id).GetAttributeAsync("aria-disabled"));

        // A greyed place chooses nothing (a click a browser lets through, forced here)
        await PlaceRow(panel, targetFile.Id).ClickAsync(new LocatorClickOptions { Force = true });
        await Assertions.Expect(panel.Locator(".zauber-flow-status")).ToHaveTextAsync($"Choose where Greyed {data.Tag} goes.");
        await Assertions.Expect(Footer(panel).GetByRole(AriaRole.Button, new() { Name = "Move", Exact = true })).ToBeDisabledAsync();

        // A folder is chosen, then moved into when Move is pressed
        await PlaceRow(panel, target.Id).ClickAsync();
        await Assertions.Expect(panel.Locator(".zauber-flow-status")).ToHaveTextAsync($"Greyed {data.Tag} will be moved into Target {data.Tag}.");
        await Footer(panel).GetByRole(AriaRole.Button, new() { Name = "Move", Exact = true }).ClickAsync();
        await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);
        Assert.Equal(target.Id, (await data.StoredAsync(moved.Id))!.ParentId);
        await AdminPage.AssertNoErrorAsync(page);
    }

    [Fact]
    public async Task Create_folder_from_section_header_opens_panel()
    {
        await using var data = new MediaTestData(site);
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await OpenAsync(context, "/admin/media");

        // The section header's "…": Create folder… and Create media…, each a panel over the page, where pages were
        await page.Locator(".rz-sidebar").GetByRole(AriaRole.Button, new() { Name = "Actions for Media" }).ClickAsync();
        Assert.Equal(["Create folder…", "Create media…"], await SidebarTree.MenuItemsAsync(page));
        await SidebarTree.ChooseAsync(page, "Create folder…");
        var panel = await SidebarTree.PanelAsync(page);
        await Assertions.Expect(panel.Locator("h2")).ToHaveTextAsync("Create folder");
        await Assertions.Expect(panel).ToContainTextAsync("At the top level");
        Assert.EndsWith("/admin/media", page.Url, StringComparison.Ordinal);

        var name = $"Header {data.Tag}";
        await panel.GetByRole(AriaRole.Textbox, new() { Name = "Name" }).FillAsync(name);
        // Enter creates, as the button does (a form)
        await panel.GetByRole(AriaRole.Textbox, new() { Name = "Name" }).PressAsync("Enter");
        await Assertions.Expect(Toast(page, $"'{name}' created")).ToHaveCountAsync(1);
        var row = SidebarTree.Row(page, name);
        await row.WaitForAsync();
        data.Owns(Guid.Parse((await row.Locator("[data-zauber-tree-item]").GetAttributeAsync("data-zauber-tree-item"))!));

        // Create media is the upload panel at the top level, Close only (g06-d)
        await page.Locator(".rz-sidebar").GetByRole(AriaRole.Button, new() { Name = "Actions for Media" }).ClickAsync();
        await SidebarTree.ChooseAsync(page, "Create media…");
        panel = await SidebarTree.PanelAsync(page);
        await Assertions.Expect(panel.Locator("h2")).ToHaveTextAsync("Create media");
        await Assertions.Expect(panel).ToContainTextAsync("At the top level");
        await Assertions.Expect(Footer(panel).GetByRole(AriaRole.Button)).ToHaveTextAsync(["Close"]);
        await Footer(panel).GetByRole(AriaRole.Button, new() { Name = "Close" }).ClickAsync();
        await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);

        // The old Create media address opens the same panel over the Media start (a release note)
        await AdminPage.GotoAsync(page, "/admin/media/createmedia");
        panel = await SidebarTree.PanelAsync(page);
        await Assertions.Expect(panel.Locator("h2")).ToHaveTextAsync("Create media");
        await AdminPage.WaitForUrlAsync(page, url => url.EndsWith("/admin/media", StringComparison.Ordinal));
        await AdminPage.AssertNoErrorAsync(page);
    }
}
