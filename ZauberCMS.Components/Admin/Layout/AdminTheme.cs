namespace ZauberCMS.Components.Admin.Layout;

/// <summary>
/// The admin's light or dark theme, kept in a cookie so a full page load keeps it (ZA-319). The appearance toggle
/// writes it (Radzen's <c>CookieThemeService</c>, which the admin layout starts); the page reads it before it is
/// drawn, so it never shows the light theme first. The admin is on Radzen's free Standard theme with ZauberCMS's
/// tokens over it (<c>zauber-theme.css</c>; Docs/AdminUI.md "Styling", Roadmap D505).
/// </summary>
public static class AdminTheme
{
    /// <summary>The cookie's name: it holds the theme's name, <see cref="Light"/> or <see cref="Dark"/>.</summary>
    public const string CookieName = "ZauberAdminTheme";

    /// <summary>How long the cookie is kept: a year, from the last time the theme was set.</summary>
    public static readonly TimeSpan CookieDuration = TimeSpan.FromDays(365);

    /// <summary>Radzen's light theme the admin uses.</summary>
    public const string Light = "standard";

    /// <summary>Radzen's dark theme the admin uses.</summary>
    public const string Dark = "standard-dark";

    // The dark theme before the move to Standard: a cookie written then keeps its choice
    private const string OldDark = "material-dark";

    /// <summary>
    /// The theme a cookie means: <see cref="Dark"/> for the dark theme, also the one written before the move to
    /// Standard (<c>material-dark</c>); <see cref="Light"/> for anything else, an old <c>material</c>, none, or a
    /// value that is not a theme. Never the cookie's own text, so nothing else reaches the page.
    /// </summary>
    public static string FromCookie(string? value) => value is Dark or OldDark ? Dark : Light;

    /// <summary>Whether a theme's name is the admin's dark theme.</summary>
    public static bool IsDark(string? theme) => string.Equals(theme, Dark, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The value of <c>data-zauber-theme</c> on <c>&lt;html&gt;</c> for a theme: <c>dark</c> or <c>light</c>. The
    /// tokens in <c>zauber-theme.css</c> switch on it (<c>:root[data-zauber-theme="dark"]</c>).
    /// </summary>
    public static string TokenMode(string? theme) => IsDark(theme) ? "dark" : "light";
}
