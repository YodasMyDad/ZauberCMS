using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;

namespace ZauberCMS.Admin.E2E;

/// <summary>
/// The admin's light and dark theme (UI redesign R1.1, R1.2; Roadmap D505, D506): Radzen's Standard pair and the design
/// tokens, which switch on <c>data-zauber-theme</c> on <c>&lt;html&gt;</c>. The server writes the attribute from the
/// theme cookie in the same response as Radzen's stylesheet, so a dark page never paints light first; the appearance
/// toggle changes both without a reload, and a cookie from before the move to Standard keeps its choice.
/// </summary>
public class ThemeTests(AdminSite site)
{
    // The canvas token (--zauber-color-canvas) in each mode, as the browser computes the admin's background
    private const string LightCanvas = "rgb(244, 245, 247)";
    private const string DarkCanvas = "rgb(9, 9, 11)";

    [Fact]
    public async Task Dark_toggle_persists_after_reload()
    {
        await using var context = await site.NewContextAsync();
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        Assert.Equal("light", await AdminThemes.TokenModeAsync(page));
        Assert.Equal("standard-base.css", await AdminThemes.RadzenThemeFileAsync(page));
        Assert.Equal(LightCanvas, await BackgroundAsync(page));

        // A mark on this document: it is gone if the toggle reloads the page
        await page.EvaluateAsync("() => { window.zauberThemeTestMark = true; }");
        await Toggle(page, "dark_mode").ClickAsync();

        await Assertions.Expect(page.Locator("html")).ToHaveAttributeAsync("data-zauber-theme", "dark");
        await page.WaitForFunctionAsync("() => /standard-dark-base\\.css/.test(document.getElementById('radzen-theme-link').href)");
        Assert.True(await page.EvaluateAsync<bool>("() => window.zauberThemeTestMark === true"), "The toggle reloaded the page");
        Assert.Equal(DarkCanvas, await BackgroundAsync(page));
        // CookieThemeService writes the choice for the next page load
        await page.WaitForFunctionAsync($"() => document.cookie.includes('{AdminThemes.CookieName}={AdminThemes.DarkThemeName}')");

        // The reload's first response is already dark: the attribute and Radzen's dark stylesheet, no light first paint
        var response = await page.ReloadAsync();
        var html = await response!.TextAsync();
        Assert.Contains("data-zauber-theme=\"dark\"", html, StringComparison.Ordinal);
        Assert.Contains("standard-dark-base.css", html, StringComparison.Ordinal);
        await AdminPage.WaitForShellAsync(page);
        Assert.True(await AdminThemes.IsDarkAsync(page));
        Assert.Equal(DarkCanvas, await BackgroundAsync(page));

        // And back to light, again without a reload
        await Toggle(page, "light_mode").ClickAsync();
        await Assertions.Expect(page.Locator("html")).ToHaveAttributeAsync("data-zauber-theme", "light");
        await page.WaitForFunctionAsync("() => /standard-base\\.css/.test(document.getElementById('radzen-theme-link').href)");
        Assert.Equal(LightCanvas, await BackgroundAsync(page));
    }

    [Fact]
    public async Task An_old_material_dark_cookie_lands_on_standard_dark_without_a_light_flash()
    {
        await using var context = await site.NewContextAsync();
        await context.AddCookiesAsync([AdminThemes.Cookie(site.BaseUrl, AdminThemes.OldDarkThemeName)]);
        var page = await context.NewPageAsync();

        var response = await page.GotoAsync("/admin/content");
        var html = await response!.TextAsync();
        Assert.Contains("data-zauber-theme=\"dark\"", html, StringComparison.Ordinal);
        Assert.Contains("standard-dark-base.css", html, StringComparison.Ordinal);
        Assert.DoesNotContain(AdminThemes.OldDarkThemeName, html, StringComparison.Ordinal);
        // The response writes the cookie again with the new name, before the circuit's CookieThemeService reads it
        var setCookie = await response.HeaderValueAsync("set-cookie") ?? "";
        Assert.Contains($"{AdminThemes.CookieName}={AdminThemes.DarkThemeName}", setCookie, StringComparison.Ordinal);

        await AdminPage.WaitForShellAsync(page);
        // The circuit has read the browser's cookie by now; give it the time a slow machine needs to switch back, if it would
        await page.WaitForTimeoutAsync(1500);
        Assert.True(await AdminThemes.IsDarkAsync(page), $"Not dark after the circuit started: {await AdminThemes.RadzenThemeFileAsync(page)}");
        var cookie = (await context.CookiesAsync()).Single(c => c.Name == AdminThemes.CookieName);
        Assert.Equal(AdminThemes.DarkThemeName, cookie.Value);
    }

    [Fact]
    public async Task The_account_pages_follow_the_admin_s_theme()
    {
        await using var light = await site.NewContextAsync(signedIn: false);
        var lightPage = await light.NewPageAsync();
        var lightHtml = await (await lightPage.GotoAsync("/Account/Login"))!.TextAsync();
        Assert.DoesNotContain("data-zauber-theme", lightHtml, StringComparison.Ordinal);
        Assert.Contains("standard-base.css", lightHtml, StringComparison.Ordinal);
        Assert.Contains("css/zauber-theme", lightHtml, StringComparison.Ordinal);
        Assert.Equal(LightCanvas, await BackgroundAsync(lightPage));

        await using var dark = await site.NewContextAsync(signedIn: false, dark: true);
        var darkPage = await dark.NewPageAsync();
        var darkHtml = await (await darkPage.GotoAsync("/Account/Login"))!.TextAsync();
        Assert.Contains("data-zauber-theme=\"dark\"", darkHtml, StringComparison.Ordinal);
        Assert.Contains("standard-dark-base.css", darkHtml, StringComparison.Ordinal);
        Assert.True(await AdminThemes.IsDarkAsync(darkPage));
        Assert.Equal(DarkCanvas, await BackgroundAsync(darkPage));
    }

    /// <summary>
    /// ZA-667: on Radzen Standard with the tokens, dark text failed axe's colour contrast on 20 screens: the current
    /// section's name on the header's accent fill (4.0:1), Primary/Danger text and outlined buttons in the accent fill's
    /// colour on the dark surface (3.6:1), the sign-in page's link (3.6:1), and the type editor's property cards (white
    /// on the dark ramp's light grey, --rz-base-200, 1.5:1). One screen for each, in both themes.
    /// </summary>
    [Theory]
    [InlineData("A02-header")]
    [InlineData("H03-languages")]
    [InlineData("H02-global-settings")]
    [InlineData("C06-info-view")]
    [InlineData("F02-type-editor")]
    [InlineData("J01-sign-in")]
    public async Task ZA667_text_meets_contrast_in_both_themes(string screenName)
    {
        var screen = Snapshots.Screens.All.Single(s => s.FileName == screenName);
        var failures = new List<string>();
        foreach (var dark in new[] { false, true })
        {
            await using var context = await site.NewContextAsync(1440, 900, signedIn: screen.SignedIn, dark: dark);
            var page = await context.NewPageAsync();
            await page.GotoAsync(screen.Path(site.Data));
            await screen.Prepare(page, site.Data);
            var contrast = (await Accessibility.AxeReport.RunAsync(page)).Where(v => v.Rule == "color-contrast");
            failures.AddRange(contrast.SelectMany(v => v.Nodes).Select(n => $"{(dark ? "dark" : "light")}: {n.Html}"));
        }

        Assert.True(failures.Count == 0, $"{screenName}:\n" + string.Join("\n", failures));
    }

    /// <summary>
    /// ZA-668: Radzen Standard draws a decorative picture on <c>body</c> (a coloured blob at the right of the page,
    /// <c>standard-base.css</c>); the canvas token set only the colour, so it showed behind the admin and the sign-in
    /// card. The page is the canvas token alone, in both themes.
    /// </summary>
    [Theory]
    [InlineData("/admin/content", true)]
    [InlineData("/Account/Login", false)]
    public async Task ZA668_the_page_is_the_canvas_without_radzen_s_body_picture(string path, bool signedIn)
    {
        foreach (var dark in new[] { false, true })
        {
            await using var context = await site.NewContextAsync(signedIn: signedIn, dark: dark);
            var page = await context.NewPageAsync();
            await page.GotoAsync(path);
            Assert.Equal("none", await page.EvaluateAsync<string>("() => getComputedStyle(document.body).backgroundImage"));
            Assert.Equal(dark ? DarkCanvas : LightCanvas, await BackgroundAsync(page));
        }
    }

    [Fact]
    public async Task ZA730_the_appearance_button_is_named_by_the_theme_it_switches_to_and_is_not_a_pressed_toggle()
    {
        // Radzen's toggle said "Switch to light theme, toggle button, pressed" in dark. Umbraco's theme is a plain
        // choice: an icon button named and tooltipped by the theme it switches to, nothing pressed
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        var button = page.Locator(".rz-header .zauber-appearance-toggle");
        await Assertions.Expect(button).ToHaveAttributeAsync("aria-label", "Switch to dark theme");
        await Assertions.Expect(button).ToHaveAttributeAsync("title", "Switch to dark theme");
        Assert.Null(await button.GetAttributeAsync("aria-pressed"));
        await Assertions.Expect(button).ToContainTextAsync("dark_mode");

        await button.ClickAsync();
        await Assertions.Expect(page.Locator("html")).ToHaveAttributeAsync("data-zauber-theme", "dark");
        await Assertions.Expect(button).ToHaveAttributeAsync("aria-label", "Switch to light theme");
        await Assertions.Expect(button).ToHaveAttributeAsync("title", "Switch to light theme");
        await Assertions.Expect(button).ToContainTextAsync("light_mode");
        Assert.Null(await button.GetAttributeAsync("aria-pressed"));

        // The choice is kept for the next page load
        await page.WaitForFunctionAsync($"() => document.cookie.includes('{AdminThemes.CookieName}={AdminThemes.DarkThemeName}')");
        await button.ClickAsync();
        await Assertions.Expect(page.Locator("html")).ToHaveAttributeAsync("data-zauber-theme", "light");
        await Assertions.Expect(button).ToHaveAttributeAsync("aria-label", "Switch to dark theme");
    }

    /// <summary>
    /// ZA-746: an outlined (secondary) button's edge is color-border-control, a control boundary at 3:1 or more (guide
    /// §4.1, §9), and color-border-control-hover under the pointer. Radzen's
    /// <c>.rz-button.rz-variant-outlined.rz-base.rz-shade-default</c> (four classes, <c>standard-base.css</c>) beat the
    /// theme's three-class rule and drew it in <c>--rz-base-200</c> (the divider, #E4E6EB) in light and
    /// <c>--rz-base-600</c> (#3F3F46) in dark. Every outlined button on screens that have them: the panel's forms and
    /// footer, the workspace footer, a block panel's Cancel, Global settings' small icon button.
    /// </summary>
    [Theory]
    [InlineData("A08-your-account")]
    [InlineData("C02-content-workspace")]
    [InlineData("D06-block-panel")]
    [InlineData("H02-global-settings")]
    public async Task ZA746_an_outlined_button_s_edge_is_the_control_border_in_both_themes(string screenName)
    {
        var screen = Snapshots.Screens.All.Single(s => s.FileName == screenName);
        foreach (var dark in new[] { false, true })
        {
            await using var context = await site.NewContextAsync(1440, 900, signedIn: screen.SignedIn, dark: dark);
            var page = await context.NewPageAsync();
            await page.GotoAsync(screen.Path(site.Data));
            await screen.Prepare(page, site.Data);
            await page.Mouse.MoveAsync(0, 0);

            var edge = await TokenColourAsync(page, "--zauber-color-border-control");
            var edges = await page.EvaluateAsync<string[]>(
                "() => [...document.querySelectorAll('.rz-button.rz-variant-outlined.rz-base')].filter(b => b.offsetParent)" +
                ".map(b => `${b.textContent.trim()}: ${getComputedStyle(b).boxShadow}`)");
            Assert.NotEmpty(edges);
            Assert.All(edges, e => Assert.EndsWith($": {edge} 0px 0px 0px 1px inset", e));

            // One the pointer can reach: the top panel's when a panel is open (the page under it is behind the scrim)
            var panels = page.Locator("[data-zauber-panel]");
            var top = await panels.CountAsync() > 0 ? panels.Last : page.Locator("body");
            var button = top.Locator(".rz-button.rz-variant-outlined.rz-base:not(.rz-state-disabled)").Locator("visible=true").Last;
            await button.HoverAsync();
            Assert.Equal($"{await TokenColourAsync(page, "--zauber-color-border-control-hover")} 0px 0px 0px 1px inset",
                await button.EvaluateAsync<string>("b => getComputedStyle(b).boxShadow"));
        }
    }

    /// <summary>
    /// ZA-748: Radzen's confirm (the unsaved-changes prompt, C05) drew its Cancel as Base + Filled in Radzen's own
    /// <c>--rz-base</c> and <c>--rz-on-base</c>, which are not tokens, and both its buttons were 36px at every width. Cancel
    /// is a secondary button (guide §6.6), in both themes, and both are 44px targets at 768px and below (guide §10). The
    /// prompt is our confirm since R3.9 (its "Keep editing" is the secondary button).
    /// </summary>
    [Theory]
    [InlineData(390, 44)]
    [InlineData(768, 44)]
    [InlineData(1440, 36)]
    public async Task ZA748_a_confirm_s_cancel_is_a_secondary_button_and_its_buttons_are_touch_targets_at_768_and_below(
        int width, int height)
    {
        var screen = Snapshots.Screens.All.Single(s => s.FileName == "C05-unsaved-changes-prompt");
        foreach (var dark in new[] { false, true })
        {
            await using var context = await site.NewContextAsync(width, width > 768 ? 900 : 844, dark: dark);
            var page = await context.NewPageAsync();
            await page.GotoAsync(screen.Path(site.Data));
            await screen.Prepare(page, site.Data);
            await page.Mouse.MoveAsync(0, 0);

            var buttons = page.Locator(".zauber-dlg-btns .rz-button");
            Assert.Equal(2, await buttons.CountAsync());
            Assert.All(await buttons.EvaluateAllAsync<int[]>("bs => bs.map(b => b.offsetHeight)"), h => Assert.Equal(height, h));

            var drawn = await page.Locator(".zauber-dlg-btns .rz-button.rz-base").EvaluateAsync<string[]>(
                "b => { const s = getComputedStyle(b); return [s.backgroundColor, s.color, s.boxShadow]; }");
            Assert.Equal([
                await TokenColourAsync(page, "--zauber-color-surface"),
                await TokenColourAsync(page, "--zauber-color-text"),
                $"{await TokenColourAsync(page, "--zauber-color-border-control")} 0px 0px 0px 1px inset"], drawn);
        }
    }

    // A token's colour as the browser computes it (rgb(…))
    private static Task<string> TokenColourAsync(IPage page, string token) => page.EvaluateAsync<string>(
        "t => { const e = document.createElement('i'); e.style.color = `var(${t})`; document.body.append(e); " +
        "const c = getComputedStyle(e).color; e.remove(); return c; }", token);

    // The appearance toggle in the header, by the icon it shows: dark_mode in light, light_mode in dark
    private static ILocator Toggle(IPage page, string icon) =>
        page.Locator(".rz-header .rz-button").Filter(new LocatorFilterOptions { HasText = icon });

    private static Task<string> BackgroundAsync(IPage page) =>
        page.EvaluateAsync<string>("() => getComputedStyle(document.body).backgroundColor");
}
