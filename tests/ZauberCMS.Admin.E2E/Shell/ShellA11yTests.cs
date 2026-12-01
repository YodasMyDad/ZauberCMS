using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;

namespace ZauberCMS.Admin.E2E.Shell;

/// <summary>
/// The shell's landmarks and skip link (UI redesign R2.2, A09; guide §9): one banner, one main, the sidebar a
/// navigation named after its section and the section links a second one named "Sections"; "Skip to content" is the
/// first Tab stop and moves the focus to the main region.
/// </summary>
public class ShellA11yTests(AdminSite site)
{
    // axe's landmark rules (best practices, so outside the WCAG tags) and bypass (WCAG 2.4.1)
    private static readonly string[] LandmarkRules =
    [
        "bypass", "landmark-banner-is-top-level", "landmark-main-is-top-level", "landmark-no-duplicate-banner",
        "landmark-no-duplicate-main", "landmark-one-main", "landmark-unique", "region"
    ];

    [Theory]
    [InlineData(1440, 900)]
    [InlineData(390, 844)]
    public async Task Skip_link_moves_focus_to_main(int width, int height)
    {
        await using var context = await site.NewContextAsync(width, height);
        var page = await context.NewPageAsync();
        var path = $"/admin/content/updatecontent/{site.Data.AboutId}";
        await AdminPage.GotoAsync(page, path);
        await page.Locator("input.zauber-name-field").WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);

        // The first Tab stop, out of sight until it has the focus
        var skip = page.Locator("a.zauber-skip");
        Assert.True((await skip.BoundingBoxAsync())!.Y < 0, "The skip link shows before it has the focus");
        await page.Keyboard.PressAsync("Tab");
        Assert.True(await skip.EvaluateAsync<bool>("a => a === document.activeElement"), "The skip link is not the first Tab stop");
        await Assertions.Expect(skip).ToHaveTextAsync("Skip to content");
        var box = (await skip.BoundingBoxAsync())!;
        Assert.InRange(box.Y, 0, height);

        await page.Keyboard.PressAsync("Enter");
        Assert.Equal("zauber-main", await page.EvaluateAsync<string>("() => document.activeElement.id"));
        Assert.Equal("main", await page.EvaluateAsync<string>("() => document.activeElement.getAttribute('role')"));
        // No navigation: the address keeps no #fragment
        Assert.Equal(path, new Uri(page.Url).PathAndQuery);
        Assert.Equal("", new Uri(page.Url).Fragment);

        // The next Tab is the page's own first control, inside the main region
        await page.Keyboard.PressAsync("Tab");
        Assert.True(await page.EvaluateAsync<bool>(
            "() => !!document.activeElement.closest('[role=main]') && document.activeElement.id !== 'zauber-main'"));
        await AdminPage.AssertNoErrorAsync(page);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task The_shell_has_one_banner_one_main_and_named_navigations(bool dark)
    {
        await using var context = await site.NewContextAsync(1440, 900, dark: dark);
        var page = await context.NewPageAsync();
        // A page, not the section's dashboard: its two lists' pagers are both "Pagination" (landmark-unique), which is
        // the dashboards' to settle (R8.3), not the shell's
        await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{site.Data.AboutId}");
        await page.Locator("input.zauber-name-field").WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);

        await Assertions.Expect(page.GetByRole(AriaRole.Banner)).ToHaveCountAsync(1);
        await Assertions.Expect(page.GetByRole(AriaRole.Main)).ToHaveCountAsync(1);
        Assert.Equal("zauber-main", await page.GetByRole(AriaRole.Main).GetAttributeAsync("id"));
        await Assertions.Expect(page.GetByRole(AriaRole.Banner).GetByRole(AriaRole.Navigation, new() { Name = "Sections" }))
            .ToHaveCountAsync(1);
        await Assertions.Expect(page.GetByRole(AriaRole.Navigation, new() { Name = "Content tree" })).ToHaveCountAsync(1);

        var violations = await AxeReport.RunRulesAsync(page, LandmarkRules);
        Assert.True(violations.Count == 0, string.Join("\n", violations.Select(v =>
            $"{v.Rule}: {string.Join(" | ", v.Nodes.Select(n => n.Html))}")));
    }
}
