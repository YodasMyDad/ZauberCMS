using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Components.Editors;

namespace ZauberCMS.Admin.E2E.Structure;

/// <summary>
/// The type workspace's screens (P5: F02, F05, F06, F07, F13) have no axe violation (WCAG 2.2 AA tags), in both themes
/// and at 390: Design, Reorder, Settings with Is element type locked, the Edit tab panel and a removal confirm.
/// </summary>
public partial class TypeEditorTests
{
    [Theory]
    [InlineData(1440, false)]
    [InlineData(1440, true)]
    [InlineData(390, false)]
    public async Task Type_workspace_has_no_axe_violation(int width, bool dark)
    {
        var type = await CreateTypeAsync($"Axe type {width}{(dark ? " dark" : "")}", $"axeType{width}{(dark ? "Dark" : "")}", t =>
        {
            AddProperty(t, "Headline", "headline", new TextProperty());
            AddProperty(t, "Featured", "featured", new SwitchProperty());
        });
        Guid? pageId = null;
        try
        {
            pageId = await PageWithValueAsync(type, $"Axe page {width}{dark}", "headline", "Hi");
            await using var context = await site.NewContextAsync(width, 900, dark: dark);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);
            var found = new List<string>();
            async Task CheckAsync(string screen)
            {
                foreach (var violation in await AxeReport.RunAsync(page))
                {
                    found.Add($"{screen}: {violation.Rule} {string.Join(" | ", violation.Nodes.Select(n => n.Target))}");
                }
            }

            await CheckAsync("design");
            await page.Locator("button[aria-label^=\"Delete Headline\"]").ClickAsync();
            await page.Locator(Confirm).WaitForAsync();
            // The dialog fades in over Radzen's own animation: read once it is drawn in full
            await Assertions.Expect(page.Locator(Confirm).GetByRole(AriaRole.Button, new() { Name = "Cancel" })).ToBeFocusedAsync();
            await page.WaitForTimeoutAsync(500);
            await CheckAsync("delete confirm");
            await page.Locator(Confirm).GetByRole(AriaRole.Button, new() { Name = "Cancel" }).ClickAsync();
            await Assertions.Expect(page.Locator(Confirm)).ToHaveCountAsync(0);

            await page.Locator($"{Head} .zauber-ws-tools").GetByRole(AriaRole.Button, new() { Name = "Edit tab", Exact = true }).ClickAsync();
            await page.Locator(Panel).WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
            await CheckAsync("edit tab");
            await page.Locator(Panel).GetByRole(AriaRole.Button, new() { Name = "Cancel" }).ClickAsync();
            await Assertions.Expect(page.Locator(Panel)).ToHaveCountAsync(0);

            await page.Locator($"{Head} .zauber-ws-tools").GetByRole(AriaRole.Button, new() { Name = "Reorder", Exact = true }).ClickAsync();
            await page.Locator(Reorder).WaitForAsync();
            await CheckAsync("reorder");

            await page.Locator($"{Head} .zauber-viewbar [role=radio]").Filter(new() { HasText = "Settings" }).ClickAsync();
            await page.Locator(".zauber-type-why").WaitForAsync();
            await CheckAsync("settings");

            Assert.True(found.Count == 0, string.Join(Environment.NewLine, found));
        }
        finally
        {
            if (pageId is { } id)
            {
                await site.Data.DeletePageAsync(id);
            }

            await DeleteTypeAsync(type.Id);
        }
    }
}
