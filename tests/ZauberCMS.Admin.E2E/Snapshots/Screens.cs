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

        // The account menu and Your account (R2.10, shell/a08-*): the menu, the panel at its top and its end, a link
        // sent to a new address, a password refused. The last two as a user of their own each time: one link a minute
        // is sent per account, and wrong passwords lock it, so the administrator's account is left alone
        new("A08", "account-menu", _ => "/admin/content", async (page, _) =>
        {
            await Page(page, ".zauber-page-title");
            await AccountMenu(page);
        }),
        new("A08", "your-account", _ => "/admin/content", (page, _) => YourAccount(page)),
        new("A08", "your-account-end", _ => "/admin/content", async (page, _) =>
        {
            await YourAccount(page);
            await page.Locator("[data-zauber-panel] .zauber-panel-body").EvaluateAsync("b => b.scrollTop = b.scrollHeight");
        }),
        new("A08", "email-link-sent", _ => "/admin/content", async (page, site) =>
        {
            await SignInAsOwnUserAsync(page, site);
            await YourAccount(page);
            await page.Locator("input[name=NewEmail]").FillAsync("ada.new@example.test");
            await page.Locator("input[name=EmailCurrentPassword]").FillAsync(SampleSite.Password);
            await page.GetByRole(AriaRole.Button, new() { Name = "Send the link" }).ClickAsync();
            await Visible(page, ".zauber-current-user-note");
            await page.Locator(".zauber-current-user-note").ScrollIntoViewIfNeededAsync();
        }),
        new("A08", "password-refused", _ => "/admin/content", async (page, site) =>
        {
            await SignInAsOwnUserAsync(page, site);
            await YourAccount(page);
            await page.Locator("input[name=CurrentPassword]").FillAsync("Not-the-passw0rd");
            await page.Locator("input[name=NewPassword]").FillAsync("Another-Passw0rd");
            await page.Locator("input[name=ConfirmPassword]").FillAsync("Another-Passw0rd");
            await page.GetByRole(AriaRole.Button, new() { Name = "Change password" }).ClickAsync();
            await Visible(page, "[data-zauber-panel] .zauber-form-errors");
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
            await page.GetByRole(AriaRole.Button, new() { Name = "More publishing options" }).ClickAsync();
            await Visible(page, ".zauber-publish-menu");
        }),
        new("C05", "unsaved-changes-prompt", site => $"/admin/content/updatecontent/{site.AboutId}", async (page, _) =>
        {
            await ContentEditor(page);
            await page.Locator("input.zauber-name-field").FillAsync("About us, edited");
            await AdminPage.ClickSectionAsync(page, 1);
            await Visible(page, ".rz-dialog-confirm");
        }),
        new("C06", "info-view", site => $"/admin/content/updatecontent/{site.AboutId}", async (page, _) =>
        {
            await ContentEditor(page);
            await page.Locator(".zauber-viewbar").GetByRole(AriaRole.Radio, new() { Name = "Info" }).ClickAsync();
            await Visible(page, "[data-zauber-info-card=history] .zauber-history");
            await AdminPage.WaitForLoadedAsync(page);
        }),
        // The Info view's redirect "…" open (R3.10, c06-a): About us has the sample's /old-about redirect
        new("C06", "info-redirect-menu", site => $"/admin/content/updatecontent/{site.AboutId}", async (page, _) =>
        {
            await ContentEditor(page);
            await page.Locator(".zauber-viewbar").GetByRole(AriaRole.Radio, new() { Name = "Info" }).ClickAsync();
            await Visible(page, "[data-zauber-info-card=history] .zauber-history");
            await page.Locator("[data-zauber-redirect] button[aria-haspopup=menu]").First.ClickAsync();
            await Visible(page, ".is-row-menu");
            await AdminPage.WaitForLoadedAsync(page);
        }),
        // Content recycle bin (R3.22, C21)
        new("C21", "content-recycle-bin", _ => "/admin/content/recyclebin", (page, _) =>
            Page(page, ".zauber-bin-table tbody tr")),

        // Block list (P4): Home's blocks (nested three deep), then the first block's side panel
        new("D01", "block-list", site => $"/admin/content/updatecontent/{site.HomeId}", async (page, _) =>
        {
            await ContentEditor(page);
            await page.Locator(".block-list-editor").First.ScrollIntoViewIfNeededAsync();
        }),
        // R4.1, R4.5 (bl-01, bl-00b): every row open (Expand all; hidden at 768 and below, where rows stay closed): the
        // previews, and the blocks inside a block that holds blocks
        new("D02", "block-rows-open", site => $"/admin/content/updatecontent/{site.HomeId}", async (page, _) =>
        {
            await ContentEditor(page);
            var list = page.Locator(".block-list-editor").First;
            await list.ScrollIntoViewIfNeededAsync();
            if (await list.Locator(".block-list-bulk").IsVisibleAsync())
            {
                await list.Locator(".block-list-bulk").ClickAsync();
                await Visible(page, ".block-list-children");
                await Visible(page, ".block-list-item-preview .block-preview");
            }

            await AdminPage.WaitForLoadedAsync(page);
        }),
        // R4.15 (bl-00b "Row menu", bl-12): the first row's ⋮ menu open
        new("D04", "block-row-menu", site => $"/admin/content/updatecontent/{site.HomeId}", async (page, _) =>
        {
            await ContentEditor(page);
            var more = page.Locator(".block-list-editor").First.Locator("button[aria-haspopup=menu]").First;
            await more.ScrollIntoViewIfNeededAsync();
            await more.ClickAsync();
            await Visible(page, ".is-row-menu");
        }),
        new("D06", "block-panel", site => $"/admin/content/updatecontent/{site.HomeId}", async (page, _) =>
        {
            await ContentEditor(page);
            await page.Locator(".block-list-editor button[aria-label^=\"Edit \"]").First.ClickAsync();
            // A block panel has no name box (R4.4): its fields' rows show it loaded
            await Visible(page, "[data-zauber-panel] [data-zauber-property]");
            await AdminPage.WaitForLoadedAsync(page);
        }),

        // Side panels (R3.1, K04): the block panels stacked two and three deep, the ones under the top one as peeks
        new("K04", "side-panels-stacked", site => $"/admin/content/updatecontent/{site.HomeId}", (page, _) => BlockPanels(page, 2)),
        new("K04", "side-panels-three-deep", site => $"/admin/content/updatecontent/{site.HomeId}", (page, _) => BlockPanels(page, 3)),

        // Structure (P5, P8): the Structure dashboard, the Content page type, then a property's settings panel
        new("F01", "structure-dashboard", _ => "/admin/structure", (page, _) => List(page)),
        new("F02", "type-editor", site => $"/admin/structure/updatecontentype/{site.ContentPageTypeId}", (page, _) =>
            Page(page, ".zauber-type-prop")),
        new("F09", "property-settings", site => $"/admin/structure/updatecontentype/{site.ContentPageTypeId}", async (page, _) =>
        {
            await Page(page, ".zauber-type-prop");
            await page.Locator("button[aria-label^=\"Edit the settings of\"]").First.ClickAsync();
            await Visible(page, "[data-zauber-panel]");
            await AdminPage.WaitForLoadedAsync(page);
        }),

        // Media (P6, P8)
        new("G01", "media-dashboard", _ => "/admin/media", (page, _) => List(page)),
        new("G02", "media-folder", site => $"/admin/media/folder/{site.ImagesFolderId}", async (page, _) =>
        {
            await Page(page, ".zauber-page-title");
            await Visible(page, ".zauber-media-grid .zauber-mcard");
        }),
        // The item's workspace since R6.3 (media/g05-a): the band's name box, then the focal point on its picture
        new("G05", "media-item", site => $"/admin/media/updatemedia/{site.HeroImageId}", async (page, _) =>
        {
            await Page(page, ".zauber-ws-head .zauber-name-input");
            await Visible(page, "[data-zauber-media-details] .zauber-cropper-focal");
        }),

        // Settings (P7)
        new("H02", "global-settings", _ => "/admin/settings/globalsettings", async (page, _) =>
        {
            await Page(page, ".rz-tabview");
            await page.WaitForFunctionAsync(
                "name => [...document.querySelectorAll('input')].some(i => i.value === name)", SampleSite.SiteName);
        }),
        new("H03", "languages", _ => "/admin/settings/languages", (page, _) => List(page)),
        new("H04", "dictionary", _ => "/admin/settings/languagedictionaries", (page, _) => List(page)),
        new("H05", "audit-log", _ => "/admin/settings/auditlog", (page, _) => List(page)),
        new("H08", "seo-redirects", _ => "/admin/seo/redirects", (page, _) => List(page)),

        // Users (P7, P8)
        new("I01", "users-dashboard", _ => "/admin/users", (page, _) => List(page)),
        // The table at desktop widths, the stacked list at 768px and below (R7.6)
        new("I02", "users-list", site => $"/admin/users/list/{site.EditorRoleId}", (page, _) =>
            Page(page, ".zauber-users-table tbody tr:visible, .zauber-list-stack li:visible")),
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
            await page.Locator("[data-zauber-panel]").Nth(level - 1).Locator("[data-zauber-property]").First.WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
        }

        await AdminPage.AssertNoErrorAsync(page);
    }

    private static int _ownUsers;

    /// <summary>
    /// Signs the page's browser in as a new editor of its own (the theme cookie kept), for a screen whose form changes
    /// the account or is limited per account, then goes back to the Content section.
    /// </summary>
    private static async Task SignInAsOwnUserAsync(IPage page, SampleSite site)
    {
        var n = Interlocked.Increment(ref _ownUsers);
        var email = $"sam{n}@example.test";
        await site.CreateUserAsync($"Sam Sample{n}", email, ZauberCMS.Core.Constants.Roles.EditorRoleName,
            TestContext.Current.CancellationToken);
        var theme = (await page.Context.CookiesAsync()).Where(c => c.Name == AdminThemes.CookieName).ToList();
        await page.Context.ClearCookiesAsync();
        if (theme.Count > 0)
        {
            await page.Context.AddCookiesAsync(theme.Select(c => new Cookie
            {
                Name = c.Name, Value = c.Value, Domain = c.Domain, Path = c.Path
            }));
        }

        await AdminPage.SignInAsync(page, email, SampleSite.Password);
        await AdminPage.GotoAsync(page, "/admin/content");
    }

    /// <summary>Opens the header's account menu and waits until it has settled under the button.</summary>
    private static async Task AccountMenu(IPage page)
    {
        await page.Locator(".rz-header [data-zauber-profile]").ClickAsync();
        await Visible(page, ".zauber-account-menu");
        await page.WaitForFunctionAsync(
            "() => { const p = document.querySelector('.zauber-account-menu')?.closest('.rz-popup'); " +
            "return !!p && p.style.visibility !== 'hidden' && !p.getAnimations({ subtree: true }).some(a => a.playState === 'running'); }");
    }

    /// <summary>Opens Your account from the account menu and waits for its forms.</summary>
    private static async Task YourAccount(IPage page)
    {
        await Page(page, ".zauber-page-title");
        await AccountMenu(page);
        await page.Locator(".zauber-account-menu .rz-navigation-item-text").Filter(new() { HasText = "Your account" }).ClickAsync();
        await Visible(page, "[data-zauber-panel] input[name=CurrentUserName]");
        await AdminPage.WaitForLoadedAsync(page);
    }

    private static async Task Grid(IPage page)
    {
        await Page(page, ".zauber-page-title");
        await Visible(page, ".rz-data-row");
        await AdminPage.WaitForLoadedAsync(page);
    }

    // A list on the admin's list pattern (R3.16, R7.2–R7.4): the page's title and the table's first row
    private static async Task List(IPage page)
    {
        await Page(page, ".zauber-page-title");
        await Visible(page, ".zauber-list-table tbody tr:visible, .zauber-list-stack li:visible");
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
