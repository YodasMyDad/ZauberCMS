using System.Globalization;
using System.Text.Json;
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
        var root = RepositoryRoot();
        var css = File.ReadAllText(Path.Combine(root, "ZauberCMS.Components", "wwwroot", "css", "zauber-components.css"));
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "Docs", "ui-ux", "tokens", "tokens.json")));

        // The row's text, and its icon (which must beat the tree's first-icon rule, so it is named with the label)
        foreach (var selector in new[] { @"(?m)^\.zauber-tree-load-more", @"\.rzi\.zauber-tree-load-more-icon" })
        {
            var rule = Regex.Match(css, selector + @"\s*\{(?<body>[^}]*)\}");
            Assert.True(rule.Success, $"No rule for {selector}");
            var token = Regex.Match(rule.Groups["body"].Value, @"(?<![-\w])color:\s*var\(--zauber-(?<token>[\w-]+)\)");
            Assert.True(token.Success, $"{selector}'s colour is a --zauber-* token");

            foreach (var theme in new[] { "light", "dark" })
            {
                var tokens = json.RootElement.GetProperty(theme);
                var ratio = Contrast(tokens.GetProperty(token.Groups["token"].Value).GetString()!,
                    tokens.GetProperty("color-surface-alt").GetString()!);
                Assert.True(ratio >= 4.5, $"{selector} in {theme}: {ratio:0.00}:1 on the sidebar");
            }
        }
    }

    private static double Contrast(string foreground, string background)
    {
        var (a, b) = (Luminance(foreground), Luminance(background));
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static double Luminance(string hex)
    {
        var channels = Enumerable.Range(0, 3)
            .Select(i => int.Parse(hex.AsSpan(1 + i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255d)
            .Select(c => c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4))
            .ToArray();
        return 0.2126 * channels[0] + 0.7152 * channels[1] + 0.0722 * channels[2];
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
