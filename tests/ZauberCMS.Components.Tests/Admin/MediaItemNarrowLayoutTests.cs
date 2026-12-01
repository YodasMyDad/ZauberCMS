using System.Text.RegularExpressions;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// ZA-655: at 390px the media item's Update tab was blank. Its file and its fields were two columns of a Tailwind
/// <c>flex space-x-4</c> row that never wrapped, so the 22rem file box left the fields no width. The columns now
/// stack at the guide's one breakpoint (§4.12, <c>max-width: 768px</c>) and the file box never outgrows the panel.
/// </summary>
public class MediaItemNarrowLayoutTests
{
    [Fact]
    public void ZA655_the_media_item_s_file_and_fields_stack_at_768px_and_below()
    {
        var dialogs = Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "Admin", "MediaSection", "Dialogs");
        var markup = File.ReadAllText(Path.Combine(dialogs, "UpdateMediaForm.razor"));
        var css = File.ReadAllText(Path.Combine(dialogs, "UpdateMediaForm.razor.css"));

        // The row that never wrapped is gone; the two columns are the form's own classes
        Assert.DoesNotContain("class=\"flex space-x-4\"", markup, StringComparison.Ordinal);
        Assert.DoesNotContain("w-[22rem]", markup, StringComparison.Ordinal);
        Assert.Contains("<div class=\"zauber-media-form\">", markup, StringComparison.Ordinal);
        Assert.Contains("<div class=\"zauber-media-fields\">", markup, StringComparison.Ordinal);

        // Side by side above the breakpoint, the fields taking what is left
        Assert.Matches(@"\.zauber-media-form\s*\{[^}]*display: flex;", css);
        Assert.Matches(@"\.zauber-media-fields\s*\{[^}]*min-width: 0;", css);
        // The file's box is never wider than the panel
        Assert.Matches(@"\.zauber-media-file\s*\{[^}]*max-width: 100%;", css);

        // Stacked at 768px and below
        var narrow = Regex.Match(css, @"@media \(max-width: 768px\)\s*\{(?<body>(?:[^{}]*\{[^}]*\})*)\s*\}");
        Assert.True(narrow.Success, "No max-width: 768px block");
        Assert.Matches(@"\.zauber-media-form\s*\{[^}]*flex-direction: column;", narrow.Groups["body"].Value);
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
