using System.Text.RegularExpressions;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// ZA-658 &amp; ZA-1470 (RV-530; s08-a, s08-c, s10-b; guide §7.7): the content dashboard places Your activity and
/// Recent activity in a 2-column grid above 768px and collapses to 1 column at 768px and below, using token spacing.
/// </summary>
public class ContentDashboardLayoutTests
{
    [Fact]
    public void ZA658_the_content_dashboard_is_one_column_on_a_phone_and_two_from_768()
    {
        var css = File.ReadAllText(Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "Admin", "Dashboards",
            "MainContentDashboard.razor.css"));

        // Never a fixed repeat(2, ...) without a mobile single-column override
        Assert.DoesNotContain("repeat(2,", css, StringComparison.Ordinal);
        var stack = Regex.Match(css, @"\.zauber-content-dash\s*\{(?<body>[^}]*)\}").Groups["body"].Value;
        Assert.Contains("flex-direction: column;", stack, StringComparison.Ordinal);
        Assert.Contains("var(--zauber-space-5)", stack, StringComparison.Ordinal);

        // Two equal minmax(0, 1fr) columns for Your activity + Recent activity on desktop, collapsing at <=768px
        var grid = Regex.Match(css, @"\.zauber-dash-grid\s*\{(?<body>[^}]*)\}").Groups["body"].Value;
        Assert.Contains("grid-template-columns: minmax(0, 1fr) minmax(0, 1fr);", grid, StringComparison.Ordinal);
        Assert.Contains("var(--zauber-space-5)", grid, StringComparison.Ordinal);

        var mobile = Regex.Match(css, @"@media\s*\(max-width:\s*768px\)\s*\{(?<body>[\s\S]*)\}").Groups["body"].Value;
        Assert.Contains("grid-template-columns: minmax(0, 1fr);", mobile, StringComparison.Ordinal);
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "ZauberCMS.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("ZauberCMS.sln not found");
    }
}
