namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// The tree's CSS defects P1's markup review found (ZA-704, ZA-705), read from the stylesheets; the browser check is the
/// E2E tree tests (TreeTests: the rows run the sidebar's width).
/// </summary>
public class TreeStyleFixesTests
{
    [Fact]
    public void ZA704_the_tree_is_as_wide_as_the_sidebar_so_its_rows_fill_it()
    {
        var theme = Css("zauber-theme.css");
        Assert.Matches(@"(?m)^\.rz-tree \{ display: block; width: 100%;", theme);
    }

    [Fact]
    public void ZA705_the_focused_row_has_one_ring_not_a_second_one_round_its_label()
    {
        // Radzen's own label ring is (0,5,0): the rule that takes it off names the same parts
        var theme = Css("zauber-theme.css");
        Assert.Matches(@"\.rz-tree:focus-visible \.rz-treenode-content\.rz-state-focused \.rz-treenode-label \{ outline: none; \}", theme);
        Assert.Matches(@"\.rz-tree:focus-visible \.rz-treenode-content\.rz-state-focused \{ outline: var\(--rz-outline-width\)", theme);
    }

    private static string Css(string file) =>
        File.ReadAllText(Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "wwwroot", "css", file)).Replace("\r\n", "\n");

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
