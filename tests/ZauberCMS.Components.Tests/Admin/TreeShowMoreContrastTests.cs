using System.Text.RegularExpressions;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// ZA-684: a tree level's "Show more" row (TreeExtensions, styled in zauber-components.css) was the accent fill's
/// colour (<c>--rz-primary</c>, <c>color-accent</c>), 3.43:1 on the sidebar in the dark theme (Docs/ui-ux/contrast.md),
/// under the 4.5:1 its 14px text needs (WCAG 1.4.3). Accent-coloured text is <c>color-accent-text</c> (UI-UX guide
/// §4.1), which this checks against the sidebar's surface in both themes, from tokens.json.
/// </summary>
public class TreeShowMoreContrastTests
{
    [Fact]
    public void ZA684_the_tree_s_show_more_text_meets_AA_on_the_sidebar_in_both_themes()
    {
        using var tokens = new TokenColours();
        var css = File.ReadAllText(Path.Combine(tokens.Root, "ZauberCMS.Components", "wwwroot", "css", "zauber-components.css"));

        // The row's text, and its icon (which must beat the tree's first-icon rule, so it is named with the label)
        foreach (var selector in new[] { @"(?m)^\.zauber-tree-load-more", @"\.rzi\.zauber-tree-load-more-icon" })
        {
            var rule = Regex.Match(css, selector + @"\s*\{(?<body>[^}]*)\}");
            Assert.True(rule.Success, $"No rule for {selector}");
            var token = Regex.Match(rule.Groups["body"].Value, @"(?<![-\w])color:\s*var\(--zauber-(?<token>[\w-]+)\)");
            Assert.True(token.Success, $"{selector}'s colour is a --zauber-* token");

            foreach (var theme in TokenColours.Themes)
            {
                var ratio = tokens.Contrast(theme, token.Groups["token"].Value, "color-surface-alt");
                Assert.True(ratio >= 4.5, $"{selector} in {theme}: {ratio:0.00}:1 on the sidebar");
            }
        }
    }
}
