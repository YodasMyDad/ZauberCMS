namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// Phase 10ui-3, the final UI check (Roadmap D400–D406): the WCAG theme, one link colour, theme tokens in the
/// Tailwind source, the panel's close icon, and tree icons that the markup guard does not see because they are
/// built in C#.
/// </summary>
public class Phase10Ui3Tests
{
    [Fact]
    public void ZA519_the_admin_and_the_account_layout_use_radzen_s_standard_theme()
    {
        var root = RepositoryRoot();
        var app = File.ReadAllText(Path.Combine(root, "ZauberCMS", "Components", "App.razor"));
        var layout = File.ReadAllText(Path.Combine(root, "ZauberCMS.Components", "Pages", "BlankLayout.razor"));
        var theme = File.ReadAllText(Path.Combine(root, "ZauberCMS.Components", "wwwroot", "css", "zauber-theme.css"));

        // Standard, without Radzen's WCAG file: ZauberCMS's tokens give the contrast (Roadmap D505, replaces D400)
        Assert.Contains("<RadzenTheme Theme=\"@ThemeName\"", app, StringComparison.Ordinal);
        Assert.DoesNotContain("Wcag", app, StringComparison.Ordinal);
        Assert.Contains("<RadzenTheme Theme=\"@ThemeName\"/>", layout, StringComparison.Ordinal);
        // One link colour (ZP-210), now the accent's text token (D506); the contrast of every pair is the tokens'
        // (Docs/ui-ux/contrast.md), so the notification and input-border mixes of D400 are gone
        Assert.Contains("--rz-link-color: var(--zauber-color-accent-text);", theme, StringComparison.Ordinal);
        Assert.Contains("--rz-input-border: var(--rz-border-width) solid var(--zauber-color-border-control);", theme,
            StringComparison.Ordinal);
    }

    [Fact]
    public void ZA525_the_rules_that_were_tailwind_s_use_theme_tokens()
    {
        var components = Path.Combine(RepositoryRoot(), "ZauberCMS.Components");

        // R1.6: the admin has no Tailwind build; what it still drew moved to the tokens and ZauberCMS's own files
        Assert.False(Directory.Exists(Path.Combine(components, "Tailwind")), "the Tailwind source is gone");
        Assert.False(File.Exists(Path.Combine(components, "wwwroot", "css", "admin.css")), "the Tailwind build is gone");

        // The drop zones' dotted line, the dragging tint and the side panel: theme values, never a fixed colour
        var upload = File.ReadAllText(Path.Combine(components, "Editors", "MultipleMediaUpload.razor.css"));
        var media = File.ReadAllText(Path.Combine(components, "Admin", "MediaSection", "Dialogs", "UpdateMediaForm.razor.css"));
        var blocks = File.ReadAllText(Path.Combine(components, "Editors", "BlockListEditorProperty.razor.css"));
        var modal = File.ReadAllText(Path.Combine(components, "Modal", "BlazoredModalInstance.razor.css"));
        foreach (var css in new[] { upload, media, blocks, modal })
        {
            Assert.DoesNotContain("rgba(", css, StringComparison.Ordinal);
            Assert.DoesNotContain("color: red", css, StringComparison.Ordinal);
            Assert.DoesNotContain("!important", css, StringComparison.Ordinal);
        }

        // The upload's drop zone is the mock-up's dashed box in the control's border colour (R3.17, editors/e05-d)
        Assert.Contains("border: var(--rz-border-width) dashed var(--zauber-color-border-control);", upload, StringComparison.Ordinal);
        // The media item's single-file zone too (R6.3, media/g05-f)
        Assert.Contains("border: var(--rz-border-width) dashed var(--zauber-color-border-control);", media, StringComparison.Ordinal);
        // The block list's drag tint went with R4.2 (bl-08 draws none): its rows and the blocks inside an open one are
        // on the theme's surfaces
        Assert.Contains("background-color: var(--zauber-color-surface-alt);", blocks, StringComparison.Ordinal);
        // The side panel is the one side-panel shell (UI redesign R3.1): its sheet has the one width
        Assert.Contains(".side-panel .zauber-panel-sheet {", modal, StringComparison.Ordinal);
    }

    [Fact]
    public void ZA532_the_side_panel_close_is_a_material_icon_with_its_name()
    {
        var source = File.ReadAllText(Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "Modal", "BlazoredModalInstance.razor"));
        Assert.Contains("<RadzenIcon Icon=\"close\" class=\"zauber-icon-sm\" aria-hidden=\"true\"", source, StringComparison.Ordinal);
        Assert.Contains("aria-label=\"@L[\"general_close\"]\"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("&times;", source, StringComparison.Ordinal);
    }

    [Fact]
    public void The_tree_icons_use_the_theme_not_a_fixed_colour()
    {
        var root = RepositoryRoot();
        var trees = File.ReadAllText(Path.Combine(root, "ZauberCMS.Components", "Core", "Extensions", "TreeExtensions.cs"));
        Assert.DoesNotContain("dimgray", trees, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("#", trees, StringComparison.Ordinal);
        Assert.Contains("zauber-icon-muted", trees, StringComparison.Ordinal);
        // No inline style at all (R1.6): the names, the media thumbnail and "Show more" are zauber-tree-* classes
        Assert.DoesNotContain("\"style\"", trees, StringComparison.Ordinal);
        Assert.Contains("zauber-tree-name", trees, StringComparison.Ordinal);

        // A restricted page has a lock at its row's end (R2.5, guide §7.2 state 11), its colour the theme's through a
        // class (zauber-tree-state), whichever admin stylesheet holds the rule. It replaced the red type icon of
        // a027c140, whose colour the tree's icon rule had overridden (ZA-703)
        Assert.Contains("zauber-tree-state", trees, StringComparison.Ordinal);
        var stateRule = Directory
            .EnumerateFiles(Path.Combine(root, "ZauberCMS.Components", "wwwroot", "css"), "*.css")
            .Select(File.ReadAllText)
            .Select(css => System.Text.RegularExpressions.Regex.Match(css, @"\.zauber-tree-state\s*\{([^}]*)\}"))
            .FirstOrDefault(match => match.Success);
        Assert.NotNull(stateRule);
        Assert.Contains("color: var(--zauber-color-text-tertiary)", stateRule.Groups[1].Value, StringComparison.Ordinal);

        foreach (var menu in new[]
                 {
                     "ContextMenus/RecycleBinMenus/DeleteAllContentContextMenu.cs",
                     "ContextMenus/MediaRecycleBinMenus/EmptyMediaRecycleBinContextMenu.cs"
                 })
        {
            var source = File.ReadAllText(Path.Combine(root, "ZauberCMS.Components", menu));
            Assert.Contains("var(--rz-danger)", source, StringComparison.Ordinal);
            Assert.DoesNotContain("#e85d5d", source, StringComparison.Ordinal);
        }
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
