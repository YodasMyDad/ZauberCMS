using System.Text.RegularExpressions;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// ZA-461: an admin grid column bound to <c>Id</c> shows something else through its template (a count of values, a
/// Delete button, the actions), so sorting or filtering it worked on the hidden Guid: the dictionary's "Values" column
/// sorted by the item's id. Every such column is neither sortable nor filterable, in every .razor file ZauberCMS ships.
/// </summary>
public class GridColumnGuardTests
{
    private static readonly string[] ShippedFolders = ["ZauberCMS.Components", "ZauberCMS.Core", "ZauberCMS", "ZauberCMS.Routing"];

    private static readonly Regex IdColumn = new(@"<RadzenDataGridColumn\b[^>]*\bProperty=""Id""[^>]*>",
        RegexOptions.Compiled | RegexOptions.Singleline);

    [Fact]
    public void A_grid_column_bound_to_the_id_is_neither_sortable_nor_filterable()
    {
        var root = RepositoryRoot();
        var columns = ShippedFolders
            .SelectMany(folder => Directory.EnumerateFiles(Path.Combine(root, folder), "*.razor", SearchOption.AllDirectories))
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") &&
                           !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .SelectMany(file => IdColumn.Matches(File.ReadAllText(file))
                .Select(m => (File: Path.GetRelativePath(root, file).Replace('\\', '/'), Tag: m.Value)))
            .ToList();

        // None today: the dictionary, languages and redirects lists left Radzen's grid in P7 (R7.2, R7.3, R7.5), so no
        // grid has such a column now; the rule stands for any grid a later change adds
        var open = columns
            .Where(c => !c.Tag.Contains("Sortable=\"false\"", StringComparison.Ordinal) ||
                        !c.Tag.Contains("Filterable=\"false\"", StringComparison.Ordinal))
            .Select(c => $"{c.File}: {c.Tag}")
            .ToList();
        Assert.True(open.Count == 0,
            "These grid columns are bound to Id but show something else: add Sortable=\"false\" Filterable=\"false\":\n" +
            string.Join("\n", open));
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
