using Radzen;
using System.Text.RegularExpressions;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Tests.Shared;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// ZA-659: the code editor set its height with a &lt;style&gt; in its markup, a rule for every Monaco editor on the
/// page, so two code editors on one page both took the height of the last one drawn. Each editor's height is now a
/// custom property on its own box, read by its scoped class.
/// </summary>
public class CodeEditorHeightTests
{
    private static Task<string> RenderAsync(int height) =>
        AdminRenderer.RenderAsync<CodeEditorProperty>(services => services.AddRadzenComponents(), new Dictionary<string, object?>
        {
            [nameof(CodeEditorProperty.Settings)] = $$"""{"Height":{{height}}}""",
            [nameof(CodeEditorProperty.Value)] = "<p>Hi</p>"
        });

    [Fact]
    public async Task ZA659_each_code_editor_keeps_its_own_height()
    {
        var low = await RenderAsync(150);
        var high = await RenderAsync(480);

        Assert.DoesNotContain("<style", low, StringComparison.OrdinalIgnoreCase);
        Assert.Matches("<div class=\"zauber-code-editor\" style=\"--zc-code-editor-height: 150px\"", low);
        Assert.Matches("<div class=\"zauber-code-editor\" style=\"--zc-code-editor-height: 480px\"", high);

        // The box's class reads the height for the Monaco editor inside it only
        var css = File.ReadAllText(Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "Editors", "CodeEditorProperty.razor.css"));
        Assert.Matches(@"\.zauber-code-editor ::deep \.monaco-editor-container\s*\{\s*height:\s*var\(--zc-code-editor-height\);", css);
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
