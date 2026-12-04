using Microsoft.Playwright;

namespace ZauberCMS.Admin.E2E.Trees;

/// <summary>What the tree tests do with the sidebar's trees (Roadmap P2, R2.5–R2.8, R2.14, R2.15).</summary>
public static class SidebarTree
{
    /// <summary>A tree node's row (<c>.rz-treenode-content</c>), by the id its template marks its name with.</summary>
    public static ILocator Row(IPage page, Guid itemId) =>
        page.Locator(".rz-sidebar .rz-treenode-content")
            .Filter(new LocatorFilterOptions { Has = page.Locator($"[data-zauber-tree-item=\"{itemId:D}\"]") });

    /// <summary>A tree node's row by its name, in the sidebar.</summary>
    public static ILocator Row(IPage page, string name) =>
        page.Locator(".rz-sidebar .rz-treenode-content")
            .Filter(new LocatorFilterOptions { Has = page.Locator($".zauber-tree-name[title=\"{name}\"]") });

    /// <summary>Opens a node's level (its chevron) when it is closed, and waits for its first child.</summary>
    public static async Task ExpandAsync(IPage page, ILocator row)
    {
        await row.WaitForAsync();
        if (await row.GetAttributeAsync("aria-expanded") != "true")
        {
            await row.Locator(".rz-tree-toggler").ClickAsync();
            await page.WaitForFunctionAsync(
                "r => r.getAttribute('aria-expanded') === 'true' && r.closest('li').querySelector('ul .rz-treenode-content')",
                await row.ElementHandleAsync());
        }
    }

    /// <summary>A node's "…" (its menu) or "+" (its Create), shown on hover.</summary>
    public static async Task<ILocator> ActionAsync(ILocator row, string kind)
    {
        await row.HoverAsync();
        var button = row.Locator($"[data-zauber-node-action=\"{kind}\"]");
        await button.WaitForAsync();
        return button;
    }

    /// <summary>The menu open now (the tree's, a caption's or a header's).</summary>
    public static ILocator Menu(IPage page) => page.Locator(".rz-context-menu .zauber-action-menu");

    /// <summary>The items of the open menu, as they read.</summary>
    public static async Task<List<string>> MenuItemsAsync(IPage page)
    {
        var menu = Menu(page);
        await menu.WaitForAsync();
        // Radzen shows the menu once it has placed it: its text is read from the elements, shown or not yet
        await menu.Locator("[role=menuitem]").First.WaitForAsync();
        return (await menu.Locator("[role=menuitem] .rz-navigation-item-text").AllTextContentsAsync())
            .Select(t => t.Trim()).ToList();
    }

    /// <summary>Chooses an item of the open menu by its text.</summary>
    public static Task ChooseAsync(IPage page, string item) =>
        Menu(page).Locator("[role=menuitem]").Filter(new LocatorFilterOptions { HasText = item }).First.ClickAsync();

    /// <summary>Closes the open menu (Escape) and waits until it is gone.</summary>
    public static async Task CloseMenuAsync(IPage page)
    {
        // Radzen moves the focus into the menu once it shows it; Escape is the menu's key
        await page.WaitForFunctionAsync("() => !!document.activeElement?.closest('.rz-context-menu')");
        await page.Keyboard.PressAsync("Escape");
        await Menu(page).WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
    }

    /// <summary>Answers the confirm an action asked with its cancel button (No, Cancel) and waits until it is gone.</summary>
    public static async Task CancelConfirmAsync(IPage page)
    {
        var confirm = page.Locator(".rz-dialog");
        await confirm.WaitForAsync();
        await confirm.GetByRole(AriaRole.Button)
            .Filter(new LocatorFilterOptions { HasTextRegex = new System.Text.RegularExpressions.Regex("^\\s*(No|Cancel)\\s*$") })
            .ClickAsync();
        await confirm.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
    }

    /// <summary>The side panel on top, once it shows.</summary>
    public static async Task<ILocator> PanelAsync(IPage page)
    {
        var panel = page.Locator("[data-zauber-panel]").Last;
        await panel.WaitForAsync();
        return panel;
    }

    /// <summary>Closes the side panel on top (Escape, as its close button does) and waits until none is open.</summary>
    public static async Task ClosePanelAsync(IPage page)
    {
        await page.WaitForFunctionAsync("() => !!document.activeElement?.closest('[data-zauber-panel]')");
        await page.Keyboard.PressAsync("Escape");
        await page.Locator("[data-zauber-panel]")
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
    }
}
