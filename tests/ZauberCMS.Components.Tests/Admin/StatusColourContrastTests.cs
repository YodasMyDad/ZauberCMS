using System.Text.RegularExpressions;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// Status colours in the admin (toasts, badges, links, the icon chooser's edge) meet WCAG AA in both themes, read from
/// tokens.json and the CSS and markup that use them (UI-UX guide §6.7 toasts, §6.11 badges, §9 contrast).
/// </summary>
public class StatusColourContrastTests
{
    // ZA-706: the warning and info toasts kept Radzen's own colours (white text on the amber and on the accent fill), so
    // a warning toast was 4.24:1 in the light theme and 1.82:1 in the dark one. Every kind is a raised surface with its
    // text in the matching on-tint colour and its icon in the semantic colour (guide §6.7).
    [Theory]
    [InlineData("success")]
    [InlineData("error")]
    [InlineData("warning")]
    [InlineData("info")]
    public void ZA706_every_toast_kind_is_the_raised_surface_with_AA_text_and_a_3_to_1_icon(string kind)
    {
        using var tokens = new TokenColours();
        var background = TokenColours.TokenOf(tokens.Radzen($"--rz-notification-{kind}-background-color"));
        var text = TokenColours.TokenOf(tokens.Radzen($"--rz-notification-{kind}-color"));
        var icon = TokenColours.TokenOf(tokens.Radzen($"--rz-notification-{kind}-icon-color"));
        Assert.Equal("color-surface-raised", background);
        Assert.NotNull(text);
        Assert.NotNull(icon);

        foreach (var theme in TokenColours.Themes)
        {
            var textRatio = tokens.Contrast(theme, text, "color-surface-raised");
            var iconRatio = tokens.Contrast(theme, icon, "color-surface-raised");
            Assert.True(textRatio >= 4.5, $"{kind} toast's text in {theme}: {textRatio:0.00}:1");
            Assert.True(iconRatio >= 3, $"{kind} toast's icon in {theme}: {iconRatio:0.00}:1");
        }
    }

    // ZA-706: Radzen's filled warning badge is white on the amber (4.24:1 light, 1.82:1 dark). A badge that can be a
    // warning is a status badge, drawn as the tint with its on-tint text (Shade.Lighter, guide §6.11).
    [Fact]
    public void ZA706_a_warning_badge_is_the_warning_tint_with_its_on_tint_text()
    {
        using var tokens = new TokenColours();
        var components = Path.Combine(tokens.Root, "ZauberCMS.Components");
        var warnings = Directory.EnumerateFiles(components, "*.razor", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .SelectMany(file => Regex.Matches(File.ReadAllText(file), @"<RadzenBadge\b(?<attributes>.*?)(?:/>|</RadzenBadge>)", RegexOptions.Singleline)
                .Select(badge => (File: Path.GetRelativePath(components, file), Attributes: badge.Groups["attributes"].Value)))
            .Where(badge => badge.Attributes.Contains("BadgeStyle.Warning", StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(warnings);
        Assert.All(warnings, badge => Assert.True(badge.Attributes.Contains("Shade=\"Shade.Lighter\"", StringComparison.Ordinal),
            $"{badge.File}: a warning badge without Shade.Lighter"));

        Assert.Equal("color-warning-tint", TokenColours.TokenOf(tokens.Radzen("--rz-warning-lighter")));
        Assert.Equal("color-on-warning-tint", TokenColours.TokenOf(tokens.Radzen("--rz-on-warning-lighter")));
        foreach (var theme in TokenColours.Themes)
        {
            var ratio = tokens.Contrast(theme, "color-on-warning-tint", "color-warning-tint");
            Assert.True(ratio >= 4.5, $"warning badge in {theme}: {ratio:0.00}:1");
        }
    }

    // ZA-707: a block's "Unpublished" badge was the warning darkened under white text, 3.2:1 in the dark theme
    [Fact]
    public void ZA707_a_block_s_unpublished_badge_is_a_status_badge_with_AA_text()
    {
        using var tokens = new TokenColours();
        var css = File.ReadAllText(Path.Combine(tokens.Root, "ZauberCMS.Components", "Editors", "Components", "BlockListItem.razor.css"));
        var rule = Regex.Match(css, @"(?m)^\.block-list-item-unpublished\s*\{(?<body>[^}]*)\}");
        Assert.True(rule.Success, "No rule for .block-list-item-unpublished");

        var background = TokenColours.TokenOf(Declaration(rule.Groups["body"].Value, "background-color"));
        var text = TokenColours.TokenOf(Declaration(rule.Groups["body"].Value, "color"));
        Assert.Equal(("color-warning-tint", "color-on-warning-tint"), (background, text));
        foreach (var theme in TokenColours.Themes)
        {
            var ratio = tokens.Contrast(theme, "color-on-warning-tint", "color-warning-tint");
            Assert.True(ratio >= 4.5, $"Unpublished badge in {theme}: {ratio:0.00}:1");
        }
    }

    // ZA-708: the redirect panel's regex101 link was the accent fill (rz-color-primary), 3.43:1 in the dark theme. It is
    // Radzen's link (rz-link), the link colour (color-accent-text), on the panel's canvas and on a card.
    [Fact]
    public void ZA708_the_redirect_panel_s_link_is_the_link_colour_with_AA_on_the_panel()
    {
        using var tokens = new TokenColours();
        var source = File.ReadAllText(Path.Combine(tokens.Root, "ZauberCMS.Components", "Seo", "Dialogs", "AddEditRedirect.razor"));
        var link = Regex.Match(source, "<a [^>]*regex101[^>]*>").Value;
        Assert.Contains("class=\"rz-link\"", link, StringComparison.Ordinal);

        var colour = TokenColours.TokenOf(tokens.Radzen("--rz-link-color"));
        Assert.Equal("color-accent-text", colour);
        foreach (var theme in TokenColours.Themes)
        {
            foreach (var surface in new[] { "color-canvas", "color-surface" })
            {
                var ratio = tokens.Contrast(theme, "color-accent-text", surface);
                Assert.True(ratio >= 4.5, $"link on {surface} in {theme}: {ratio:0.00}:1");
            }
        }
    }

    // ZA-709: the note's icon chooser had its own frame in Radzen's base-300 grey, 1.43:1 (a control's boundary needs
    // 3:1, WCAG 1.4.11). It is the one icon chooser, as a type's and a role's.
    [Fact]
    public void ZA709_the_note_s_icon_chooser_is_the_one_icon_chooser_with_a_3_to_1_edge()
    {
        using var tokens = new TokenColours();
        var settings = Path.Combine(tokens.Root, "ZauberCMS.Components", "Editors", "Settings", "EditorNotePropertySettings.razor");
        var button = Regex.Match(File.ReadAllText(settings), "<button [^>]*@onclick=\"@\\(SelectIcon\\)\"[^>]*>").Value;
        Assert.Contains("zauber-type-icon zauber-icon-chooser", button, StringComparison.Ordinal);
        // Its own scoped CSS (removed in ZA-1299, its one rule was dead) never draws an edge of its own
        Assert.False(File.Exists(settings + ".css") && File.ReadAllText(settings + ".css").Contains("border", StringComparison.Ordinal));

        var css = File.ReadAllText(Path.Combine(tokens.Root, "ZauberCMS.Components", "wwwroot", "css", "zauber-components.css"));
        var rule = Regex.Match(css, @"(?m)^\.zauber-icon-chooser\s*\{(?<body>[^}]*)\}");
        Assert.True(rule.Success, "No rule for .zauber-icon-chooser");
        var edge = Regex.Match(rule.Groups["body"].Value, @"border:[^;]*var\(--zauber-(?<token>color-[\w-]+)\)");
        Assert.True(edge.Success, ".zauber-icon-chooser's border is a colour token");
        foreach (var theme in TokenColours.Themes)
        {
            foreach (var surface in new[] { "color-canvas", "color-surface" })
            {
                var ratio = tokens.Contrast(theme, edge.Groups["token"].Value, surface);
                Assert.True(ratio >= 3, $"icon chooser's edge on {surface} in {theme}: {ratio:0.00}:1");
            }
        }
    }

    private static string? Declaration(string body, string property)
    {
        var match = Regex.Match(body, $@"(?<![-\w]){Regex.Escape(property)}:\s*(?<value>[^;]+);");
        return match.Success ? match.Groups["value"].Value.Trim() : null;
    }
}
