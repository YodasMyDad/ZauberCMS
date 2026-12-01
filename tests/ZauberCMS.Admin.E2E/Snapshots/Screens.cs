using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;

namespace ZauberCMS.Admin.E2E.Snapshots;

/// <summary>
/// One admin screen in a given state, by its id in <c>Docs/ui-ux/SCREENS.md</c>: where it is, and what to do there
/// to reach the state the screen shows (open a menu, a panel, a prompt). <see cref="Prepare"/> also waits until the
/// state has finished drawing.
/// </summary>
public sealed record Screen(
    string Id,
    string Name,
    Func<SampleSite, string> Path,
    Func<IPage, SampleSite, Task> Prepare,
    bool SignedIn = true)
{
    /// <summary>The artefact name: id and name, such as <c>C02-content-workspace</c>.</summary>
    public string FileName => $"{Id}-{Name}";

    public override string ToString() => FileName;
}

/// <summary>
/// Today's screens that the UI redesign changes (Roadmap R0.2): the "before" set. Later phases capture the same list
/// ("after"), so a screen keeps its id and name here; a state that no longer exists after a phase is the phase's to
/// change, with the reason in its commit.
/// </summary>
public static class Screens
{
    public static readonly IReadOnlyList<Screen> All =
    [
        // Shell (P2)
        new("A02", "header", _ => "/admin/content", (page, _) => Page(page, ".zauber-page-title")),
        new("A03", "sidebar-group-menu", _ => "/admin/content", async (page, _) =>
        {
            await Page(page, ".zauber-page-title");
            await AdminPage.OpenSidebarAsync(page);
            await page.Locator("button[aria-label=\"Actions for Content\"]").ClickAsync();
            await Visible(page, ".rz-context-menu");
        }),
        new("A04", "sidebar-collapsed", _ => "/admin/content", async (page, _) =>
        {
            await Page(page, ".zauber-page-title");
            await AdminPage.CloseSidebarAsync(page);
        }),
        new("A05", "navigation-drawer", _ => "/admin/content", async (page, _) =>
        {
            await Page(page, ".zauber-page-title");
            await AdminPage.OpenSidebarAsync(page);
        }),

        // Trees (P2): expanded branches with draft, pending, protected and selected items; then the item menu
        new("B01", "content-tree", site => $"/admin/content/updatecontent/{site.AboutId}", async (page, site) =>
        {
            await ContentEditor(page);
            await AdminPage.OpenSidebarAsync(page);
            await ExpandTreeItem(page, site.HomeId);
            await ExpandTreeItem(page, site.ServicesId);
            await ExpandTreeItem(page, site.MembersAreaId);
        }),
        new("B01", "content-tree-menu", site => "/admin/content", async (page, site) =>
        {
            await Page(page, ".zauber-page-title");
            await AdminPage.OpenSidebarAsync(page);
            await ExpandTreeItem(page, site.HomeId);
            await TreeItem(page, site.AboutId).ClickAsync(new LocatorClickOptions { Button = MouseButton.Right });
            await Visible(page, ".rz-context-menu");
        }),

        // Content workspace (P3)
        new("C02", "content-workspace", site => $"/admin/content/updatecontent/{site.AboutId}", (page, _) => ContentEditor(page)),
        new("C03", "validation-errors", site => $"/admin/content/updatecontent/{site.AboutId}", async (page, _) =>
        {
            await ContentEditor(page);
            await page.Locator("input.zauber-name-field").FillAsync("");
            await page.Locator("input.zauber-name-field").PressAsync("Tab");
            await page.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
            await Visible(page, ".zauber-form-errors");
        }),
        new("C04", "save-and-publish-menu", site => $"/admin/content/updatecontent/{site.AboutId}", async (page, _) =>
        {
            await ContentEditor(page);
            await page.GetByRole(AriaRole.Button, new() { Name = "More save options" }).ClickAsync();
            await Visible(page, ".rz-splitbutton-menu");
        }),
        new("C05", "unsaved-changes-prompt", site => $"/admin/content/updatecontent/{site.AboutId}", async (page, _) =>
        {
            await ContentEditor(page);
            await page.Locator("input.zauber-name-field").FillAsync("About us, edited");
            await page.Locator(AdminPage.SectionLinks).Nth(1).ClickAsync();
            await Visible(page, ".rz-dialog-confirm");
        }),
        new("C06", "info-view", site => $"/admin/content/updatecontent/{site.AboutId}", async (page, _) =>
        {
            await ContentEditor(page);
            await page.Locator(".zauber-views").GetByRole(AriaRole.Tab, new() { Name = "Info" }).ClickAsync();
            await Visible(page, ".zauber-group-title");
            await AdminPage.WaitForLoadedAsync(page);
        }),

        // Block list (P4): Home's blocks (nested three deep), then the first block's side panel
        new("D01", "block-list", site => $"/admin/content/updatecontent/{site.HomeId}", async (page, _) =>
        {
            await ContentEditor(page);
            await page.Locator(".block-list-editor").First.ScrollIntoViewIfNeededAsync();
        }),
        new("D06", "block-panel", site => $"/admin/content/updatecontent/{site.HomeId}", async (page, _) =>
        {
            await ContentEditor(page);
            await page.Locator(".block-list-editor button[aria-label^=\"Edit \"]").First.ClickAsync();
            await Visible(page, "[data-zauber-panel] input.zauber-name-field");
            await AdminPage.WaitForLoadedAsync(page);
        }),

        // Side panels (R3.1, K04): the block panels stacked two and three deep, the ones under the top one as peeks
        new("K04", "side-panels-stacked", site => $"/admin/content/updatecontent/{site.HomeId}", (page, _) => BlockPanels(page, 2)),
        new("K04", "side-panels-three-deep", site => $"/admin/content/updatecontent/{site.HomeId}", (page, _) => BlockPanels(page, 3)),

        // Structure (P5): the Content page type, then a property's settings panel
        new("F02", "type-editor", site => $"/admin/structure/updatecontentype/{site.ContentPageTypeId}", (page, _) =>
            Page(page, ".zauber-design-property")),
        new("F09", "property-settings", site => $"/admin/structure/updatecontentype/{site.ContentPageTypeId}", async (page, _) =>
        {
            await Page(page, ".zauber-design-property");
            await page.Locator("button[aria-label^=\"Edit the settings of\"]").First.ClickAsync();
            await Visible(page, "[data-zauber-panel]");
            await AdminPage.WaitForLoadedAsync(page);
        }),

        // Media (P6)
        new("G02", "media-folder", site => $"/admin/media/folder/{site.ImagesFolderId}", async (page, _) =>
        {
            await Page(page, ".zauber-page-title");
            await Visible(page, ".rz-data-row");
        }),
        new("G05", "media-item", site => $"/admin/media/updatemedia/{site.HeroImageId}", (page, _) =>
            Page(page, ".zauber-page-title")),

        // Settings (P7)
        new("H02", "global-settings", _ => "/admin/settings/globalsettings", async (page, _) =>
        {
            await Page(page, ".rz-tabview");
            await page.WaitForFunctionAsync(
                "name => [...document.querySelectorAll('input')].some(i => i.value === name)", SampleSite.SiteName);
        }),
        new("H03", "languages", _ => "/admin/settings/languages", (page, _) => Grid(page)),
        new("H04", "dictionary", _ => "/admin/settings/languagedictionaries", (page, _) => Grid(page)),
        new("H05", "audit-log", _ => "/admin/settings/auditlog", (page, _) => Grid(page)),

        // Users (P7)
        new("I02", "users-list", site => $"/admin/users/list/{site.EditorRoleId}", (page, _) => Grid(page)),
        new("I03", "user-editor", site => $"/admin/users/edit/{site.EditorUserId}", async (page, _) =>
        {
            await Page(page, ".zauber-footer-actions");
            await page.WaitForFunctionAsync("() => document.querySelector('input[name=Email]')?.value?.length > 0");
        }),
        new("I04", "role-editor", site => $"/admin/users/editrole/{site.EditorRoleId}", async (page, _) =>
        {
            await Page(page, ".zauber-footer-actions");
            await page.WaitForFunctionAsync("() => document.querySelector('input[name=Name]')?.value?.length > 0");
        }),

        // Account (P8): signed out
        new("J01", "sign-in", _ => "/Account/Login", async (page, _) =>
        {
            await Visible(page, "#email");
            await AdminPage.WaitForLoadedAsync(page);
        }, SignedIn: false)
    ];

    private static async Task Page(IPage page, string selector)
    {
        await AdminPage.WaitForShellAsync(page);
        await Visible(page, selector);
        await AdminPage.WaitForLoadedAsync(page);
        await AdminPage.AssertNoErrorAsync(page);
    }

    private static Task Visible(IPage page, string selector) => page.Locator(selector).First.WaitForAsync();

    private static async Task ContentEditor(IPage page)
    {
        await Page(page, "input.zauber-name-field");
        await Visible(page, ".zauber-footer-actions");
    }

    /// <summary>Opens the first block, then the first block in each panel, until <paramref name="levels"/> panels are open.</summary>
    private static async Task BlockPanels(IPage page, int levels)
    {
        await ContentEditor(page);
        for (var level = 1; level <= levels; level++)
        {
            var scope = level == 1 ? page.Locator(".block-list-editor") : page.Locator("[data-zauber-panel]").Nth(level - 2);
            await scope.Locator("button[aria-label^=\"Edit \"]").First.ClickAsync();
            await page.Locator("[data-zauber-panel]").Nth(level - 1).Locator("input.zauber-name-field").WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
        }

        await AdminPage.AssertNoErrorAsync(page);
    }

    private static async Task Grid(IPage page)
    {
        await Page(page, ".zauber-page-title");
        await Visible(page, ".rz-data-row");
        await AdminPage.WaitForLoadedAsync(page);
    }

    private static ILocator TreeItem(IPage page, Guid id) => page.Locator($"[data-zauber-tree-item=\"{id}\"]").First;

    /// <summary>Expands a tree item (its toggler), and waits for its children.</summary>
    private static async Task ExpandTreeItem(IPage page, Guid id)
    {
        var node = page.Locator(".rz-treenode").Filter(new() { Has = page.Locator($"[data-zauber-tree-item=\"{id}\"]") }).Last;
        await node.WaitForAsync();
        var children = node.Locator(".rz-treenode-children .rz-treenode");
        if (await children.CountAsync() == 0)
        {
            await node.Locator(".rz-tree-toggler").First.ClickAsync();
            await children.First.WaitForAsync();
        }
    }
}
