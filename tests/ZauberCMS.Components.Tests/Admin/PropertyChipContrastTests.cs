using System.Text.RegularExpressions;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// ZA-653: the editor chip in the type editor's property row (Admin/Shared/PropertyEditor.razor) failed axe's
/// colour contrast in the dark theme: Radzen's base-200 fill (the divider's 10% white) under its on-base text. Its
/// colours are now token pairs measured AA in both themes in Docs/ui-ux/contrast.md.
/// </summary>
public class PropertyChipContrastTests
{
    [Fact]
    public void ZA653_the_editor_chip_uses_token_pairs_measured_AA_in_both_themes()
    {
        var root = RepositoryRoot();
        var shared = Path.Combine(root, "ZauberCMS.Components", "Admin", "Shared");
        var markup = File.ReadAllText(Path.Combine(shared, "PropertyEditor.razor"));
        var css = File.ReadAllText(Path.Combine(shared, "PropertyEditor.razor.css"));

        // The Radzen utility fill is gone from the chip, and so is the on-base text
        var chip = Regex.Match(markup, "<RadzenCard [^>]*zauber-property-card[^>]*>").Value;
        Assert.NotEmpty(chip);
        Assert.DoesNotContain("rz-background-color", chip, StringComparison.Ordinal);
        Assert.DoesNotContain("--rz-on-base", css, StringComparison.Ordinal);

        // The chip on the sidebar's surface, its name in the body text and its alias in the secondary text
        var card = Rule(css, @"::deep \.zauber-property-card");
        Assert.Contains("background-color: var(--zauber-color-surface-alt)", card, StringComparison.Ordinal);
        Assert.Contains("color: var(--zauber-color-text)", card, StringComparison.Ordinal);
        Assert.Contains("color: var(--zauber-color-text)", Rule(css, @"\.zauber-property-card \.zauber-label"), StringComparison.Ordinal);
        Assert.Contains("color: var(--zauber-color-text-secondary)", Rule(css, @"\.zauber-property-card \.zauber-meta"), StringComparison.Ordinal);

        // Both pairs are measured and pass in the light and the dark theme
        var contrast = File.ReadAllText(Path.Combine(root, "Docs", "ui-ux", "contrast.md"));
        foreach (var text in new[] { "color-text", "color-text-secondary" })
        {
            var passes = Regex.Matches(contrast,
                $@"\| `{Regex.Escape(text)}` #[0-9A-Fa-f]{{6}} \| `color-surface-alt` #[0-9A-Fa-f]{{6}} \| 1\.4\.3 text \| 4\.5:1 \| \*\*[0-9.]+:1\*\* \| Pass \|");
            Assert.Equal(2, passes.Count);
        }
    }

    private static string Rule(string css, string selector)
    {
        var match = Regex.Match(css, selector + @"\s*\{(?<body>[^}]*)\}");
        Assert.True(match.Success, $"No rule for {selector}");
        return match.Groups["body"].Value;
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
