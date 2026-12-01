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

    [Fact]
    public void ZA726_at_768_and_below_a_side_panel_s_tree_has_44px_rows_as_the_sidebar_s()
    {
        // A picker's tree (Copy, Move, a content or media picker) is in the side panel's full-screen sheet there: its
        // rows were 32px, under the 44px target (guide §10)
        var css = Css("zauber-components.css");
        var start = css.IndexOf("/* At 768px and below: 44px rows and targets", StringComparison.Ordinal);
        Assert.True(start >= 0, "The tree's 768px block is not there");
        var block = css[start..css.IndexOf("\n}\n", start, StringComparison.Ordinal)];
        Assert.Matches(@"\.zauber-panel-body \.rz-tree \.rz-treenode-content,\s*\.zauber-panel-body \.rz-tree \.rz-treenode-content \.rz-treenode-label \{\s*min-height: var\(--zauber-size-touch-target\);", block);
        Assert.Matches(@"\.zauber-panel-body \.rz-tree \.rz-treenode-content-selected::before \{\s*inset-block:", block);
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
