using System.Globalization;
using System.Text.Json;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Components.Shared;
using ZauberCMS.Core.Tags.Interfaces;
using ZauberCMS.Core.Tags.Models;

namespace ZauberCMS.Components.Tests.Editors;

// R3.17, E02 and E03 (mock-ups editors/e02-a, e03-a): each editor's default, error and read-only states as the content
// page hosts them. Focus is drawn by the stylesheet (:focus-visible, Radzen's focus), so it is checked in the browser.

internal static class ChoiceEditors
{
    public const string Rooms =
        """{"Items":[{"Name":"Kitchen","Value":"kitchen"},{"Name":"Living room","Value":"living"},{"Name":"Bedroom","Value":"bedroom"}],"MaxAmount":2}""";

    public const string Heating =
        """{"Items":[{"Name":"Air source heat pump","Value":"ashp"},{"Name":"Gas boiler","Value":"gas"}]}""";

    /// <summary>A list editor's context: discovery (its data sources) besides the admin's services.</summary>
    public static AdminTestContext Context()
    {
        var context = new AdminTestContext();
        context.Services.AddSingleton<ExtensionManager>();
        return context;
    }

    /// <summary>The id of the property's message shown under the editor.</summary>
    public static string MessageId(IRenderedComponent<CascadingValue<FormValidation>> cut) =>
        cut.Find(".zauber-field-message").Id!;

    public static string[] Ids(IElement element, string attribute) =>
        element.GetAttribute(attribute)?.Split(' ', StringSplitOptions.RemoveEmptyEntries) ?? [];
}

/// <summary>The dropdown list: the chosen ones as chips, "Max allowed" under the box, read-only the names as text.</summary>
public class DropdownListPropertyVisualStateTests
{
    [Fact]
    public void Default_shows_every_chosen_one_as_a_chip_and_the_most_allowed_under_the_box()
    {
        using var context = ChoiceEditors.Context();
        var cut = new EditorHost("Rooms").Render<DropdownListProperty>(context, """["kitchen","bedroom"]""", ChoiceEditors.Rooms);

        var box = cut.Find("[role=combobox]");
        Assert.Contains("zauber-chips", box.ClassList);
        Assert.Equal("Rooms", box.GetAttribute("aria-label"));
        // Every chosen one is a chip, also at the most allowed: Radzen's MaxSelectedLabels, set to the most allowed,
        // turned the two chips into "2 items selected" (ZA-855)
        Assert.Equal(["Kitchen", "Bedroom"], cut.FindAll(".rz-chip .rz-chip-text").Select(c => c.TextContent));
        Assert.DoesNotContain("items selected", cut.Markup, StringComparison.Ordinal);
        // No clear-all: each chip has its own remove
        Assert.Empty(cut.FindAll(".rz-dropdown-clear-icon"));

        // "Max allowed" is the line under the box, and describes it
        var hint = cut.Find(".zauber-editor-hint");
        Assert.Equal("Max allowed: 2", hint.TextContent);
        Assert.Equal(hint.Id, box.NextElementSibling?.Id);
        Assert.Contains(hint.Id!, ChoiceEditors.Ids(box, "aria-describedby"));
    }

    [Fact]
    public void Error_marks_the_box_described_by_the_message_and_the_hint()
    {
        using var context = ChoiceEditors.Context();
        var host = new EditorHost("Rooms");
        host.Refuse("Rooms is required");
        var cut = host.Render<DropdownListProperty>(context, string.Empty, ChoiceEditors.Rooms);

        var box = cut.Find("[role=combobox]");
        Assert.Equal("true", box.GetAttribute("aria-invalid"));
        Assert.Equal([ChoiceEditors.MessageId(cut), cut.Find(".zauber-editor-hint").Id!], ChoiceEditors.Ids(box, "aria-describedby"));
        Assert.Equal("Select items", cut.Find(".rz-dropdown-label").TextContent);
        Assert.NotNull(cut.Find("[data-zauber-invalid=true]").QuerySelector(":scope > .zauber-editor-states"));
    }

    [Fact]
    public void Read_only_is_the_chosen_names_as_text()
    {
        using var context = ChoiceEditors.Context();
        var cut = new EditorHost("Rooms").Render<DropdownListProperty>(context, """["kitchen","bedroom"]""", ChoiceEditors.Rooms,
            readOnly: true);

        var shown = cut.Find(".zauber-ro");
        Assert.Equal("Kitchen, Bedroom", shown.TextContent);
        Assert.Equal("true", shown.GetAttribute("aria-readonly"));
        Assert.Equal("Rooms", shown.GetAttribute("aria-label"));
        Assert.Empty(cut.FindAll(".rz-dropdown"));
        Assert.Empty(cut.FindAll(".zauber-editor-hint"));
    }
}

/// <summary>The checkbox list: the list with its filter, its danger edge in error, read-only the ticked ones listed.</summary>
public class CheckboxListPropertyVisualStateTests
{
    [Fact]
    public void Default_is_the_list_named_by_the_property_with_the_most_allowed_under_it()
    {
        using var context = ChoiceEditors.Context();
        var cut = new EditorHost("Rooms").Render<CheckboxListProperty>(context, """["kitchen"]""", ChoiceEditors.Rooms);

        var list = cut.Find(".rz-listbox");
        Assert.Contains("zauber-checklist", list.ClassList);
        Assert.DoesNotContain("is-invalid", list.ClassList);
        Assert.Equal("Rooms", cut.Find("ul[role=listbox]").GetAttribute("aria-label"));
        Assert.Equal(3, cut.FindAll("[role=option]").Count);
        Assert.Equal("true", cut.Find("[role=option][aria-label=Kitchen]").GetAttribute("aria-selected"));
        Assert.NotNull(cut.Find(".rz-listbox-filter-container input"));
        Assert.False(cut.Find("ul[role=listbox]").GetAttribute("aria-disabled") == "true");

        var hint = cut.Find(".zauber-editor-hint");
        Assert.Equal("Max allowed: 2", hint.TextContent);
        Assert.Equal(hint.Id, list.NextElementSibling?.Id);
        Assert.Contains(hint.Id!, ChoiceEditors.Ids(list, "aria-describedby"));
    }

    [Fact]
    public void Error_gives_the_list_its_danger_edge_and_the_message_describes_it()
    {
        using var context = ChoiceEditors.Context();
        var host = new EditorHost("Rooms");
        host.Refuse("Rooms is required");
        var cut = host.Render<CheckboxListProperty>(context, string.Empty, ChoiceEditors.Rooms);

        var list = cut.Find(".rz-listbox");
        Assert.Contains("is-invalid", list.ClassList);
        Assert.Contains(ChoiceEditors.MessageId(cut), ChoiceEditors.Ids(list, "aria-describedby"));
        // A list box's box has no role that takes aria-invalid (guide §6.2)
        Assert.False(list.HasAttribute("aria-invalid"));
        Assert.NotNull(cut.Find("[data-zauber-invalid=true]").QuerySelector(":scope > .zauber-editor-states"));
    }

    [Fact]
    public void Read_only_is_the_ticked_ones_listed_in_the_list_s_order()
    {
        using var context = ChoiceEditors.Context();
        var cut = new EditorHost("Rooms").Render<CheckboxListProperty>(context, """["bedroom","kitchen"]""", ChoiceEditors.Rooms,
            readOnly: true);

        var list = cut.Find(".zauber-ro.multi ul.zauber-ro-lines");
        Assert.Equal("Rooms", list.GetAttribute("aria-label"));
        Assert.Equal(["Kitchen", "Bedroom"], list.QuerySelectorAll("li").Select(li => li.TextContent));
        Assert.Empty(cut.FindAll(".rz-listbox"));
        Assert.Empty(cut.FindAll("[disabled]"));
    }
}

/// <summary>The radio list: a radio group named by the property, aria-invalid in error, read-only the chosen name.</summary>
public class RadioButtonListPropertyVisualStateTests
{
    [Fact]
    public void Default_is_a_radio_group_named_by_the_property()
    {
        using var context = ChoiceEditors.Context();
        var cut = new EditorHost("Heating").Render<RadioButtonListProperty>(context, "ashp", ChoiceEditors.Heating);

        var group = cut.Find("[role=radiogroup]");
        Assert.Contains("zauber-radios", group.ClassList);
        var name = cut.Find($"#{group.GetAttribute("aria-labelledby")}");
        Assert.Equal("Heating", name.TextContent);
        Assert.True(name.HasAttribute("hidden"));
        Assert.Equal("true", cut.Find("[role=radio][aria-label='Air source heat pump']").GetAttribute("aria-checked"));
        Assert.Equal("false", cut.Find("[role=radio][aria-label='Gas boiler']").GetAttribute("aria-checked"));
        Assert.False(group.HasAttribute("aria-invalid"));
    }

    [Fact]
    public void Error_marks_the_group_which_its_role_takes()
    {
        using var context = ChoiceEditors.Context();
        var host = new EditorHost("Heating");
        host.Refuse("Heating is required");
        var cut = host.Render<RadioButtonListProperty>(context, string.Empty, ChoiceEditors.Heating);

        var group = cut.Find("[role=radiogroup]");
        Assert.Equal("true", group.GetAttribute("aria-invalid"));
        Assert.Equal([ChoiceEditors.MessageId(cut)], ChoiceEditors.Ids(group, "aria-describedby"));
        Assert.NotNull(cut.Find("[data-zauber-invalid=true]").QuerySelector(":scope > .zauber-editor-states"));
    }

    [Fact]
    public void Read_only_is_the_chosen_one_s_name_as_text_not_a_disabled_list()
    {
        using var context = ChoiceEditors.Context();
        var cut = new EditorHost("Heating").Render<RadioButtonListProperty>(context, "ashp", ChoiceEditors.Heating, readOnly: true);

        var shown = cut.Find(".zauber-ro");
        Assert.Equal("Air source heat pump", shown.TextContent);
        Assert.Equal("true", shown.GetAttribute("aria-readonly"));
        Assert.Equal("Heating", shown.GetAttribute("aria-label"));
        Assert.Empty(cut.FindAll("[role=radiogroup]"));
    }
}

/// <summary>The tags: chips, "Edit tags" a small text button with its icon, read-only the names as text.</summary>
public class TagsPropertyVisualStateTests
{
    private static readonly Tag Retrofit = new() { TagName = "Retrofit" };
    private static readonly Tag Residential = new() { TagName = "Residential" };
    private static readonly Tag Conservation = new() { TagName = "Conservation area" };
    private static readonly Tag Extension = new() { TagName = "Extension" };
    private static readonly Tag Loft = new() { TagName = "Loft" };

    private static readonly string Chosen = JsonSerializer.Serialize(new[] { Residential.Id, Retrofit.Id });

    private static AdminTestContext Context()
    {
        var context = new AdminTestContext();
        context.Services.AddSingleton(Fake<ITagService>.Create((method, _) => method.Name switch
        {
            nameof(ITagService.QueryTagAsync) => Task.FromResult(new PaginatedList<Tag> { Items = [Retrofit, Residential, Conservation, Extension, Loft] }),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));
        return context;
    }

    [Fact]
    public void Default_shows_the_chosen_tags_as_chips_and_edit_tags_as_a_small_text_button()
    {
        using var context = Context();
        var cut = new EditorHost("Tags").Render<TagsProperty>(context, Chosen, """{"AllowTagEditing":true}""");

        var box = cut.Find("[role=combobox]");
        Assert.Contains("zauber-chips", box.ClassList);
        Assert.Equal("Tags", box.GetAttribute("aria-label"));
        Assert.Equal(["Residential", "Retrofit"], cut.FindAll(".rz-chip .rz-chip-text").Select(c => c.TextContent));

        var edit = cut.Find(".zauber-tags-actions button");
        Assert.Equal("Edit tags", edit.QuerySelector(".rz-button-text")!.TextContent);
        Assert.Equal("sell", edit.QuerySelector(".rz-button-icon-left")!.TextContent);
        Assert.Contains("rz-button-sm", edit.ClassList);
        Assert.Contains("rz-variant-text", edit.ClassList);
        Assert.Contains("rz-base", edit.ClassList);
    }

    [Fact]
    public void Every_chosen_tag_is_a_chip_however_many()
    {
        using var context = Context();
        var all = JsonSerializer.Serialize(new[] { Retrofit.Id, Residential.Id, Conservation.Id, Extension.Id, Loft.Id });
        var cut = new EditorHost("Tags").Render<TagsProperty>(context, all);

        // Radzen's MaxSelectedLabels (4 unless set) turned five chips into "5 items selected" (ZA-855)
        Assert.Equal(5, cut.FindAll(".rz-chip").Count);
        Assert.DoesNotContain("items selected", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void Without_tag_editing_there_is_no_edit_tags()
    {
        using var context = Context();
        var cut = new EditorHost("Tags").Render<TagsProperty>(context, Chosen);
        Assert.Empty(cut.FindAll(".zauber-tags-actions"));
    }

    [Fact]
    public void Error_marks_the_box()
    {
        using var context = Context();
        var host = new EditorHost("Tags");
        host.Refuse("Tags is required");
        var cut = host.Render<TagsProperty>(context, string.Empty, """{"AllowTagEditing":true}""");

        var box = cut.Find("[role=combobox]");
        Assert.Equal("true", box.GetAttribute("aria-invalid"));
        Assert.Equal([ChoiceEditors.MessageId(cut)], ChoiceEditors.Ids(box, "aria-describedby"));
        Assert.Equal("Select tags", cut.Find(".rz-dropdown-label").TextContent);
    }

    [Fact]
    public void Read_only_is_the_chosen_names_as_text_with_no_edit_tags()
    {
        using var context = Context();
        var cut = new EditorHost("Tags").Render<TagsProperty>(context, Chosen, """{"AllowTagEditing":true}""", readOnly: true);

        var shown = cut.Find(".zauber-ro");
        Assert.Equal("Residential, Retrofit", shown.TextContent);
        Assert.Equal("true", shown.GetAttribute("aria-readonly"));
        Assert.Equal("Tags", shown.GetAttribute("aria-label"));
        Assert.Empty(cut.FindAll(".zauber-tags-actions"));
        Assert.Empty(cut.FindAll(".rz-dropdown"));
    }
}

/// <summary>The date picker: the short date and "Choose a date", aria-invalid in error, read-only as text.</summary>
public class DatePickerPropertyVisualStateTests
{
    private static readonly DateTime Published = new(2026, 11, 12);
    private const string Stored = "2026-11-12T00:00:00";

    [Fact]
    public void Default_is_the_admin_language_s_short_date_and_the_calendar_button()
    {
        using var context = new AdminTestContext();
        var cut = new EditorHost("Publish date").Render<DatePickerProperty>(context, Stored);

        Assert.Contains("zauber-date", cut.Find(".rz-datepicker").ClassList);
        var input = cut.Find(".rz-datepicker > input");
        Assert.Equal("Publish date", input.GetAttribute("aria-label"));
        // The short date only: with no format Radzen added the time, "00:00:00", after every date (ZA-856)
        Assert.Equal(Published.ToString("d", CultureInfo.CurrentCulture), input.GetAttribute("value"));
        Assert.Equal("Choose a date", cut.Find(".rz-datepicker-trigger").GetAttribute("aria-label"));
    }

    [Fact]
    public void The_time_only_setting_shows_the_hour_and_minute()
    {
        using var context = new AdminTestContext();
        var cut = new EditorHost("Opens at").Render<DatePickerProperty>(context, "2026-11-12T09:30:00", """{"ShowTimeOnly":true}""");
        Assert.Equal("09:30", cut.Find(".rz-datepicker > input").GetAttribute("value"));
    }

    [Fact]
    public void Error_marks_the_input()
    {
        using var context = new AdminTestContext();
        var host = new EditorHost("Publish date");
        host.Refuse("Publish date is required");
        var cut = host.Render<DatePickerProperty>(context, string.Empty);

        var input = cut.Find(".rz-datepicker > input");
        Assert.Equal("true", input.GetAttribute("aria-invalid"));
        Assert.Equal([ChoiceEditors.MessageId(cut)], ChoiceEditors.Ids(input, "aria-describedby"));
        Assert.NotNull(cut.Find("[data-zauber-invalid=true]").QuerySelector(":scope > .zauber-editor-states"));
    }

    [Fact]
    public void Read_only_is_the_date_as_text_with_no_calendar_button()
    {
        using var context = new AdminTestContext();
        var cut = new EditorHost("Publish date").Render<DatePickerProperty>(context, Stored, readOnly: true);

        var input = cut.Find("input");
        Assert.True(input.HasAttribute("readonly"));
        Assert.False(input.HasAttribute("disabled"));
        Assert.Contains("zauber-ro", input.ClassList);
        Assert.Equal("Publish date", input.GetAttribute("aria-label"));
        Assert.Equal(Published.ToString("d", CultureInfo.CurrentCulture), input.GetAttribute("value"));
        Assert.Empty(cut.FindAll(".rz-datepicker"));
        Assert.Empty(cut.FindAll(".rz-datepicker-trigger"));
    }
}

/// <summary>The colour picker: the swatch with its value beside it, the danger edge in error, read-only as text.</summary>
public class ColourPickerPropertyVisualStateTests
{
    [Fact]
    public void Default_is_the_swatch_with_the_value_beside_it_describing_the_box()
    {
        using var context = new AdminTestContext();
        var cut = new EditorHost("Accent colour").Render<ColourPickerProperty>(context, "#2F6B4F");

        var box = cut.Find(".zauber-colour");
        Assert.Equal("zauber-colour", box.ClassName);
        var picker = box.QuerySelector(".rz-colorpicker[role=button]")!;
        Assert.Equal("Accent colour", picker.GetAttribute("aria-label"));
        var value = box.QuerySelector(".zauber-colour-hex")!;
        Assert.Equal("#2F6B4F", value.TextContent);
        Assert.Equal("true", value.GetAttribute("aria-hidden"));
        Assert.Equal([value.Id!], ChoiceEditors.Ids(picker, "aria-describedby"));
        Assert.Empty(cut.FindAll(".rz-colorpicker-trigger"));
    }

    [Fact]
    public void With_no_colour_the_swatch_is_hatched_and_the_value_is_none()
    {
        using var context = new AdminTestContext();
        var cut = new EditorHost("Accent colour").Render<ColourPickerProperty>(context, string.Empty);

        Assert.Contains("is-empty", cut.Find(".zauber-colour").ClassList);
        Assert.Equal("None", cut.Find(".zauber-colour .zauber-colour-none").TextContent);
    }

    [Fact]
    public void Error_gives_the_box_its_danger_edge_and_the_message_describes_it()
    {
        using var context = new AdminTestContext();
        var host = new EditorHost("Accent colour");
        host.Refuse("Accent colour is required");
        var cut = host.Render<ColourPickerProperty>(context, string.Empty);

        Assert.Contains("is-invalid", cut.Find(".zauber-colour").ClassList);
        var picker = cut.Find(".rz-colorpicker[role=button]");
        Assert.Equal([ChoiceEditors.MessageId(cut), cut.Find(".zauber-colour-none").Id!], ChoiceEditors.Ids(picker, "aria-describedby"));
        // A button takes no aria-invalid (guide §6.2)
        Assert.False(picker.HasAttribute("aria-invalid"));
        Assert.NotNull(cut.Find("[data-zauber-invalid=true]").QuerySelector(":scope > .zauber-editor-states"));
    }

    [Fact]
    public void Read_only_is_the_swatch_and_the_value_as_text()
    {
        using var context = new AdminTestContext();
        var cut = new EditorHost("Accent colour").Render<ColourPickerProperty>(context, "#2F6B4F", readOnly: true);

        var shown = cut.Find(".zauber-ro");
        Assert.Equal("true", shown.GetAttribute("aria-readonly"));
        Assert.Equal("Accent colour", shown.GetAttribute("aria-label"));
        Assert.Equal("--zc-swatch-colour: #2F6B4F", shown.QuerySelector(".zauber-colour-sample")!.GetAttribute("style"));
        Assert.Equal("#2F6B4F", shown.QuerySelector(".zauber-colour-hex")!.TextContent);
        Assert.Empty(cut.FindAll(".rz-colorpicker"));
    }
}

/// <summary>The colour theme picker: a pressed, ticked swatch, the group's danger outline in error, read-only as text.</summary>
public class ColourThemePickerPropertyVisualStateTests
{
    private const string Theme = """{"HexColours":["#1F3A5F","#2F6B4F","#B5651D"]}""";

    [Fact]
    public void Default_is_a_group_of_swatch_buttons_the_chosen_one_pressed_with_a_tick()
    {
        using var context = new AdminTestContext();
        var cut = new EditorHost("Section colour").Render<ColourThemePickerProperty>(context, "#2F6B4F", Theme);

        var group = cut.Find(".zauber-colour-swatches");
        Assert.Equal("group", group.GetAttribute("role"));
        Assert.Equal("Section colour", group.GetAttribute("aria-label"));
        Assert.DoesNotContain("is-invalid", group.ClassList);

        var swatches = cut.FindAll("button.zauber-colour-swatch");
        Assert.Equal(["#1F3A5F", "#2F6B4F", "#B5651D"], swatches.Select(s => s.GetAttribute("aria-label")));
        Assert.Equal(["false", "true", "false"], swatches.Select(s => s.GetAttribute("aria-pressed")));
        Assert.Equal("--zc-swatch-colour: #2F6B4F", swatches[1].GetAttribute("style"));
        Assert.All(swatches, s => Assert.Equal("check", s.QuerySelector(".rzi")!.TextContent));
        Assert.All(swatches, s => Assert.False(s.HasAttribute("disabled")));
    }

    [Fact]
    public void A_swatch_chooses_its_colour()
    {
        using var context = new AdminTestContext();
        var host = new EditorHost("Section colour");
        var cut = host.Render<ColourThemePickerProperty>(context, "#2F6B4F", Theme);

        cut.Find("button[aria-label='#B5651D']").Click();
        Assert.Equal(["#B5651D"], host.Values);
    }

    [Fact]
    public void Error_outlines_the_group_and_the_message_describes_it()
    {
        using var context = new AdminTestContext();
        var host = new EditorHost("Section colour");
        host.Refuse("Section colour is required");
        var cut = host.Render<ColourThemePickerProperty>(context, string.Empty, Theme);

        var group = cut.Find(".zauber-colour-swatches");
        Assert.Contains("is-invalid", group.ClassList);
        Assert.Equal([ChoiceEditors.MessageId(cut)], ChoiceEditors.Ids(group, "aria-describedby"));
        Assert.False(group.HasAttribute("aria-invalid"));
        Assert.All(cut.FindAll("button.zauber-colour-swatch"), s => Assert.Equal("false", s.GetAttribute("aria-pressed")));
        Assert.NotNull(cut.Find("[data-zauber-invalid=true]").QuerySelector(":scope > .zauber-editor-states"));
    }

    [Fact]
    public void Read_only_is_the_chosen_colour_s_swatch_and_value_as_text()
    {
        using var context = new AdminTestContext();
        var cut = new EditorHost("Section colour").Render<ColourThemePickerProperty>(context, "#2F6B4F", Theme, readOnly: true);

        var shown = cut.Find(".zauber-ro");
        Assert.Equal("true", shown.GetAttribute("aria-readonly"));
        Assert.Equal("Section colour", shown.GetAttribute("aria-label"));
        Assert.Equal("--zc-swatch-colour: #2F6B4F", shown.QuerySelector(".zauber-colour-sample")!.GetAttribute("style"));
        Assert.Equal("#2F6B4F", shown.QuerySelector(".zauber-colour-hex")!.TextContent);
        Assert.Empty(cut.FindAll("button"));
    }

    [Fact]
    public void Read_only_with_none_chosen_says_none()
    {
        using var context = new AdminTestContext();
        var cut = new EditorHost("Section colour").Render<ColourThemePickerProperty>(context, string.Empty, Theme, readOnly: true);

        Assert.NotNull(cut.Find(".zauber-ro .zauber-colour-sample.is-empty"));
        Assert.Equal("None", cut.Find(".zauber-ro .zauber-colour-none").TextContent);
    }
}

/// <summary>The colour picker shows its colour's hex beside the swatch (RV-33): Radzen stores "rgb(…)".</summary>
public class ColourPickerHexTests
{
    [Theory]
    [InlineData("rgb(4, 51, 255)", "#0433FF")]
    [InlineData("rgba(255,255,255,1)", "#FFFFFF")]
    [InlineData("rgba(4, 51, 255, 0.5)", null)]
    [InlineData("#3B55E6", null)]
    [InlineData("rgb(300, 0, 0)", null)]
    [InlineData("", null)]
    public void A_stored_rgb_colour_reads_as_its_hex(string stored, string? hex) =>
        Assert.Equal(hex, ColourPickerProperty.HexOf(stored));
}
