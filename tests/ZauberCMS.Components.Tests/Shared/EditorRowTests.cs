using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Radzen;
using ZauberCMS.Components.Shared;
using ZauberCMS.Components.Tests.Admin;

namespace ZauberCMS.Components.Tests.Shared;

/// <summary>
/// R3.5: EditorRow is the property row of the one editor surface (UI-UX guide §6.14, §7.3; mock-ups 03, 02d): the label
/// column, then the editor, a hairline between rows; the label above the editor at 768px and below and in a row
/// narrower than 700px (RV-19); Full width puts the label above. PropertyInfo marks a required field.
/// </summary>
public class EditorRowTests
{
    private static RenderFragment Text(string text) => builder => builder.AddContent(0, text);

    private static Task<string> RenderAsync<TComponent>(Dictionary<string, object?> parameters) where TComponent : IComponent =>
        AdminRenderer.RenderAsync<TComponent>(services => services.AddRadzenComponents(), parameters);

    private static string ComponentsCss() =>
        File.ReadAllText(Path.Combine(TokenColours.RepositoryRoot(), "ZauberCMS.Components", "wwwroot", "css", "zauber-components.css"))
            .Replace("\r\n", "\n", StringComparison.Ordinal);

    // The body of each rule for exactly this selector list, inside the block that starts with `scope` (or anywhere)
    private static IEnumerable<string> Rules(string css, string selector) =>
        Regex.Matches(css, @"(?:^|[}\n])\s*" + Regex.Escape(selector) + @"\s*\{(?<body>[^}]*)\}")
            .Select(m => m.Groups["body"].Value);

    private static string Block(string css, string atRule)
    {
        var start = css.IndexOf(atRule, StringComparison.Ordinal);
        Assert.True(start >= 0, $"No {atRule} in zauber-components.css");
        var depth = 0;
        for (var i = css.IndexOf('{', start); i < css.Length; i++)
        {
            depth += css[i] switch { '{' => 1, '}' => -1, _ => 0 };
            if (depth == 0)
            {
                return css[start..(i + 1)];
            }
        }

        throw new InvalidOperationException($"{atRule} is not closed");
    }

    [Fact]
    public async Task Stacks_below_768()
    {
        var html = await RenderAsync<EditorRow>(new()
        {
            [nameof(EditorRow.LeftColumn)] = Text("LABEL"),
            [nameof(EditorRow.CentreColumn)] = Text("EDITOR")
        });

        // The row is its own container (the container query's box) round the property row: the label column, then the
        // editor, in that order (Radzen's 4/7 grid row before)
        Assert.Matches(new Regex(@"^<div class=""zauber-prop-row""><div class=""zauber-prop""><div class=""zauber-prop-label"">LABEL</div>" +
                                 @"<div class=""zauber-prop-editor"">EDITOR</div></div></div>$"), html.Trim());
        Assert.DoesNotContain("rz-row", html, StringComparison.Ordinal);

        var css = ComponentsCss();
        // Beside: the 240px label column (size-label-column) and the rest for the editor
        var row = Assert.Single(Rules(css, ".zauber-prop"));
        Assert.Contains("grid-template-columns: var(--zauber-size-label-column) minmax(0, 1fr);", row, StringComparison.Ordinal);
        Assert.Contains("container-type: inline-size;", Assert.Single(Rules(css, ".zauber-prop-row")), StringComparison.Ordinal);

        // At 768px and below (guide §4.12's breakpoint, A06), and in a row narrower than 700px (RV-19): one column, the
        // label above the editor
        foreach (var block in new[] { Block(css, "@media (max-width: 768px) {\n  .zauber-prop,"), Block(css, "@container (max-width: 699px)") })
        {
            Assert.Contains("grid-template-columns: minmax(0, 1fr);", Assert.Single(Rules(block, ".zauber-prop,\n  .zauber-prop.has-actions")),
                StringComparison.Ordinal);
            Assert.Contains("padding-top: 0;", Assert.Single(Rules(block, ".zauber-prop .zauber-prop-label")), StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Full_width_puts_the_label_above_and_a_row_with_no_label_gives_the_editor_the_row()
    {
        // The label stays, above (it was left out; guide §6.14: "its label above and the editor across")
        var full = await RenderAsync<EditorRow>(new()
        {
            [nameof(EditorRow.FullWidth)] = true,
            [nameof(EditorRow.LeftColumn)] = Text("LABEL"),
            [nameof(EditorRow.CentreColumn)] = Text("EDITOR")
        });
        Assert.Contains("<div class=\"zauber-prop is-full\"><div class=\"zauber-prop-label\">LABEL</div>", full, StringComparison.Ordinal);

        var bare = await RenderAsync<EditorRow>(new() { [nameof(EditorRow.CentreColumn)] = Text("EDITOR") });
        Assert.Contains("<div class=\"zauber-prop is-full\"><div class=\"zauber-prop-editor\">EDITOR</div>", bare, StringComparison.Ordinal);

        var actions = await RenderAsync<EditorRow>(new()
        {
            [nameof(EditorRow.LeftColumn)] = Text("LABEL"),
            [nameof(EditorRow.CentreColumn)] = Text("EDITOR"),
            [nameof(EditorRow.RightColumn)] = Text("ACTIONS")
        });
        Assert.Contains("<div class=\"zauber-prop has-actions\">", actions, StringComparison.Ordinal);
        Assert.Contains("<div class=\"zauber-prop-actions\">ACTIONS</div>", actions, StringComparison.Ordinal);

        var css = ComponentsCss();
        Assert.Contains("grid-template-columns: minmax(0, 1fr);", Assert.Single(Rules(css, ".zauber-prop.is-full")), StringComparison.Ordinal);
        // Rows on hairlines
        Assert.Contains("border-top: var(--rz-border-width) solid var(--zauber-color-divider);",
            Assert.Single(Rules(css, ".zauber-prop-row + .zauber-prop-row")), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_required_field_has_a_drawn_star_and_a_read_word()
    {
        var html = await RenderAsync<PropertyInfo>(new()
        {
            [nameof(PropertyInfo.Name)] = "Heading",
            [nameof(PropertyInfo.Description)] = "Shown as the page heading.",
            [nameof(PropertyInfo.Required)] = true,
            [nameof(PropertyInfo.For)] = "heading"
        });

        // The star is hidden from screen readers, which read ", required" with the name (guide §7.3)
        Assert.Matches(new Regex(@"<label for=""heading"" class=""rz-label zauber-label""[^>]*>Heading" +
                                 @"<span class=""zauber-required-mark"" aria-hidden=""true"">\*</span>" +
                                 @"<span class=""zauber-visually-hidden"">, required</span></label>"), html);
        Assert.Contains("<span class=\"zauber-help\">Shown as the page heading.</span>", html, StringComparison.Ordinal);

        var optional = await RenderAsync<PropertyInfo>(new() { [nameof(PropertyInfo.Name)] = "Intro" });
        Assert.DoesNotContain("zauber-required-mark", optional, StringComparison.Ordinal);

        // The star in the danger text colour, AA on the card in both themes
        using var tokens = new TokenColours();
        Assert.Contains("color: var(--zauber-color-danger-text);", Assert.Single(Rules(ComponentsCss(), ".zauber-required-mark")),
            StringComparison.Ordinal);
        foreach (var theme in TokenColours.Themes)
        {
            var ratio = tokens.Contrast(theme, "color-danger-text", "color-surface");
            Assert.True(ratio >= 4.5, $"the required star in {theme}: {ratio:0.00}:1");
        }
    }
}
