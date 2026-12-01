using System.Globalization;
using System.Text.RegularExpressions;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// Layout regressions the UI redesign's P1 re-snap found against the "before" set (Docs/ui-ux/UI-UX-GUIDE.md §14.3).
/// Each reads the rule that fixes it; the browser check is the snapshot suite (tests/ZauberCMS.Admin.E2E).
/// </summary>
public class ResnapRegressionTests
{
    private static readonly string Components = Path.Combine(RepositoryRoot(), "ZauberCMS.Components");

    /// <summary>
    /// ZA-693: the token map sets Radzen's --rz-layout-body-padding to 0 (guide §4.10) for P3's workspace, which gives
    /// the page its own inset; until then every page sat flush against the header, the sidebar and the window's edge,
    /// and a tab's first field sat on the tab bar's underline.
    /// </summary>
    [Fact]
    public void ZA693_a_page_keeps_its_inset_and_a_tab_s_content_its_step_under_the_tabs()
    {
        var layout = File.ReadAllText(Path.Combine(Components, "Admin", "Layout", "SectionLayout.razor"));
        Assert.Contains("<RadzenBody class=\"zauber-body\">", layout, StringComparison.Ordinal);

        var components = Css("zauber-components.css");
        Assert.Matches(@"\.rz-body\.zauber-body\s*\{\s*padding: var\(--zauber-space-4\);", components);

        var theme = Css("zauber-theme.css");
        Assert.Matches(@"\.rz-tabview-panels \{[^}]*padding: var\(--zauber-space-4\) 0 0;", theme);
    }

    /// <summary>
    /// ZA-694: at 390 the header's two groups both shrank (zauber-row's min-width: 0), so the appearance toggle and the
    /// account menu were squeezed off the window's edge: half the avatar showed and its menu arrow was gone. The tools
    /// at the header's end keep their width (since R2.1 one box, zauber-header-tools); the sections take what is left.
    /// </summary>
    [Fact]
    public void ZA694_the_header_s_account_menu_keeps_its_width_on_a_phone()
    {
        var layout = File.ReadAllText(Path.Combine(Components, "Admin", "Layout", "SectionLayout.razor"));
        var right = layout.IndexOf("<RadzenAppearanceToggle", StringComparison.Ordinal);
        var group = layout.LastIndexOf("<div class=", right, StringComparison.Ordinal);
        Assert.StartsWith("<div class=\"zauber-header-tools\">", layout[group..]);
        Assert.Contains("<UserProfile", layout[group..layout.IndexOf("</div>", group, StringComparison.Ordinal)], StringComparison.Ordinal);

        var tools = Regex.Match(Css("zauber-components.css"), @"\.zauber-header-tools\s*\{(?<body>[^}]*)\}").Groups["body"].Value;
        Assert.Contains("flex: none;", tools, StringComparison.Ordinal);
    }

    /// <summary>
    /// ZA-695: at 390 the content footer's breadcrumb was squeezed to a letter beside Save and Save and publish ("/ H"),
    /// a link far under 24px (axe target-size on C02 to C06). Guide §7.3: at 768 and below the footer is its buttons.
    /// Only the breadcrumb goes: in a block's panel the footer's start holds its Published switch, which must stay.
    /// </summary>
    [Fact]
    public void ZA695_the_footer_s_breadcrumb_is_left_out_at_768_and_below()
    {
        var css = Css("zauber-components.css");
        var narrow = Regex.Matches(css, @"@media \(max-width: 768px\)\s*\{(?<body>(?:[^{}]*\{[^}]*\})*)\s*\}")
            .Select(m => m.Groups["body"].Value);
        Assert.Contains(narrow, body => Regex.IsMatch(body, @"\.zauber-footer-actions-start:has\(\.rz-breadcrumb\)\s*\{\s*display: none;"));
        Assert.DoesNotContain(narrow, body => Regex.IsMatch(body, @"\.zauber-footer-actions-start\s*\{"));
    }

    /// <summary>
    /// ZA-696: at 768 the Info view's version list's header row drew over the sticky footer's Save buttons: Radzen's
    /// grid header is sticky at z-index 2, the footer was z-raised (1). The footer is z-sticky, over the content's own
    /// sticky parts (Radzen's grid header and footer 2, its scheduler headers 3) and under the skip link.
    /// </summary>
    [Fact]
    public void ZA696_the_sticky_footer_passes_over_a_grid_s_sticky_header()
    {
        var footer = Regex.Match(Css("zauber-components.css"), @"\.zauber-footer-actions\s*\{(?<body>[^}]*)\}").Groups["body"].Value;
        Assert.Contains("z-index: var(--zauber-z-sticky);", footer, StringComparison.Ordinal);

        var theme = Css("zauber-theme.css");
        var sticky = int.Parse(Regex.Match(theme, @"--zauber-z-sticky: (\d+);").Groups[1].Value, CultureInfo.InvariantCulture);
        var skip = int.Parse(Regex.Match(theme, @"--zauber-z-skip: (\d+);").Groups[1].Value, CultureInfo.InvariantCulture);
        Assert.InRange(sticky, 4, skip - 1);
    }

    /// <summary>
    /// ZA-697: the type editor's alias under a property's name is a button 18px high (the meta role's line) and as wide
    /// as the name field: axe's target-size failed on F02 and F09 (WCAG 2.5.8). It is 24px high and as wide as the alias.
    /// </summary>
    [Fact]
    public void ZA697_a_property_s_alias_button_is_a_24px_target()
    {
        var css = File.ReadAllText(Path.Combine(Components, "Admin", "Shared", "PropertyEditor.razor.css"));
        var alias = Regex.Match(css, @"\.zauber-alias-button\s*\{(?<body>[^}]*)\}").Groups["body"].Value;
        Assert.Contains("min-height: var(--zauber-space-6);", alias, StringComparison.Ordinal);
        Assert.Contains("min-width: var(--zauber-space-6);", alias, StringComparison.Ordinal);
        Assert.Contains("align-self: flex-start;", alias, StringComparison.Ordinal);
    }

    /// <summary>
    /// ZA-686: a draft page's name in the tree is italic in a box that cuts it with an ellipsis (overflow hidden), so
    /// Inter's slanted last letter lost its top right ("Upcoming event" ended in a cut "t") at every width.
    /// </summary>
    [Fact]
    public void ZA686_an_italic_tree_name_keeps_its_last_letter()
    {
        var css = Css("zauber-components.css");
        Assert.Matches(@"\.zauber-tree-name\.zauber-tree-pending\s*\{\s*padding-inline-end: var\(--zauber-space-1\);", css);
        var trees = File.ReadAllText(Path.Combine(Components, "Core", "Extensions", "TreeExtensions.cs"));
        Assert.Contains("\"zauber-tree-name zauber-tree-pending\"", trees, StringComparison.Ordinal);
    }

    /// <summary>
    /// ZA-698: a horizontal check box list that a narrow window wraps (the role editor's sections at 390) had no gap
    /// between its rows: Radzen Standard sets the list's --rz-gap to 0 (Material's boxes had a margin), so the boxes of
    /// two rows touched, cramped targets. The list keeps a space-2 step between rows, the radio list too.
    /// </summary>
    [Fact]
    public void ZA698_a_wrapped_check_box_list_keeps_a_step_between_its_rows()
    {
        Assert.Contains(".rz-checkbox-list-horizontal, .rz-radio-button-list-horizontal { --rz-gap: var(--zauber-space-2) 0; }",
            Css("zauber-theme.css"), StringComparison.Ordinal);
    }

    private static string Css(string file) =>
        File.ReadAllText(Path.Combine(Components, "wwwroot", "css", file));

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
