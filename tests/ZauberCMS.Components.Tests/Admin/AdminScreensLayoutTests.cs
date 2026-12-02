using System.Text.RegularExpressions;
using ZauberCMS.Components.Admin.Shared.Dialogs;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// Phase 10ui-2c (Roadmap D390–D393): the Structure, Users, Settings and SEO screens in the convention of
/// Docs/AdminUI.md "Typography and page layout", and what was found on the way (ZA-540…ZA-549).
/// </summary>
public class AdminScreensLayoutTests
{
    [Fact]
    public async Task ZA540_the_change_alias_panel_s_box_is_named_by_its_label()
    {
        var html = await AdminRenderer.RenderAsync<ChangeAlias>(_ => { }, new Dictionary<string, object?>
        {
            [nameof(ChangeAlias.PropertyType)] = new PropertyType { Name = "Title", Alias = "title" }
        });

        // The label pointed at nothing, so the box had no name (axe "label", critical, in the browser)
        Assert.Contains("for=\"propertyChangeAlias\"", html, StringComparison.Ordinal);
        Assert.Matches("<input[^>]*\\bid=\"propertyChangeAlias\"", html);
    }

    [Fact]
    public void ZA541_the_unhandled_error_bar_is_drawn_in_the_theme_s_colours()
    {
        var css = File.ReadAllText(Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "Admin", "Layout", "SectionLayout.razor.css"));
        var host = Regex.Match(css, @"#blazor-error-ui\s*\{(?<body>[^}]*)\}").Groups["body"].Value;
        var bar = Regex.Match(css, @"\.zauber-error-bar\s*\{(?<body>[^}]*)\}").Groups["body"].Value;

        // lightyellow under the dark theme's light text could not be read; its link was the browser's blue.
        // R8.6 (screens-05-12/s12-a, RV-522) draws the bar on tokens (z-error, danger+header-bg mix, on-accent text).
        Assert.DoesNotContain("lightyellow", css, StringComparison.Ordinal);
        Assert.Contains("var(--zauber-z-error)", host, StringComparison.Ordinal);
        Assert.Contains("var(--zauber-color-danger)", bar, StringComparison.Ordinal);
        Assert.Contains("var(--zauber-color-header-bg)", bar, StringComparison.Ordinal);
        Assert.Contains("color: var(--zauber-color-on-accent)", bar, StringComparison.Ordinal);
        Assert.Matches(@"#blazor-error-ui \.reload\s*\{[^}]*color:\s*var\(--zauber-color-on-accent\)", css);
    }

    [Fact]
    public void ZA549_the_error_bar_closes_from_a_named_button_and_the_redirects_list_is_paged()
    {
        var components = Path.Combine(RepositoryRoot(), "ZauberCMS.Components");
        var layout = File.ReadAllText(Path.Combine(components, "Admin", "Layout", "SectionLayout.razor"));
        var redirects = File.ReadAllText(Path.Combine(components, "Seo", "SeoRedirects.razor"));

        // A span the keyboard could not reach, named by its glyph; blazor.web.js closes the bar from the class
        Assert.Matches("<button type=\"button\" class=\"dismiss[^\"]*\" aria-label=\"@L\\[\"general_close\"\\]\"", layout);
        Assert.DoesNotContain("<span class=\"dismiss\">", layout, StringComparison.Ordinal);
        // No page size read every redirect and drew it at once (the list pages its rows, R7.5)
        Assert.Matches(@"const int PageSize = [1-9]\d*;", redirects);
    }

    [Fact]
    public void ZA542_the_redirect_panel_s_link_is_in_the_theme_s_colour()
    {
        var source = File.ReadAllText(Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "Seo", "Dialogs", "AddEditRedirect.razor"));
        var link = Regex.Match(source, "<a [^>]*regex101[^>]*>").Value;

        // A plain <a> was the browser's blue, unreadable on the dark theme's panel (axe color-contrast); the accent fill
        // after it was too (ZA-708, StatusColourContrastTests): Radzen's link, in the link colour
        Assert.Contains("class=\"rz-link\"", link, StringComparison.Ordinal);
    }

    // D390 (an editor's header inside its form, so Enter in the name box saves): the content type editor (R5.1) and the
    // user and role pages (R7.7, R7.8) are workspaces now, tested in ContentTypeWorkspaceTests and
    // UsersPagesTests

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
