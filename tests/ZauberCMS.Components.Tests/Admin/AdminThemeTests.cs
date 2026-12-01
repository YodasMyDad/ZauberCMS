using ZauberCMS.Components.Admin.Layout;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// The admin's theme cookie (ZA-319) on Radzen's Standard theme (Roadmap D505, UI redesign R1.1): a cookie written
/// on the material theme keeps its light or dark choice, and nothing but a Standard theme's name reaches the page.
/// </summary>
public class AdminThemeTests
{
    [Theory]
    [InlineData("material", AdminTheme.Light)]
    [InlineData("material-dark", AdminTheme.Dark)]
    [InlineData("standard", AdminTheme.Light)]
    [InlineData("standard-dark", AdminTheme.Dark)]
    [InlineData("software-dark", AdminTheme.Light)]
    [InlineData("not-a-theme", AdminTheme.Light)]
    [InlineData("material-dark\"><script>", AdminTheme.Light)]
    [InlineData("", AdminTheme.Light)]
    [InlineData(null, AdminTheme.Light)]
    public void Old_cookie_maps_to_standard(string? cookie, string theme)
    {
        Assert.Equal(theme, AdminTheme.FromCookie(cookie));
    }

    [Fact]
    public void The_theme_names_are_radzen_s_standard_pair()
    {
        Assert.Equal("standard", AdminTheme.Light);
        Assert.Equal("standard-dark", AdminTheme.Dark);
        Assert.Equal("ZauberAdminTheme", AdminTheme.CookieName);
    }

    [Theory]
    [InlineData(AdminTheme.Dark, "dark")]
    [InlineData(AdminTheme.Light, "light")]
    [InlineData(null, "light")]
    public void The_token_mode_follows_the_theme(string? theme, string mode)
    {
        Assert.Equal(mode, AdminTheme.TokenMode(theme));
        Assert.Equal(mode == "dark", AdminTheme.IsDark(theme));
    }

    [Fact]
    public void The_admin_loads_standard_without_the_wcag_file_and_rewrites_an_old_cookie()
    {
        var app = File.ReadAllText(Path.Combine(RepositoryRoot(), "ZauberCMS", "Components", "App.razor"));

        Assert.Contains("<RadzenTheme Theme=\"@ThemeName\"", app, StringComparison.Ordinal);
        Assert.DoesNotContain("Wcag=\"true\"", app, StringComparison.Ordinal);
        Assert.DoesNotContain("Wcag = true", app, StringComparison.Ordinal);
        Assert.DoesNotContain("\"material", app, StringComparison.Ordinal);
        // CookieThemeService would put an old cookie's material theme back in the circuit: it is written again
        Assert.Contains("Response.Cookies.Append(AdminTheme.CookieName, ThemeName", app, StringComparison.Ordinal);

        var layout = File.ReadAllText(Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "Admin", "Layout",
            "SectionLayout.razor"));
        // The header's appearance button switches between the two (ZA-730: our icon button, not Radzen's toggle)
        Assert.Contains("ThemeService.SetTheme(AdminTheme.IsDark(ThemeService.Theme) ? AdminTheme.Light : AdminTheme.Dark)",
            layout, StringComparison.Ordinal);
        Assert.DoesNotContain("<RadzenAppearanceToggle", layout, StringComparison.Ordinal);
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "ZauberCMS.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("ZauberCMS.sln not found above the test output.");
    }
}
