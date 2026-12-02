using System.Text.Json;
using Blazored.Modal.Services;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Dialogs;
using ZauberCMS.Components.Editors.Models;
using ZauberCMS.Components.Tests.Admin;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Shared.Services;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// Editor notes (E14, UI redesign R3.17; mock-ups <c>editors/e14-a</c>, <c>e14-b</c>): the note inline, its title a group
/// heading with its icon, or a button named by the title that opens it in a panel; on the accent tint by default. The
/// colour setting chooses one of the theme's tones (<see cref="EditorNoteTones"/>), never an inline colour. A note has
/// no error, and read-only looks the same.
/// </summary>
public class EditorNotesVisualStateTests
{
    private const string Note = "<p>Use landscape photos at least 2400 px wide.</p><script>alert(1)</script>";

    [Fact]
    public void Default_inline_the_title_as_a_heading_with_its_icon_then_the_note()
    {
        using var context = NewContext();
        var host = EditorHost.Render<EditorNotesProperty>(context, "Photo guidance",
            settings: Settings(inline: true, colour: null));

        var note = host.Rendered.Find(".zauber-note");
        Assert.Contains("zauber-note-info", note.ClassList);
        Assert.Equal("note", note.GetAttribute("role"));
        var heading = note.QuerySelector("h3.zauber-note-title")!;
        Assert.Equal(heading.GetAttribute("id"), note.GetAttribute("aria-labelledby"));
        Assert.Contains("Before you add photos", heading.TextContent);
        Assert.Contains("lightbulb", heading.TextContent);
        // The note's HTML through the sanitiser
        Assert.Contains("<p>Use landscape photos at least 2400 px wide.</p>", note.QuerySelector(".zauber-note-text")!.InnerHtml);
        Assert.DoesNotContain("<script", host.Rendered.Markup);
    }

    [Fact]
    public void Default_in_a_panel_a_button_named_by_the_title_with_a_chevron()
    {
        using var context = NewContext();
        var host = EditorHost.Render<EditorNotesProperty>(context, "Photo guidance",
            settings: Settings(inline: false, colour: null));

        var button = host.Rendered.Find("button.zauber-note-button");
        Assert.Contains("zauber-note-info", button.ClassList);
        Assert.Equal("dialog", button.GetAttribute("aria-haspopup"));
        Assert.Equal("Before you add photos", button.QuerySelector(".zauber-note-button-text")!.TextContent);
        Assert.Contains("chevron_right", button.TextContent);
        Assert.Empty(host.Rendered.FindAll(".zauber-note"));
    }

    [Fact]
    public void Focus_the_ring_on_the_panel_button()
    {
        var css = EditorPanelFixesTests.Source("Editors/EditorNotesProperty.razor.css");

        var focus = MaterialIconsPickerVisualStateTests.Rule(css, ".zauber-note-button:focus-visible");
        Assert.Contains("outline: var(--zauber-focus-width) solid var(--zauber-color-focus)", focus);
    }

    [Fact]
    public void Read_only_looks_the_same_and_the_button_still_opens()
    {
        using var context = NewContext();
        var editable = EditorHost.Render<EditorNotesProperty>(context, "Photo guidance", settings: Settings(false, null));
        var readOnly = EditorHost.Render<EditorNotesProperty>(context, "Photo guidance", settings: Settings(false, null),
            readOnly: true);

        // The same button: its look, its text and what it opens
        var (one, other) = (editable.Rendered.Find("button"), readOnly.Rendered.Find("button"));
        Assert.Equal(one.ClassName, other.ClassName);
        Assert.Equal(one.TextContent, other.TextContent);
        Assert.Equal(one.GetAttribute("aria-haspopup"), other.GetAttribute("aria-haspopup"));
        Assert.Null(readOnly.Rendered.Find("button").GetAttribute("disabled"));
    }

    // R3.17 (for Lee's M3 review): the colour setting was the stored colour, inline, which failed contrast in the dark
    // theme; it now picks the nearest of the theme's tones, and no inline style is written
    [Theory]
    [InlineData("#ff0000", "zauber-note-danger")]
    [InlineData("rgb(255, 0, 0)", "zauber-note-danger")]
    [InlineData("#ffc107", "zauber-note-warning")]
    [InlineData("rgba(46, 204, 113, 0.4)", "zauber-note-positive")]
    [InlineData("#3b55e6", "zauber-note-info")]
    [InlineData("#cccccc", "zauber-note-info")]
    [InlineData("not a colour", "zauber-note-info")]
    public void The_colour_setting_is_a_tone_of_the_theme_never_an_inline_colour(string colour, string toneClass)
    {
        using var context = NewContext();
        var inline = EditorHost.Render<EditorNotesProperty>(context, "Photo guidance", settings: Settings(true, colour));
        var button = EditorHost.Render<EditorNotesProperty>(context, "Photo guidance", settings: Settings(false, colour));

        Assert.Contains(toneClass, inline.Rendered.Find(".zauber-note").ClassList);
        Assert.Contains(toneClass, button.Rendered.Find(".zauber-note-button").ClassList);
        // No colour of its own on the element: no style that sets one, and the stored value nowhere in the page
        Assert.All(inline.Rendered.FindAll("[style]").Concat(button.Rendered.FindAll("[style]")), element =>
            Assert.DoesNotMatch("colou?r|background", element.GetAttribute("style")!));
        Assert.DoesNotContain("--zc-editor-note-colour", inline.Rendered.Markup + button.Rendered.Markup);
        Assert.DoesNotContain(colour, inline.Rendered.Markup + button.Rendered.Markup);
    }

    [Theory]
    // No colour, one that cannot be read, or one too grey or too transparent to have a hue: the accent tint
    [InlineData(null, nameof(EditorNoteTone.Info))]
    [InlineData("", nameof(EditorNoteTone.Info))]
    [InlineData("red", nameof(EditorNoteTone.Info))]
    [InlineData("#12", nameof(EditorNoteTone.Info))]
    [InlineData("rgb(1, 2)", nameof(EditorNoteTone.Info))]
    [InlineData("#ffffff", nameof(EditorNoteTone.Info))]
    [InlineData("#000", nameof(EditorNoteTone.Info))]
    [InlineData("rgb(128, 128, 128)", nameof(EditorNoteTone.Info))]
    [InlineData("#fdfdfc", nameof(EditorNoteTone.Info))]
    [InlineData("rgba(255, 0, 0, 0)", nameof(EditorNoteTone.Info))]
    [InlineData("#ff000010", nameof(EditorNoteTone.Info))]
    // Red, crimson and a pink-red: danger
    [InlineData("#f00", nameof(EditorNoteTone.Danger))]
    [InlineData("#DC143C", nameof(EditorNoteTone.Danger))]
    [InlineData("#ffc0cb", nameof(EditorNoteTone.Danger))]
    [InlineData("rgb(255 0 0 / 50%)", nameof(EditorNoteTone.Danger))]
    // Orange, amber, yellow and a pale yellow tint: warning
    [InlineData("#ff8800", nameof(EditorNoteTone.Warning))]
    [InlineData("rgb(255, 193, 7)", nameof(EditorNoteTone.Warning))]
    [InlineData("#ffff00", nameof(EditorNoteTone.Warning))]
    [InlineData("#fff3cd", nameof(EditorNoteTone.Warning))]
    // Greens: positive
    [InlineData("#00ff00", nameof(EditorNoteTone.Positive))]
    [InlineData("#d4edda", nameof(EditorNoteTone.Positive))]
    [InlineData("RGBA(46, 204, 113, 1)", nameof(EditorNoteTone.Positive))]
    // Cyan, blue and purple: info
    [InlineData("#00ffff", nameof(EditorNoteTone.Info))]
    [InlineData("#0000ff", nameof(EditorNoteTone.Info))]
    [InlineData("#800080", nameof(EditorNoteTone.Info))]
    [InlineData("rgb(100%, 0%, 0%)", nameof(EditorNoteTone.Danger))]
    public void A_colour_maps_to_the_tone_of_its_hue(string? colour, string expected) =>
        Assert.Equal(expected, EditorNoteTones.FromColour(colour).ToString());

    [Fact]
    public void The_panel_the_note_in_a_card_and_Close()
    {
        using var context = NewContext();
        var panel = context.Render<EditorNotesDialog>(p => p.Add(x => x.Model, new EditorNotesSettingsModel { Note = Note }));

        Assert.Contains("<p>Use landscape photos", panel.Find(".zauber-box .zauber-note-text").InnerHtml);
        Assert.DoesNotContain("<script", panel.Markup);
        var close = Assert.Single(panel.Find(".zauber-footer-actions").QuerySelectorAll("button"));
        Assert.Equal("Close", close.TextContent.Trim());
        Assert.Contains("rz-variant-outlined", close.ClassList);
    }

    private static string Settings(bool inline, string? colour) => JsonSerializer.Serialize(new EditorNotesSettingsModel
    {
        Title = "Before you add photos", Note = Note, Icon = "lightbulb", ShowInline = inline, BackgroundColor = colour
    });

    private static AdminTestContext NewContext()
    {
        var context = new AdminTestContext();
        context.Services.AddSingleton<IHtmlSanitizerService>(new DefaultHtmlSanitizerService());
        context.Services.AddSingleton(Fake<IModalService>.Create((method, _) =>
            throw new InvalidOperationException($"{method.Name} was not expected")));
        return context;
    }
}
