using Blazored.Modal.Services;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Tests.Shared;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// The Radzen rich text editor (E07, UI redesign R3.18; mock-up <c>editors/e07-a</c>): the tools the site switched on in
/// groups, the text style first; its frame the one the ring and the danger edge are drawn on; read-only the stored HTML
/// as text, sanitised, with no editor.
/// </summary>
public class RichTextEditorVisualStateTests
{
    private const string Body =
        "<p>When the owners first walked us through <a href=\"/journal\">Navarino Road</a>.</p><h3>Fabric first</h3>";

    [Fact]
    public void Default_the_text_style_first_then_the_groups_apart()
    {
        using var context = NewContext();
        var host = EditorHost.Render<RichTextEditorProperty>(context, "Body text", Body);

        var editor = host.Rendered.Find(".zauber-editor-states > .rz-html-editor.zauber-html-editor");
        var toolbar = editor.QuerySelector(".rz-html-editor-toolbar")!;
        var parts = toolbar.Children.Select(Part).Where(p => p != null).ToList();

        // The text style, font and size first (e07-a's every-tool cell), then undo and redo, then the styles
        Assert.Equal(["Text style", "Font name", "Font size", "|", "Undo", "Redo", "|", "Bold (Ctrl+B)"], parts.Take(8));
        // The tools last: link, unlink and image together, then the source view after a hairline
        Assert.Equal(["Insert link (Ctrl+K)", "Remove link", "Insert image", "|", "View source"], parts.TakeLast(5));
        // Groups apart by one hairline each, never two together
        Assert.DoesNotContain(parts.Zip(parts.Skip(1)), pair => pair is ("|", "|"));
        // The text style shows "Normal" before the cursor is in the text (e07-a), not "Format block"
        Assert.Contains("Normal", toolbar.QuerySelector(".rz-dropdown[title='Text style']")!.TextContent);
        Assert.Empty(host.Rendered.FindAll(".zauber-ro"));
    }

    [Fact]
    public void Only_the_tools_a_site_switched_on()
    {
        using var context = NewContext();
        const string settings = """
            {"AllowUndo":false,"AllowRedo":false,"AllowFontName":false,"AllowFontSize":false,"AllowStrikeThrough":false,
             "AllowAlignLeft":false,"AllowAlignCenter":false,"AllowAlignRight":false,"AllowJustify":false,"AllowIndent":false,
             "AllowOutdent":false,"AllowColor":false,"AllowBackground":false,"AllowSubscript":false,"AllowSuperscript":false}
            """;
        var host = EditorHost.Render<RichTextEditorProperty>(context, "Body text", Body, settings);

        var parts = host.Rendered.Find(".rz-html-editor-toolbar").Children.Select(Part).Where(p => p != null).ToList();
        Assert.Equal(["Text style", "|", "Bold (Ctrl+B)", "Italic (Ctrl+I)", "Underline (Ctrl+U)", "|", "Bullet list",
            "Ordered list", "|", "Remove styling", "|", "Insert link (Ctrl+K)", "Remove link", "Insert image", "|", "View source"],
            parts);
    }

    [Fact]
    public void Error_the_editor_sits_in_the_states_box_its_group_marked_invalid()
    {
        using var context = NewContext();
        var host = EditorHost.Render<RichTextEditorProperty>(context, "Body text", string.Empty, invalid: true);

        // The danger edge is drawn on the editor's frame (zauber-components.css: [data-zauber-invalid] > .zauber-editor-states
        // > .zauber-html-editor), so the group draws no line of its own beside it
        Assert.Equal("true", host.Group.GetAttribute("data-zauber-invalid"));
        Assert.NotNull(host.Group.QuerySelector(":scope > .zauber-editor-states > .rz-html-editor.zauber-html-editor"));
        Assert.Equal(host.MessageId, host.Group.GetAttribute("aria-describedby"));
        Assert.EndsWith("Body text is required", host.Rendered.Find(".zauber-field-message").TextContent.Trim());
    }

    [Fact]
    public void Read_only_is_the_stored_html_as_text_sanitised_with_no_editor()
    {
        using var context = NewContext();
        var host = EditorHost.Render<RichTextEditorProperty>(context, "Body text",
            Body + "<img src=x onerror=\"alert(1)\"><script>alert(2)</script>", readOnly: true);

        var text = host.Rendered.Find(".zauber-editor-states > .zauber-ro.rte");
        Assert.Equal("/journal", text.QuerySelector("a")!.GetAttribute("href"));
        Assert.Equal("Fabric first", text.QuerySelector("h3")!.TextContent);
        Assert.DoesNotContain("onerror", text.InnerHtml, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<script", text.InnerHtml, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(host.Rendered.FindAll(".rz-html-editor, [contenteditable]"));
    }

    // A tool by its title, a hairline as "|"; Radzen's colour tools are in a titled wrapper
    private static string? Part(AngleSharp.Dom.IElement element) =>
        element.ClassList.Contains("rz-toolbar-separator") ? "|" : element.GetAttribute("title");

    private static AdminTestContext NewContext()
    {
        var context = new AdminTestContext();
        context.Services.AddSingleton(Fake<IModalService>.Create((method, _) =>
            throw new InvalidOperationException($"{method.Name} was not expected")));
        return context;
    }
}
