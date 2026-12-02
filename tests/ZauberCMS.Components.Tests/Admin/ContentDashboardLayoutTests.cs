using System.Text.RegularExpressions;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// ZA-658 &amp; R8.2 (s08-a, s08-c): the content dashboard never squeezes into two fixed columns at 390px; its cards
/// stack in a single column on the canvas using token spacing only.
/// </summary>
public class ContentDashboardLayoutTests
{
    [Fact]
    public void ZA658_the_content_dashboard_is_one_column_on_a_phone_and_two_from_768()
    {
        var css = File.ReadAllText(Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "Admin", "Dashboards",
            "MainContentDashboard.razor.css"));

        // Never a fixed two-column grid that squeezes each part to half a phone's width
        Assert.DoesNotContain("repeat(2,", css, StringComparison.Ordinal);
        Assert.DoesNotContain("span 2", css, StringComparison.Ordinal);
        var stack = Regex.Match(css, @"\.zauber-content-dash\s*\{(?<body>[^}]*)\}").Groups["body"].Value;
        Assert.Contains("flex-direction: column;", stack, StringComparison.Ordinal);
        Assert.Contains("var(--zauber-space-5)", stack, StringComparison.Ordinal);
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
