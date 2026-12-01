using System.Globalization;
using ZauberCMS.Components.Editors.Components;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// ZA-660: the place between two blocks moves its add button to where the pointer is. Its position was written in the
/// admin's language, so a pointer offset with a fraction became "120,5px" in French or German: not CSS, and the
/// button stayed where it was. It is written the invariant way, as the image cropper's positions are (D244).
/// </summary>
public class BlockListDropZoneTests
{
    [Fact]
    public void ZA660_the_add_button_s_position_is_written_the_invariant_way_in_any_admin_language()
    {
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");

            Assert.Equal("--zc-drop-zone-x: 120.5px", BlockListDropZone.IconPosition(120.5));
            Assert.Equal("--zc-drop-zone-x: 16px", BlockListDropZone.IconPosition(16));
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }

        // The button is placed with it, not with the number written in the markup
        var markup = File.ReadAllText(Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "Editors", "Components",
            "BlockListDropZone.razor"));
        Assert.Contains("<span class=\"drop-zone-icon\" style=\"@IconPosition(IconLeftPosition)\">", markup);
    }

    /// <summary>
    /// ZA-669: the place between two blocks is a button 12px high, under WCAG 2.5.8's 24px (axe target-size failed on
    /// the block list at 390), and guide §9 asks 44px at 768px and below.
    /// </summary>
    [Fact]
    public void ZA669_the_insert_point_is_a_24px_target_and_44px_at_768_and_below()
    {
        var css = File.ReadAllText(Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "Editors", "Components",
            "BlockListDropZone.razor.css"));
        var zone = System.Text.RegularExpressions.Regex.Match(css, @"(?m)^\.block-drop-zone\s*\{(?<body>[^}]*)\}").Groups["body"].Value;

        // 24px high, its negative margin only the rows' own margin (it covers no row)
        Assert.Contains("height: var(--zauber-space-6);", zone, StringComparison.Ordinal);
        Assert.Contains("margin: calc(var(--zauber-space-1) * -1) 0;", zone, StringComparison.Ordinal);

        // At 768px and below a touch target (44px), hovered or not
        var narrow = System.Text.RegularExpressions.Regex.Match(css,
            @"@media \(max-width: 768px\)\s*\{(?<body>(?:[^{}]*\{[^}]*\})*)\s*\}").Groups["body"].Value;
        Assert.Contains(".block-drop-zone.insert-mode:hover", narrow, StringComparison.Ordinal);
        Assert.Contains("height: var(--zauber-size-touch-target);", narrow, StringComparison.Ordinal);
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
