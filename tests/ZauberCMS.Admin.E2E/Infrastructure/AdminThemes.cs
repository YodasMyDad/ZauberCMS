using Microsoft.Playwright;

namespace ZauberCMS.Admin.E2E.Infrastructure;

/// <summary>
/// The admin's light and dark theme, as a test chooses them: the <c>ZauberAdminTheme</c> cookie that the appearance
/// toggle writes (<c>ZauberCMS.Components/Admin/Layout/AdminTheme.cs</c>), read by App.razor and the account layout
/// before the page is drawn. No cookie is the default (light) theme.
/// </summary>
public static class AdminThemes
{
    public const string CookieName = "ZauberAdminTheme";

    /// <summary>
    /// The Radzen theme the toggle writes for dark. A new theme (UI redesign P1) changes this one value; a name Radzen
    /// does not know is ignored by the site and the page would be light, which <see cref="IsDarkAsync"/> catches.
    /// </summary>
    public const string DarkThemeName = "material-dark";

    public static Cookie DarkCookie(string baseUrl) => new() { Name = CookieName, Value = DarkThemeName, Url = baseUrl };

    /// <summary>True when the page loaded a dark theme stylesheet (Radzen's <c>…-dark…css</c>).</summary>
    public static Task<bool> IsDarkAsync(IPage page) =>
        page.EvaluateAsync<bool>("() => [...document.querySelectorAll('link[rel=stylesheet]')].some(l => /-dark[-.]/.test(l.href))");
}
