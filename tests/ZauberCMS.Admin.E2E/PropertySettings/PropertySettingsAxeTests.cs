using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Models;

namespace ZauberCMS.Admin.E2E.PropertySettings;

/// <summary>
/// Lane p5b's screens under axe (WCAG 2.2 AA; guide §9, §14.2): the editor picker (and while it filters), every
/// property settings panel (<c>editor-settings/f10-*</c>), the list's Data view with manual data and with a data source,
/// the block list's (today's form), Validation and Change alias, each at 1440 in both themes and at 390. Each case makes
/// its own content type and deletes it, so the tests run with those that change the sample data.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class PropertySettingsAxeTests(AdminSite site)
{
    public static TheoryData<string> Screens => new(
        PropertySettingsShots.Panels.Select(p => p.Shot)
            .Concat(["f10-b", "f10-j", "f10-j-b", "t02-a", "t02-b", "t03-b", "t03-c"]));

    [Theory]
    [MemberData(nameof(Screens))]
    public async Task Panel_has_no_axe_violations(string screen)
    {
        var (name, editor, settings) = screen switch
        {
            "f10-b" => ("Body", new BlockListEditorProperty(), (object?)new BlockListEditorSettingsModel()),
            "f10-j" or "f10-j-b" or "t02-a" or "t02-b" or "t03-b" or "t03-c" =>
                ("Services", new CheckboxListProperty(), new ListPropertySettingsModel()),
            _ => PropertySettingsShots.Panels.Where(p => p.Shot == screen).Select(p => (p.Name, p.Editor, p.Settings)).Single()
        };
        var type = await SettingsTypes.MakeAsync(site, "Axe " + screen, (name, editor, settings));
        try
        {
            foreach (var (width, height, dark, suffix) in PropertySettingsShots.Sizes)
            {
                await using var context = await site.NewContextAsync(width, height, dark: dark);
                var page = await context.NewPageAsync();
                await AdminPage.GotoAsync(page, $"/admin/structure/updatecontentype/{type.Id}");
                await AdminPage.WaitForLoadedAsync(page);
                await OpenAsync(page, screen, name, type.ContentProperties[0].Alias!);
                await AdminPage.WaitForLoadedAsync(page);

                var violations = await AxeReport.RunAsync(page);
                Assert.True(violations.Count == 0, $"{screen} {suffix}:\n" + string.Join("\n", violations.Select(v =>
                    $"{v.Rule} ({v.Impact}): {v.Help}\n  " + string.Join("\n  ", v.Nodes.Select(n => $"{n.Target} {n.Html}")))));
                await AdminPage.AssertNoErrorAsync(page);
            }
        }
        finally
        {
            await SettingsTypes.DeleteAsync(site, type.Id);
        }
    }

    private static async Task OpenAsync(IPage page, string screen, string name, string alias)
    {
        switch (screen)
        {
            case "t02-a" or "t02-b":
                await page.GetByRole(AriaRole.Button, new() { Name = "Add property", Exact = true }).First.ClickAsync();
                var search = page.GetByRole(AriaRole.Searchbox, new() { Name = "Search property editors" });
                await search.WaitForAsync();
                if (screen == "t02-b")
                {
                    await search.FillAsync("picker");
                    await Assertions.Expect(page.Locator(".zauber-item-chooser [role=status]")).ToHaveTextAsync("9 items match.");
                }

                return;
            case "t03-b":
                await page.GetByRole(AriaRole.Button, new() { Name = $"Validation of {name}", Exact = true }).ClickAsync();
                await page.GetByRole(AriaRole.Dialog, new() { Name = name, Exact = true }).WaitForAsync();
                return;
            case "t03-c":
                await page.GetByRole(AriaRole.Button, new() { Name = $"Change the alias {alias}", Exact = true }).ClickAsync();
                await page.GetByRole(AriaRole.Dialog, new() { Name = "Change alias", Exact = true }).WaitForAsync();
                return;
        }

        await page.GetByRole(AriaRole.Button, new() { Name = $"Edit the settings of {name}", Exact = true }).ClickAsync();
        var panel = page.GetByRole(AriaRole.Dialog, new() { Name = name, Exact = true });
        await panel.WaitForAsync();
        if (screen is "f10-j" or "f10-j-b")
        {
            await panel.GetByRole(AriaRole.Tab, new() { Name = "Data" }).ClickAsync();
            await panel.GetByRole(AriaRole.Textbox, new() { Name = "New name" }).FillAsync("Red");
            await panel.GetByRole(AriaRole.Button, new() { Name = "Add item" }).ClickAsync();
            if (screen == "f10-j-b")
            {
                await panel.Locator(".zauber-list-source button", new() { HasText = "Datasource" }).ClickAsync();
                await panel.Locator(".zauber-list-datasource .rz-dropdown").ClickAsync();
                await page.Locator(".rz-dropdown-item", new() { HasText = "Countries data" }).ClickAsync();
                await Assertions.Expect(panel.Locator("#listSettingsDataSourceHelp")).ToBeVisibleAsync();
            }
        }
    }
}
