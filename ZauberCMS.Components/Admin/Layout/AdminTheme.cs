using Radzen;

namespace ZauberCMS.Components.Admin.Layout;

/// <summary>
/// The admin's light or dark theme, kept in a cookie so a full page load keeps it (ZA-319). The appearance toggle
/// writes it (Radzen's <c>CookieThemeService</c>, which the admin layout starts); the page reads it before it is
/// drawn, so it never shows the light theme first.
/// </summary>
public static class AdminTheme
{
    /// <summary>The cookie's name: it holds the theme's name, such as <c>material-dark</c>.</summary>
    public const string CookieName = "ZauberAdminTheme";

    /// <summary>The theme a cookie names, when it is one of Radzen's; null for none or anything else.</summary>
    public static string? FromCookie(string? value) =>
        string.IsNullOrEmpty(value) ? null : Themes.All.FirstOrDefault(theme => theme.Value == value)?.Value;
}
