namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// Layout regressions the UI redesign's P1 re-snap found against the "before" set (Docs/ui-ux/UI-UX-GUIDE.md §14.3).
/// Each reads the rule that fixes it; the browser check is the snapshot suite (tests/ZauberCMS.Admin.E2E).
/// </summary>
public class ResnapRegressionTests
{
    private static readonly string Components = Path.Combine(RepositoryRoot(), "ZauberCMS.Components");

    /// <summary>
    /// ZA-TBD: the token map sets Radzen's --rz-layout-body-padding to 0 (guide §4.10) for P3's workspace, which gives
    /// the page its own inset; until then every page sat flush against the header, the sidebar and the window's edge,
    /// and a tab's first field sat on the tab bar's underline.
    /// </summary>
    [Fact]
    public void ZATBD_a_page_keeps_its_inset_and_a_tab_s_content_its_step_under_the_tabs()
    {
        var layout = File.ReadAllText(Path.Combine(Components, "Admin", "Layout", "SectionLayout.razor"));
        Assert.Contains("<RadzenBody class=\"zauber-body\">", layout, StringComparison.Ordinal);

        var components = Css("zauber-components.css");
        Assert.Matches(@"\.rz-body\.zauber-body\s*\{\s*padding: var\(--zauber-space-4\);", components);

        var theme = Css("zauber-theme.css");
        Assert.Matches(@"\.rz-tabview-panels \{[^}]*padding: var\(--zauber-space-4\) 0 0;", theme);
    }

    private static string Css(string file) =>
        File.ReadAllText(Path.Combine(Components, "wwwroot", "css", file));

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
