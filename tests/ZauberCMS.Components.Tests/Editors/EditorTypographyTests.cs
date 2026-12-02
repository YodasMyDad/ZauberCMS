using System.Text.RegularExpressions;
using Blazored.Modal.Services;
using Microsoft.Extensions.DependencyInjection;
using Radzen;
using ZauberCMS.Components.Editors.Settings;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Plugins;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// Phase 10ui-2b: the property editors, their settings and their dialogs in the admin's one type scale and page parts
/// (Docs/AdminUI.md "Typography and page layout"). The typography guard (TypographyGuardTests) checks the classes and
/// styles; these check what it cannot: one Save in every settings panel, and the map's marker named.
/// </summary>
public class EditorTypographyTests
{
    // Roadmap D380: a settings panel saves with the footer's one Save (the primary role since R1.4, the save icon,
    // "Save"), as every other panel does; it was "Store settings" with no icon
    [Fact]
    public async Task D380_a_settings_panel_saves_with_the_footer_s_one_save()
    {
        var html = await AdminRenderer.RenderAsync<TextContentSettings>(AddScreenServices);

        var footer = Regex.Match(html, "<div class=\"zauber-footer-actions\">.*", RegexOptions.Singleline).Value;
        Assert.NotEqual(string.Empty, footer);
        // The form's submit (ZP-231, Roadmap D465), after Cancel
        var save = Regex.Match(footer, "<button [^>]*type=\"submit\"[^>]*>").Value;
        Assert.Contains("rz-primary", save);
        // No icon on Save: the mock-ups draw "Save" alone (s12-g; RV-111)
        Assert.DoesNotContain(">save</i>", footer);
        Assert.Contains("Save", footer);
        Assert.DoesNotContain("Store Settings", html);
    }

    [Fact]
    public void D380_every_settings_panel_in_zaubercms_uses_the_footer_s_save()
    {
        var folder = Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "Editors", "Settings");
        var panels = Directory.EnumerateFiles(folder, "*.razor")
            .Where(f => File.ReadAllText(f).Contains("IContentPropertySettings<", StringComparison.Ordinal))
            .ToList();
        Assert.NotEmpty(panels);
        Assert.All(panels, panel =>
        {
            var markup = File.ReadAllText(panel);
            Assert.DoesNotContain("ButtonStyle.Success", markup);
            // On the one form pattern (R5.5): PropertySettingsForm's footer is the form's (checked by ZP-231's tests)
            if (markup.Contains("<PropertySettingsForm ", StringComparison.Ordinal))
            {
                return;
            }

            // A form whose footer's Save is its submit, Cancel beside it (ZP-231, Roadmap D465)
            Assert.True(markup.Contains("<AdminFooterActions SaveSubmitsForm=\"true\" Cancel=\"@(() => BlazoredModal.RequestCloseAsync())\"/>", StringComparison.Ordinal),
                $"{Path.GetFileName(panel)} saves with its own button: use <AdminFooterActions SaveSubmitsForm=\"true\" Cancel=\"…\"/> in its form");
            Assert.DoesNotContain("ButtonStyle.Success", markup);
        });
    }

    // ZA-530: the map's marker was given an empty title, so Google's marker element was a button with no name (axe
    // aria-command-name, serious). The marker is drawn by Google's script, not in the rendered HTML, so the markup is read
    [Fact]
    public void ZA530_the_map_marker_is_named_by_its_place()
    {
        var markup = File.ReadAllText(Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "Editors", "GoogleMapsProperty.razor"));
        var marker = Regex.Match(markup, "<RadzenGoogleMapMarker [^>]*>").Value;
        Assert.NotEqual(string.Empty, marker);
        Assert.Contains("Title=\"@L[\"editors_mapLocation\"", marker);
    }

    // ZA-535: the navigation tree's icon set an inline weight and dimgray from C# (RenderTreeBuilder), where the
    // typography guard, which reads markup, does not look
    [Fact]
    public void ZA535_no_editor_sets_a_font_or_a_colour_from_code()
    {
        var folder = Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "Editors");
        var offences = Directory.EnumerateFiles(folder, "*.*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".razor", StringComparison.Ordinal) || f.EndsWith(".cs", StringComparison.Ordinal))
            .SelectMany(f => Regex.Matches(File.ReadAllText(f), @"AddAttribute\(\s*\d+\s*,\s*""style""\s*,\s*""(?<css>[^""]*)""")
                .Where(m => Regex.IsMatch(m.Groups["css"].Value, "font|line-height|color|#[0-9a-fA-F]{3}"))
                .Select(m => $"{Path.GetFileName(f)}: {m.Groups["css"].Value}"))
            .ToList();
        Assert.True(offences.Count == 0, string.Join(Environment.NewLine, offences));
    }

    private static void AddScreenServices(IServiceCollection services)
    {
        services.AddRadzenComponents();
        services.AddSingleton<ExtensionManager>();
        services.AddSingleton(Fake<IModalService>.Create((method, _) =>
            throw new InvalidOperationException($"{method.Name} was not expected")));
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
