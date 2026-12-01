using Microsoft.Playwright;

namespace ZauberCMS.Admin.E2E.Infrastructure;

/// <summary>
/// The admin's light and dark theme, as a test chooses them: the <c>ZauberAdminTheme</c> cookie that the appearance
/// toggle writes (<c>ZauberCMS.Components/Admin/Layout/AdminTheme.cs</c>), read by App.razor and the account layout
/// before the page is drawn. No cookie is the default (light) theme. Since UI redesign R1.1 (Roadmap D505) the admin
/// is on Radzen's Standard theme, and the design tokens switch on <c>data-zauber-theme</c> on <c>&lt;html&gt;</c>.
/// </summary>
public static class AdminThemes
{
    public const string CookieName = "ZauberAdminTheme";

    /// <summary>
    /// The Radzen theme the toggle writes for dark. A name the site does not know is read as light, which
    /// <see cref="IsDarkAsync"/> catches.
    /// </summary>
    public const string DarkThemeName = "standard-dark";

    /// <summary>The dark theme's name before R1.1: a browser that still has it gets <see cref="DarkThemeName"/>.</summary>
    public const string OldDarkThemeName = "material-dark";

    public static Cookie DarkCookie(string baseUrl) => Cookie(baseUrl, DarkThemeName);

    public static Cookie Cookie(string baseUrl, string value) => new() { Name = CookieName, Value = value, Url = baseUrl };

    /// <summary>
    /// True when the page is dark on both sides: Radzen's dark stylesheet (<c>standard-dark-base.css</c>) is loaded and
    /// <c>&lt;html&gt;</c> has <c>data-zauber-theme="dark"</c>, which switches the design tokens.
    /// </summary>
    public static Task<bool> IsDarkAsync(IPage page) =>
        page.EvaluateAsync<bool>(
            "() => [...document.querySelectorAll('link[rel=stylesheet]')].some(l => /standard-dark[-.]/.test(l.href)) " +
            "&& document.documentElement.getAttribute('data-zauber-theme') === 'dark'");

    /// <summary>The value of <c>data-zauber-theme</c> on <c>&lt;html&gt;</c> now (null when there is none).</summary>
    public static Task<string?> TokenModeAsync(IPage page) =>
        page.EvaluateAsync<string?>("() => document.documentElement.getAttribute('data-zauber-theme')");

    /// <summary>The Radzen theme stylesheet the page has now (its file name, such as <c>standard-dark-base.css</c>).</summary>
    public static Task<string?> RadzenThemeFileAsync(IPage page) =>
        page.EvaluateAsync<string?>(
            "() => { const l = document.getElementById('radzen-theme-link'); return l ? new URL(l.href).pathname.split('/').pop() : null; }");
}
