using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Radzen;
using ZauberCMS.Components.Admin.Layout;
using ZauberCMS.Components.Editors.Models;
using ZauberCMS.Components.Editors.Settings;
using ZauberCMS.Components.Tests.Shared;

namespace ZauberCMS.Components.Tests.Accessibility;

/// <summary>
/// ZA-350: Radzen's own markup that axe flagged, worked round from ZauberCMS's side (Roadmap D282, D283). The HTML
/// editor's table tools had no name (Radzen titles them from <c>TableStrings</c> only, empty by default), and the
/// header's account menu was Radzen's profile menu, whose focusable list had <c>role="presentation"</c>. (The colour
/// tools' pickers are named by <c>admin-accessibility.js</c>, checked in the browser.)
/// </summary>
public partial class RadzenMarkupTests
{
    [Fact]
    public void ZA350_the_table_tools_are_titled_with_ZauberCMS_s_text_and_a_site_s_Radzen_translation_wins()
    {
        var titles = HtmlEditorTableTitles.Create(EditorText.English, new RadzenTranslation(new Dictionary<string, string>
        {
            ["HtmlEditorTable_SplitCell"] = "Scinder la cellule"
        }));

        Assert.Equal("Insert row above", titles.InsertRowAbove);
        Assert.Equal("Insert row below", titles.InsertRowBelow);
        Assert.Equal("Insert column left", titles.InsertColumnLeft);
        Assert.Equal("Insert column right", titles.InsertColumnRight);
        Assert.Equal("Delete row", titles.DeleteRow);
        Assert.Equal("Delete column", titles.DeleteColumn);
        Assert.Equal("Merge right", titles.MergeRight);
        Assert.Equal("Merge down", titles.MergeDown);
        Assert.Equal("Scinder la cellule", titles.SplitCell);
    }

    [Fact]
    public async Task ZA350_every_tool_of_the_editor_notes_html_editor_is_named()
    {
        var html = await AdminRenderer.RenderAsync<EditorNotePropertySettings>(services =>
        {
            services.AddRadzenComponents();
            services.AddSingleton<ILocalizer>(new RadzenTranslation([]));
            services.AddSingleton(typeof(Blazored.Modal.Services.IModalService),
                Shared.AdminErrorBoundaryTests.Unused.Create(typeof(Blazored.Modal.Services.IModalService)));
        });

        // The toolbar's icon-only buttons (a button with text, the colour picker's OK, is named by it)
        var toolbar = html[html.IndexOf("rz-html-editor-toolbar", StringComparison.Ordinal)..];
        var buttons = Button().Matches(toolbar).Select(m => m.Value)
            .Where(button => button.Contains("rz-button-icon-only", StringComparison.Ordinal)).ToList();

        Assert.Equal(6, buttons.Count);
        Assert.All(buttons, button => Assert.Matches("(title|aria-label)=\"[^\"]+\"", button));
        // f10-f's six tools since ZA-1299 (no table tools): the link is ZauberCMS's own panel, named too
        Assert.Contains(buttons, button => Regex.IsMatch(button, "(?i)(title|aria-label)=\"[^\"]*insert ?link"));
    }

    [Fact]
    public async Task ZA350_the_account_menu_is_a_named_menu_button_with_no_presentation_list()
    {
        var html = await AdminRenderer.RenderAsync<UserProfile>(AdminRenderer.AddActionsMenuServices);

        var button = Assert.Single(Button().Matches(html)).Value;
        Assert.Contains("aria-haspopup=\"menu\"", button, StringComparison.Ordinal);
        Assert.Contains("aria-expanded=\"false\"", button, StringComparison.Ordinal);
        Assert.Matches("aria-label=\"[^\"]+\"", button);
        Assert.DoesNotContain("role=\"presentation\"", html, StringComparison.Ordinal);
        // The avatar (the user's initials, R2.1) is the button's, which its label names
        Assert.Matches("<span class=\"zauber-avatar\" aria-hidden=\"true\">", html);
    }

    [GeneratedRegex("<button[^>]*>")]
    private static partial Regex Button();

    /// <summary>A site's translations of Radzen's own keys (radzen_X in its resources, D93).</summary>
    private sealed class RadzenTranslation(Dictionary<string, string> texts) : ILocalizer
    {
        public string? Get(string key, CultureInfo culture) => texts.GetValueOrDefault(key);
    }
}
