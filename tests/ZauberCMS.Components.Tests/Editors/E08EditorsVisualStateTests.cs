using Blazored.Modal.Services;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Radzen;
using ZauberCMS.Components.Admin.Layout;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Settings.Interfaces;
using ZauberCMS.Core.Shared.Services;
using ZauberCMS.RTE.Services;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// The ZauberCMS editor (E08, UI redesign R3.17; mock-up <c>editors/e08-a</c>): it starts in the admin's theme and
/// follows its switch, its editing area is named by the property, its frame is the one the ring and the danger edge are
/// drawn on; read-only the stored HTML as text, sanitised, links kept, with no editor.
/// </summary>
public class ZauberCMSEditorVisualStateTests
{
    private const string Body = "<p>Fenwick Hale is a small practice. We <a href=\"/journal\">rework old ones</a>.</p>";

    [Theory]
    [InlineData(AdminTheme.Light, "rte-theme-light")]
    [InlineData(AdminTheme.Dark, "rte-theme-dark")]
    public async Task Default_starts_in_the_admin_theme_named_by_the_property(string adminTheme, string editorTheme)
    {
        await using var context = NewContext();
        context.Services.GetRequiredService<ThemeService>().SetTheme(adminTheme);
        var host = EditorHost.Render<ZauberCMSEditorProperty>(context, "Introduction", Body);

        var editor = host.Rendered.Find(".zauber-editor-states > .zauber-zrte .zauber-rte");
        Assert.Contains(editorTheme, editor.ClassList);
        Assert.Equal("Introduction", host.Rendered.Find(".rte-content").GetAttribute("aria-label"));
        Assert.Empty(host.Rendered.FindAll(".zauber-ro"));
    }

    [Fact]
    public async Task The_admin_switching_its_theme_switches_the_editor()
    {
        await using var context = NewContext();
        var themes = context.Services.GetRequiredService<ThemeService>();
        themes.SetTheme(AdminTheme.Light);
        var host = EditorHost.Render<ZauberCMSEditorProperty>(context, "Introduction", Body);

        await host.Rendered.InvokeAsync(() => themes.SetTheme(AdminTheme.Dark));
        host.Rendered.WaitForAssertion(() =>
            Assert.Contains("rte-theme-dark", host.Rendered.Find(".zauber-zrte .zauber-rte").ClassList));
    }

    [Fact]
    public async Task Error_the_editor_sits_in_the_states_box_its_group_marked_invalid()
    {
        await using var context = NewContext();
        var host = EditorHost.Render<ZauberCMSEditorProperty>(context, "Introduction", string.Empty, invalid: true);

        Assert.Equal("true", host.Group.GetAttribute("data-zauber-invalid"));
        Assert.NotNull(host.Group.QuerySelector(":scope > .zauber-editor-states .zauber-zrte .zauber-rte"));
        Assert.Equal(host.MessageId, host.Group.GetAttribute("aria-describedby"));
    }

    [Fact]
    public async Task Read_only_is_the_stored_html_as_text_sanitised_with_no_editor()
    {
        await using var context = NewContext();
        var host = EditorHost.Render<ZauberCMSEditorProperty>(context, "Introduction",
            Body + "<a href=\"javascript:alert(1)\">x</a><script>alert(2)</script>", readOnly: true);

        var text = host.Rendered.Find(".zauber-editor-states > .zauber-ro.rte");
        Assert.Equal("/journal", text.QuerySelector("a")!.GetAttribute("href"));
        Assert.DoesNotContain("javascript:", text.InnerHtml, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<script", text.InnerHtml, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(host.Rendered.FindAll(".zauber-rte, .rte-toolbar, [contenteditable]"));
    }

    private static AdminTestContext NewContext()
    {
        var context = new AdminTestContext();
        context.Services.AddZauberRte();
        context.Services.AddSingleton<IRichTextEmbedService, DefaultRichTextEmbedService>();
        context.Services.AddSingleton(Fake<IModalService>.Create((method, _) =>
            throw new InvalidOperationException($"{method.Name} was not expected")));
        return context;
    }
}

/// <summary>
/// TinyMCE (E08, UI redesign R3.17; mock-up <c>editors/e08-a</c>): its skin and content styles from the admin's theme,
/// in the frame the ring and the danger edge are drawn on; read-only the stored HTML as text, sanitised, with no editor
/// (TinyMCE's readonly mode kept a greyed toolbar).
/// </summary>
public class TinyMceVisualStateTests
{
    [Theory]
    [InlineData(AdminTheme.Light, "oxide", "default")]
    [InlineData(AdminTheme.Dark, "oxide-dark", "dark")]
    public void Default_skin_and_content_styles_follow_the_admin_theme(string adminTheme, string skin, string contentCss)
    {
        using var context = NewContext();
        context.Services.GetRequiredService<ThemeService>().SetTheme(adminTheme);
        var host = EditorHost.Render<TinyMceProperty>(context, "Project description", "<p>The Navarino Road house.</p>");

        var editor = host.Rendered.FindComponent<TinyMCE.Blazor.Editor>();
        Assert.Equal(skin, editor.Instance.Conf["skin"]);
        Assert.Equal(contentCss, editor.Instance.Conf["content_css"]);
        Assert.NotNull(host.Group.QuerySelector(":scope > .zauber-editor-states > .zauber-tinymce"));
    }

    [Fact]
    public void Read_only_is_the_stored_html_as_text_sanitised_with_no_editor()
    {
        using var context = NewContext();
        var host = EditorHost.Render<TinyMceProperty>(context, "Project description",
            "<p>Wood-fibre insulation.</p><img src=x onerror=\"alert(1)\">", readOnly: true);

        var text = host.Rendered.Find(".zauber-editor-states > .zauber-ro.rte");
        Assert.Equal("Wood-fibre insulation.", text.QuerySelector("p")!.TextContent);
        Assert.DoesNotContain("onerror", text.InnerHtml, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(host.Rendered.FindComponents<TinyMCE.Blazor.Editor>());
    }

    private static AdminTestContext NewContext()
    {
        var context = new AdminTestContext();
        context.Services.AddSingleton(Fake<IApiKeyService>.Create((method, _) => method.Name switch
        {
            nameof(IApiKeyService.GetPickedApiKeyAsync) => Task.FromResult<string?>(null),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));
        context.Services.AddSingleton(Fake<IModalService>.Create((method, _) =>
            throw new InvalidOperationException($"{method.Name} was not expected")));
        return context;
    }
}

/// <summary>
/// The code editor (E08, UI redesign R3.17; mock-up <c>editors/e08-a</c>): Monaco in vs, vs-dark while the admin is
/// dark, in the frame the ring and the danger edge are drawn on; read-only the code as monospace text with its lines,
/// with no editor (Monaco's readOnly option before).
/// </summary>
public class CodeEditorVisualStateTests
{
    private const string Code = "<div class=\"booking\">\n  <iframe src=\"https://example.com/book\"></iframe>\n</div>";

    [Theory]
    [InlineData(AdminTheme.Light, "vs")]
    [InlineData(AdminTheme.Dark, "vs-dark")]
    public void Default_monaco_theme_follows_the_admin_theme(string adminTheme, string monacoTheme)
    {
        using var context = new AdminTestContext();
        context.Services.GetRequiredService<ThemeService>().SetTheme(adminTheme);
        var host = EditorHost.Render<CodeEditorProperty>(context, "Embed code", Code);

        var monaco = host.Rendered.FindComponent<BlazorMonaco.Editor.StandaloneCodeEditor>();
        var options = monaco.Instance.ConstructionOptions(monaco.Instance);
        Assert.Equal(monacoTheme, options.Theme);
        Assert.Equal("Embed code", options.AriaLabel);
        Assert.False(options.ReadOnly ?? false);
        Assert.NotNull(host.Group.QuerySelector(":scope > .zauber-editor-states > .zauber-code-editor"));
    }

    // ZA-1013: once Monaco is there the editor's script defines our theme for the admin's mode (Monaco's own, with the
    // tokens it drew under 4.5:1 in a design token's colour) and follows the admin's switch; the editor is made in it
    [Theory]
    [InlineData(AdminTheme.Light, "zauber-vs")]
    [InlineData(AdminTheme.Dark, "zauber-vs-dark")]
    public void ZA1013_monaco_is_made_in_our_theme_once_the_script_has_defined_it(string adminTheme, string zauberTheme)
    {
        using var context = new AdminTestContext();
        context.Services.GetRequiredService<ThemeService>().SetTheme(adminTheme);
        var script = context.JSInterop.SetupModule("./_content/ZauberCMS.Components/Editors/CodeEditorProperty.razor.js");
        script.Setup<bool>("whenMonaco", _ => true).SetResult(true);
        script.Setup<string>("zauberTheme").SetResult(zauberTheme);
        var follow = script.SetupVoid("followAdminTheme");
        follow.SetVoidResult();

        var host = EditorHost.Render<CodeEditorProperty>(context, "Embed code", Code);

        var monaco = host.Rendered.FindComponent<BlazorMonaco.Editor.StandaloneCodeEditor>();
        Assert.Equal(zauberTheme, monaco.Instance.ConstructionOptions(monaco.Instance).Theme);
        Assert.Single(follow.Invocations);
    }

    [Fact]
    public void Error_the_editor_sits_in_the_states_box_its_group_marked_invalid()
    {
        using var context = new AdminTestContext();
        var host = EditorHost.Render<CodeEditorProperty>(context, "Embed code", string.Empty, invalid: true);

        Assert.Equal("true", host.Group.GetAttribute("data-zauber-invalid"));
        Assert.NotNull(host.Group.QuerySelector(":scope > .zauber-editor-states > .zauber-code-editor"));
    }

    [Fact]
    public void Read_only_is_the_code_as_monospace_text_with_its_lines()
    {
        using var context = new AdminTestContext();
        var host = EditorHost.Render<CodeEditorProperty>(context, "Embed code", Code, readOnly: true);

        var text = host.Rendered.Find(".zauber-editor-states > pre.zauber-ro.code");
        Assert.Equal(Code, text.TextContent);
        Assert.Empty(host.Rendered.FindComponents<BlazorMonaco.Editor.StandaloneCodeEditor>());
    }
}
