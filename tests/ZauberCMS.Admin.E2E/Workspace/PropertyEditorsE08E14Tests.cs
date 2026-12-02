using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;

namespace ZauberCMS.Admin.E2E.Workspace;

/// <summary>
/// The property editors E08–E14 (UI redesign R3.17, mock-ups <c>editors/e08</c>–<c>e14</c>): each one changed in the
/// browser, saved, and shown again after a reload with the value it saved. Each test makes its own type and page under
/// Legal (<see cref="EditorTestPage"/>), so the class runs with the tests that add pages (TreeDataChangesCollection),
/// never beside one that counts the sample site's pages. Each group of editors adds its own file; this part declares the
/// primary constructor and the collection. It stays its own class beside <c>PropertyEditorsTests</c> (E01–E06, one
/// page of all fifteen editors): these editors each need their own type, settings and page.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public partial class PropertyEditorsE08E14Tests(AdminSite site)
{
    /// <summary>Opens the page's editor at <paramref name="width"/> and waits until it has loaded.</summary>
    private async Task<(Microsoft.Playwright.IBrowserContext Context, Microsoft.Playwright.IPage Page)> OpenAsync(
        EditorTestPage made, int width = 1440, int height = 900)
    {
        var context = await site.NewContextAsync(width, height);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, made.EditorUrl);
        await page.Locator("input.zauber-name-field").WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
        return (context, page);
    }

    /// <summary>Saves the page from the footer's Save and waits for its success toast.</summary>
    private static async Task SaveAsync(Microsoft.Playwright.IPage page)
    {
        var footer = page.Locator(".zauber-footer-actions").Last;
        await footer.GetByRole(Microsoft.Playwright.AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        await Microsoft.Playwright.Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast.ok")).ToHaveCountAsync(1);
    }

    /// <summary>Reloads the editor and waits until it has loaded again.</summary>
    private static async Task ReloadAsync(Microsoft.Playwright.IPage page)
    {
        await page.ReloadAsync();
        await page.Locator("input.zauber-name-field").WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
    }

    /// <summary>
    /// Removes the test's page and type while its browser is still open (ZA-782), then closes the browser; says what could
    /// not be removed when the test itself got through.
    /// </summary>
    private static async Task FinishAsync(EditorTestPage made, Microsoft.Playwright.IBrowserContext? context, bool passed)
    {
        var left = await made.RemoveAsync();
        if (context != null)
        {
            await context.DisposeAsync();
        }

        Assert.True(!passed || left.Count == 0, "The test's data was not all removed: " + string.Join("; ", left));
    }
}
