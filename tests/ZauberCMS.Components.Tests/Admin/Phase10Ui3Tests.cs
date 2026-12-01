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
        var type = File.ReadAllText(Path.Combine(root, "ZauberCMS.Components", "wwwroot", "css", "admin-type.css"));

        // Standard, without Radzen's WCAG file: ZauberCMS's tokens give the contrast (Roadmap D505, replaces D400)
        Assert.Contains("<RadzenTheme Theme=\"@ThemeName\"", app, StringComparison.Ordinal);
        Assert.DoesNotContain("Wcag", app, StringComparison.Ordinal);
        Assert.Contains("<RadzenTheme Theme=\"@ThemeName\"/>", layout, StringComparison.Ordinal);
        // One link colour (ZP-210, D401), and the two notification severities the WCAG theme still fails (D400)
        Assert.Contains("--rz-link-color: var(--rz-primary);", type, StringComparison.Ordinal);
        Assert.Contains("color-mix(in srgb, var(--rz-warning) 30%, var(--rz-text-color))", type, StringComparison.Ordinal);
        Assert.Contains("color-mix(in srgb, var(--rz-danger) 50%, var(--rz-text-color))", type, StringComparison.Ordinal);
        Assert.Contains("--rz-input-border:", type, StringComparison.Ordinal);
    }

    [Fact]
    public void ZA525_the_tailwind_source_uses_theme_tokens()
    {
        var css = File.ReadAllText(Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "Tailwind", "input.css"));
        Assert.DoesNotContain("rgba(", css, StringComparison.Ordinal);
        Assert.DoesNotContain("color: red", css, StringComparison.Ordinal);
        Assert.Contains("color-mix(in srgb, var(--rz-text-color) 35%, transparent)", css, StringComparison.Ordinal);
        Assert.Contains("color-mix(in srgb, var(--rz-danger) 50%, var(--rz-text-color))", css, StringComparison.Ordinal);
        Assert.Contains("color-mix(in srgb, var(--rz-primary) 2%, transparent)", css, StringComparison.Ordinal);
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
        Assert.Contains("color: var(--rz-danger)", trees, StringComparison.Ordinal);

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
