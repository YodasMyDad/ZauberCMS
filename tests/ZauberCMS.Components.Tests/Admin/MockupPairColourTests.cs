using System.Text.RegularExpressions;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// The colour defects the after-P2 screenshots showed against the approved mock-ups (ZA-745, ZA-746), read from the
/// stylesheets and tokens.json: the rule names the token, and the token meets its contrast in both themes. The browser
/// checks are the E2E tests of the same names (SidePanelTests, ThemeTests).
/// </summary>
public class MockupPairColourTests
{
    /// <summary>
    /// ZA-745: the side panel's close is drawn as Back is, a tertiary icon button (<c>shell/a08-b</c>, <c>s05-c</c>):
    /// its icon color-text-secondary, at 3:1 or more on the panel's surface and on its hover fill (an icon button's
    /// boundary, WCAG 1.4.11). It was color-text, and color-text-title under the pointer.
    /// </summary>
    [Fact]
    public void ZA745_the_panel_s_close_is_text_secondary_at_3_to_1_on_its_surface_and_its_hover_fill()
    {
        using var tokens = new TokenColours();
        var css = File.ReadAllText(Path.Combine(tokens.Root, "ZauberCMS.Components", "Modal", "BlazoredModalInstance.razor.css"));
        var rest = Rule(css, @"\.side-panel \.bm-close");
        var hover = Rule(css, @"\.side-panel \.bm-close:hover");
        Assert.Contains("color: var(--zauber-color-text-secondary);", rest, StringComparison.Ordinal);
        Assert.Contains("background-color: var(--zauber-color-surface-hover);", hover, StringComparison.Ordinal);
        Assert.DoesNotContain("color: var(--zauber-color-text-title)", hover, StringComparison.Ordinal);

        foreach (var theme in TokenColours.Themes)
        {
            foreach (var background in new[] { "color-surface", "color-surface-hover" })
            {
                var ratio = tokens.Contrast(theme, "color-text-secondary", background);
                Assert.True(ratio >= 3, $"The close on {background} in {theme}: {ratio:0.00}:1");
            }
        }
    }

    /// <summary>
    /// ZA-746: an outlined button's edge is color-border-control (guide §4.1, §9: a control boundary, 3:1 or more), by a
    /// rule as specific as Radzen's <c>.rz-button.rz-variant-outlined.rz-base.rz-shade-default</c>
    /// (<c>standard-base.css</c>), which loads first; the three-class rule lost to it, and the edge was
    /// <c>--rz-base-200</c> (the divider) in light and <c>--rz-base-600</c> in dark. Under the pointer it is
    /// color-border-control-hover on color-surface-hover.
    /// </summary>
    [Fact]
    public void ZA746_the_outlined_edge_outranks_radzen_s_shade_rule_and_meets_3_to_1()
    {
        using var tokens = new TokenColours();
        var theme = File.ReadAllText(Path.Combine(tokens.Root, "ZauberCMS.Components", "wwwroot", "css", "zauber-theme.css"));
        Assert.Contains("box-shadow: inset 0 0 0 var(--rz-border-width) var(--zauber-color-border-control);",
            Rule(theme, @"\.rz-button\.rz-variant-outlined\.rz-base\.rz-shade-default"), StringComparison.Ordinal);

        foreach (var mode in TokenColours.Themes)
        {
            var rest = tokens.Contrast(mode, "color-border-control", "color-surface");
            var hover = tokens.Contrast(mode, "color-border-control-hover", "color-surface-hover");
            Assert.True(rest >= 3, $"The outlined edge in {mode}: {rest:0.00}:1");
            Assert.True(hover >= 3, $"The outlined edge under the pointer in {mode}: {hover:0.00}:1");
        }
    }

    /// <summary>
    /// ZA-749: a secondary (outlined Base) button's text is color-text, as the mock-ups draw it, set by the four-class
    /// rule that outranks Radzen's <c>.rz-variant-outlined.rz-base.rz-shade-default</c>; the three-class rule's
    /// color-text-title never applied, so it says nothing about the text.
    /// </summary>
    [Fact]
    public void ZA749_the_outlined_text_is_set_where_it_outranks_radzen_s_rule()
    {
        using var tokens = new TokenColours();
        var theme = File.ReadAllText(Path.Combine(tokens.Root, "ZauberCMS.Components", "wwwroot", "css", "zauber-theme.css"));
        Assert.Contains("color: var(--zauber-color-text);",
            Rule(theme, @"\.rz-button\.rz-variant-outlined\.rz-base\.rz-shade-default"), StringComparison.Ordinal);
        Assert.DoesNotMatch(@"(?<![-\w])color:", Rule(theme, @"\.rz-button\.rz-variant-outlined\.rz-base"));
        foreach (var mode in TokenColours.Themes)
        {
            var ratio = tokens.Contrast(mode, "color-text", "color-surface");
            Assert.True(ratio >= 4.5, $"The outlined text in {mode}: {ratio:0.00}:1");
        }
    }

    /// <summary>
    /// ZA-748: Radzen's confirm draws its Cancel as Base + Filled in <c>--rz-base</c> / <c>--rz-on-base</c>, which are
    /// not tokens; it is drawn as a secondary button (guide §6.6), its edge 3:1 on the dialog's raised surface, and both
    /// buttons are 44px targets at 768px and below (guide §10).
    /// </summary>
    [Fact]
    public void ZA748_a_confirm_s_cancel_is_a_secondary_button_and_its_buttons_are_touch_targets()
    {
        using var tokens = new TokenColours();
        var theme = File.ReadAllText(Path.Combine(tokens.Root, "ZauberCMS.Components", "wwwroot", "css", "zauber-theme.css"));
        var cancel = Rule(theme, @"\.rz-dialog-confirm-buttons \.rz-button\.rz-base\.rz-shade-default");
        Assert.Contains("background-color: var(--zauber-color-surface);", cancel, StringComparison.Ordinal);
        Assert.Contains("color: var(--zauber-color-text);", cancel, StringComparison.Ordinal);
        Assert.Contains("var(--zauber-color-border-control);", cancel, StringComparison.Ordinal);
        Assert.Matches(@"@media \(max-width: 768px\) \{\s*\.rz-dialog-confirm-buttons \.rz-button \{ min-height: var\(--zauber-size-touch-target\); \}",
            theme);
        foreach (var mode in TokenColours.Themes)
        {
            var edge = tokens.Contrast(mode, "color-border-control", "color-surface-raised");
            Assert.True(edge >= 3, $"The confirm's Cancel edge in {mode}: {edge:0.00}:1");
        }
    }

    // The declarations of the rule whose whole selector is the one given
    private static string Rule(string css, string selector)
    {
        var match = Regex.Match(css, $@"(?m)^{selector}\s*\{{(?<body>[^}}]*)\}}");
        Assert.True(match.Success, $"No rule for {selector}");
        return match.Groups["body"].Value;
    }
}
