using System.Text.RegularExpressions;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// The place before a block (UI redesign R4.2; guide §8.3, §8.4; mock-ups blocklist/bl-01, bl-08): a button the width
/// of the list with "Add here" in the middle of an accent line, and while a block is dragged the dashed slot where it
/// would land. Its layout is CSS, so its rules are read; the browser checks come with the E2E tests.
/// </summary>
public class BlockListDropZoneTests
{
    /// <summary>
    /// ZA-660: the add button followed the pointer, its position written in the markup in the admin's language ("120,5px"
    /// in French was not CSS). R4.2 draws the "Add here" pill in the middle of the line (bl-00b "Hover", bl-01), so the
    /// position is gone with the inline style that carried it.
    /// </summary>
    [Fact]
    public void ZA660_the_add_button_sits_in_the_middle_with_no_position_in_the_markup()
    {
        var markup = File.ReadAllText(Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "Editors", "Components",
            "BlockListDropZone.razor"));
        Assert.DoesNotContain("style=", markup, StringComparison.Ordinal);

        var css = Css();
        var pill = Rule(css, ".block-drop-zone-pill");
        Assert.Contains("left: 50%;", pill, StringComparison.Ordinal);
        Assert.Contains("transform: translateX(-50%);", pill, StringComparison.Ordinal);
    }

    /// <summary>
    /// ZA-669: the place between two blocks is a button 12px high, under WCAG 2.5.8's 24px (axe target-size failed on
    /// the block list at 390), and guide §9 asks 44px at 768px and below. The rows are 8px apart and padded 8px inside,
    /// so a 24px button with 8px negative margins covers the gap and the rows' padding, never a row's control.
    /// </summary>
    [Fact]
    public void ZA669_the_insert_point_is_a_24px_target_and_44px_at_768_and_below()
    {
        var css = Css();
        var zone = Rule(css, ".block-drop-zone");

        Assert.Contains("height: var(--zauber-space-6);", zone, StringComparison.Ordinal);
        Assert.Contains("margin: calc(var(--zauber-space-2) * -1) 0;", zone, StringComparison.Ordinal);
        var row = File.ReadAllText(Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "Editors", "Components",
            "BlockListItem.razor.css"));
        Assert.Contains("padding: var(--zauber-space-2) var(--zauber-space-2) var(--zauber-space-2) var(--zauber-space-1);",
            Rule(row, ".block-list-item-row"), StringComparison.Ordinal);

        // At 768px and below a touch target (44px), hovered or not, with the pill always shown on touch
        var narrow = Regex.Match(css, @"@media \(max-width: 768px\)\s*\{(?<body>(?:[^{}]*\{[^}]*\})*)\s*\}").Groups["body"].Value;
        Assert.Contains("height: var(--zauber-size-touch-target);", narrow, StringComparison.Ordinal);
        Assert.Matches(@"@media \(hover: none\)\s*\{\s*\.block-drop-zone\.insert-mode \.block-drop-zone-pill\s*\{\s*opacity: 1;", css);
    }

    /// <summary>
    /// ZA-752: hovered or focused, the insert point grew to 32px with 8px negative margins for its 32px add button, over
    /// the top of the next row's Move up. It keeps its 24px when hovered or focused, and the pill is the zone's height.
    /// </summary>
    [Fact]
    public void ZA752_the_hovered_insert_point_stays_between_the_rows()
    {
        var css = Css();
        var wide = css[..css.IndexOf("@media (max-width: 768px)", StringComparison.Ordinal)];

        // No rule outside the narrow block gives the zone another height or margin when hovered or focused
        foreach (Match rule in Regex.Matches(wide, @"(?<selector>[^{}]*)\{(?<body>[^}]*)\}"))
        {
            var selector = rule.Groups["selector"].Value;
            if (selector.Contains(".block-drop-zone.insert-mode:", StringComparison.Ordinal) &&
                !selector.Contains(".block-drop-zone-", StringComparison.Ordinal))
            {
                Assert.DoesNotContain("height", rule.Groups["body"].Value, StringComparison.Ordinal);
                Assert.DoesNotContain("margin", rule.Groups["body"].Value, StringComparison.Ordinal);
            }
        }

        Assert.Contains("height: var(--zauber-space-6);", Rule(css, ".block-drop-zone-pill"), StringComparison.Ordinal);
    }

    /// <summary>R4.2: the drop slot is the dashed 56px card bl-08 draws (L-8: the drawing wins over guide §8.4's 2px
    /// line), in the accent on its tint.</summary>
    [Fact]
    public void The_drop_slot_is_a_dashed_56px_card()
    {
        var slot = Rule(Css(), ".block-drop-slot");
        Assert.Contains("height: calc(var(--zauber-space-9) + var(--zauber-space-2));", slot, StringComparison.Ordinal);
        Assert.Contains("dashed var(--zauber-color-accent)", slot, StringComparison.Ordinal);
        Assert.Contains("background-color: var(--zauber-color-accent-tint);", slot, StringComparison.Ordinal);
    }

    private static string Css() =>
        File.ReadAllText(Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "Editors", "Components",
            "BlockListDropZone.razor.css")).Replace("\r\n", "\n", StringComparison.Ordinal);

    private static string Rule(string css, string selector) =>
        Regex.Match(css, $@"(?m)^{Regex.Escape(selector)}\s*\{{(?<body>[^}}]*)\}}").Groups["body"].Value;

    internal static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "ZauberCMS.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("ZauberCMS.sln not found above the test output.");
    }
}
