using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;

namespace ZauberCMS.Admin.E2E;

/// <summary>
/// Regression tests for visual defects found by comparing after-P8 captures against the approved mock-ups
/// (lane p8x, <c>pairs-p8/</c>):
/// <list type="bullet">
/// <item><b>ZA-1500</b>: Content dashboard welcome block sits directly on the canvas with <c>type-title</c> (18px) rather than inside a bordered card (<c>s08-a</c>, <c>s08-c</c>, <c>s10-b</c>).</item>
/// <item><b>ZA-1501</b>: C13 Unpublished content panel page links use <c>color-text-title</c> at rest rather than blue <c>color-accent-text</c>, and load failure clears any stale subtitle (<c>c13-a</c>–<c>c13-d</c>).</item>
/// <item><b>ZA-1502</b>: Media dashboard desktop non-image file icons sit inside a bordered 36×36 <c>color-surface-alt</c> tile matching image thumbnails (<c>p09-a</c>).</item>
/// <item><b>ZA-1503</b>: Account mobile (≤768px) Show/Hide password toggle preserves its 44×44 touch target while clipping its hover/active fill inside the password input's 1px border (<c>s11-g</c>).</item>
/// </list>
/// </summary>
public class P8MockupPairsTests(AdminSite site)
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ZA1500_Content_dashboard_welcome_sits_on_canvas_with_title_typography(bool dark)
    {
        await using var context = await site.NewContextAsync(1440, 900, dark: dark);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await AdminPage.WaitForLoadedAsync(page);

        var welcome = page.Locator(".zauber-dash-welcome");
        await Assertions.Expect(welcome).ToBeVisibleAsync();

        // s08-a / s08-c / s10-b: Welcome sits directly on the canvas (no bordered white/dark card box)
        await Assertions.Expect(welcome).Not.ToHaveClassAsync(new System.Text.RegularExpressions.Regex(@"\bzauber-box\b"));
        await Assertions.Expect(welcome).ToHaveCSSAsync("border-top-width", "0px");
        await Assertions.Expect(welcome).ToHaveCSSAsync("background-color", "rgba(0, 0, 0, 0)");

        // Heading uses type-title (18px, 600), not type-heading (15px)
        var heading = welcome.Locator("h2");
        await Assertions.Expect(heading).ToHaveCSSAsync("font-size", "18px");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ZA1501_Unpublished_panel_links_use_title_colour_at_rest(bool dark)
    {
        await using var context = await site.NewContextAsync(1440, 900, dark: dark);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await AdminPage.WaitForLoadedAsync(page);

        await page.Locator("[data-zauber-unpublished-card]").GetByRole(AriaRole.Button, new() { Name = "Show the list" }).ClickAsync();
        var dialog = page.Locator("[role=\"dialog\"]").Last;
        var link = dialog.Locator(".zauber-unpub-link:visible").First;
        await Assertions.Expect(link).ToBeVisibleAsync();

        // c13-a / c13-b / c13-d: row page name links use color-text-title at rest (turning accent on hover)
        var matchesTitle = await link.EvaluateAsync<bool>(
            """
            el => {
                const probe = document.createElement('span');
                probe.style.color = 'var(--zauber-color-text-title)';
                document.body.appendChild(probe);
                const expected = getComputedStyle(probe).color;
                probe.remove();
                return getComputedStyle(el).color === expected;
            }
            """);
        Assert.True(matchesTitle, $"Expected C13 page link colour to match --zauber-color-text-title in {(dark ? "dark" : "light")} mode.");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ZA1502_Media_dashboard_desktop_file_icons_render_in_bordered_tiles(bool dark)
    {
        await using var context = await site.NewContextAsync(1440, 900, dark: dark);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/media");
        await AdminPage.WaitForLoadedAsync(page);

        var tile = page.Locator(".zauber-media-dash-table .zauber-dash-row-icon").First;
        await Assertions.Expect(tile).ToBeVisibleAsync();

        // p09-a: non-image file icons sit in a 36x36 rounded tile with a 1px divider border matching image thumbnails
        await Assertions.Expect(tile).ToHaveCSSAsync("width", "36px");
        await Assertions.Expect(tile).ToHaveCSSAsync("height", "36px");
        await Assertions.Expect(tile).ToHaveCSSAsync("border-top-width", "1px");
        await Assertions.Expect(tile).ToHaveCSSAsync("border-top-style", "solid");
        await Assertions.Expect(tile).ToHaveCSSAsync("border-radius", "4px");
    }

    [Fact]
    public async Task ZA1503_Account_mobile_password_toggle_keeps_44px_target_inside_input_border()
    {
        await using var context = await site.NewContextAsync(390, 844, signedIn: false, dark: false);
        var page = await context.NewPageAsync();
        await page.GotoAsync("/Account/Login");

        var toggle = page.Locator(".zauber-account-pw-toggle");
        await Assertions.Expect(toggle).ToBeVisibleAsync();

        var box = await toggle.BoundingBoxAsync();
        Assert.NotNull(box);
        Assert.True(box.Width >= 44 && box.Height >= 44,
            $"Expected mobile password toggle >= 44x44px, got {box.Width}x{box.Height}px");

        // s11-g: hover/active fill clips to padding-box inside a 1px transparent border so the password input's border stays unbroken
        await Assertions.Expect(toggle).ToHaveCSSAsync("background-clip", "padding-box");
        await Assertions.Expect(toggle).ToHaveCSSAsync("border-top-width", "1px");
        await Assertions.Expect(toggle).ToHaveCSSAsync("border-top-style", "solid");
    }
}
