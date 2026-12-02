using System.Text.RegularExpressions;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// ZA-655: at 390px the media item's Update tab was blank. Its file and its fields were two columns of a Tailwind
/// <c>flex space-x-4</c> row that never wrapped, so the 22rem file box left the fields no width. Since R6.3 the item is
/// the workspace: its file and fields are the one surface's property rows (<c>EditorRow</c>, which stack a row narrower
/// than 700px, RV-19), and the file's tile and picture are never wider than their row.
/// </summary>
public class MediaItemNarrowLayoutTests
{
    [Fact]
    public void ZA655_the_media_item_s_file_and_fields_are_rows_that_stack_and_its_file_never_outgrows_its_row()
    {
        var dialogs = Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "Admin", "MediaSection", "Dialogs");
        var markup = File.ReadAllText(Path.Combine(dialogs, "UpdateMediaForm.razor"));
        var css = File.ReadAllText(Path.Combine(dialogs, "UpdateMediaForm.razor.css"));

        // The row that never wrapped is gone, and the side-by-side columns with it
        Assert.DoesNotContain("class=\"flex space-x-4\"", markup, StringComparison.Ordinal);
        Assert.DoesNotContain("w-[22rem]", markup, StringComparison.Ordinal);
        Assert.DoesNotContain("zauber-media-form", markup, StringComparison.Ordinal);
        Assert.True(Regex.Count(markup, "<EditorRow>") >= 3, "the file, Alt text and Requires authentication are rows");

        // The file's tile and picture are never wider than their row
        Assert.Matches(@"\.zauber-mfile-tile\s*\{[^}]*max-width: 100%;", css);
        Assert.Matches(@"\.zauber-mfile-picture\s*\{[^}]*max-width: 100%;", css);
        Assert.Matches(@"\.zauber-mfile-picture img\s*\{[^}]*max-width: 100%;", css);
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
