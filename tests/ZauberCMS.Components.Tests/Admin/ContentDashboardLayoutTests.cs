using System.Text.RegularExpressions;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// ZA-658: the content dashboard was a fixed two-column grid at every width, so at 390px each part had half a
/// phone's width. Guide §7.7: one column at 390, two at 768 and up.
/// </summary>
public class ContentDashboardLayoutTests
{
    [Fact]
    public void ZA658_the_content_dashboard_is_one_column_on_a_phone_and_two_from_768()
    {
        var css = File.ReadAllText(Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "Admin", "Dashboards",
            "MainContentDashboard.razor.css"));
        var grid = Regex.Match(css, @"\.zauber-dashboard-grid\s*\{(?<body>[^}]*)\}").Groups["body"].Value;

        // No fixed count of columns
        Assert.DoesNotContain("repeat(2,", grid, StringComparison.Ordinal);
        // As many columns as fit, each at least five 64px steps and at least half the row (so never more than two:
        // at 390 one, from 768 two), and never wider than the row
        Assert.Contains("repeat(auto-fit, minmax(min(100%, max(calc(var(--zauber-space-10) * 5), " +
                        "calc((100% - var(--zauber-space-4)) / 2))), 1fr))", grid, StringComparison.Ordinal);

        // The unpublished pages run across the row whether it has one column or two: a "span 2" in one column made
        // a second, implicit column
        var unpublished = Regex.Match(css, @"\.zauber-dashboard-unpublished\s*\{(?<body>[^}]*)\}").Groups["body"].Value;
        Assert.Contains("grid-column: 1 / -1;", unpublished, StringComparison.Ordinal);
        Assert.DoesNotContain("span 2", css, StringComparison.Ordinal);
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
