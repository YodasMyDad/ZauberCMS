using System.Text.RegularExpressions;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// R3.4 (RV-102): the content workspace's status badges are a tint and the word (guide §6.11): Published and
/// "Published, with changes" through Radzen's lighter shades (the theme maps them to the tints), Not published in the
/// neutral badge, each AA in both themes; the workspace's page has no inset of its own (the canvas scrolls).
/// </summary>
public class ContentWorkspaceStatusTests
{
    private static string Css(TokenColours tokens) =>
        File.ReadAllText(Path.Combine(tokens.Root, "ZauberCMS.Components", "wwwroot", "css", "zauber-components.css"))
            .Replace("\r\n", "\n", StringComparison.Ordinal);

    private static string Rule(string css, string selector)
    {
        var match = Regex.Match(css, @"(?m)^" + Regex.Escape(selector) + @"\s*\{(?<body>[^}]*)\}");
        Assert.True(match.Success, $"No rule for {selector}");
        return match.Groups["body"].Value;
    }

    [Fact]
    public void The_status_badges_are_AA_in_both_themes()
    {
        using var tokens = new TokenColours();
        var neutral = Rule(Css(tokens), ".rz-badge.zauber-badge-neutral");
        Assert.Contains("background-color: var(--zauber-color-surface-hover);", neutral, StringComparison.Ordinal);
        Assert.Contains("color: var(--zauber-color-text-secondary);", neutral, StringComparison.Ordinal);

        Assert.Equal("color-positive-tint", TokenColours.TokenOf(tokens.Radzen("--rz-success-lighter")));
        Assert.Equal("color-on-positive-tint", TokenColours.TokenOf(tokens.Radzen("--rz-on-success-lighter")));
        Assert.Equal("color-warning-tint", TokenColours.TokenOf(tokens.Radzen("--rz-warning-lighter")));
        Assert.Equal("color-on-warning-tint", TokenColours.TokenOf(tokens.Radzen("--rz-on-warning-lighter")));
        foreach (var theme in TokenColours.Themes)
        {
            foreach (var (text, fill) in new[]
                     {
                         ("color-text-secondary", "color-surface-hover"), ("color-on-positive-tint", "color-positive-tint"),
                         ("color-on-warning-tint", "color-warning-tint"), ("color-text-secondary", "color-surface")
                     })
            {
                var ratio = tokens.Contrast(theme, text, fill);
                Assert.True(ratio >= 4.5, $"{text} on {fill} in {theme}: {ratio:0.00}:1");
            }
        }
    }

    [Fact]
    public void A_workspace_fills_the_body_and_its_canvas_scrolls()
    {
        using var tokens = new TokenColours();
        var css = Css(tokens);
        var body = Rule(css, ".rz-body.zauber-body:has(.zauber-ws)");
        Assert.Contains("padding: 0;", body, StringComparison.Ordinal);
        Assert.Contains("overflow: hidden;", body, StringComparison.Ordinal);
        var canvas = Rule(css, ".zauber-ws-scroll");
        Assert.Contains("overflow: auto;", canvas, StringComparison.Ordinal);
        Assert.Contains("max-width: var(--zauber-size-content-max);", Rule(css, ".zauber-ws-inner"), StringComparison.Ordinal);
        Assert.Contains("min-height: var(--zauber-size-workspace-header);", Rule(css, ".zauber-ws-row"), StringComparison.Ordinal);
    }
}
