using System.Text.RegularExpressions;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// The colour defects the after-P2 screenshots showed against the approved mock-ups (ZA-745), read from the
/// stylesheets and tokens.json: the rule names the token, and the token meets its contrast in both themes. The browser
/// checks are the E2E tests of the same names (SidePanelTests).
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

    // The declarations of the rule whose whole selector is the one given
    private static string Rule(string css, string selector)
    {
        var match = Regex.Match(css, $@"(?m)^{selector}\s*\{{(?<body>[^}}]*)\}}");
        Assert.True(match.Success, $"No rule for {selector}");
        return match.Groups["body"].Value;
    }
}
