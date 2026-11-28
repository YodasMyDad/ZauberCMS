using Microsoft.AspNetCore.Components;
using ZauberCMS.Components.Admin.StructureSection.Dialogs;
using ZauberCMS.Components.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Shared;

/// <summary>
/// ZP-040: the editors other than content and media (content types, roles, users, the settings and their panels)
/// remember what they loaded or saved and ask "Discard changes?" while their values differ from it.
/// </summary>
public class EditedValuesTests
{
    [Fact]
    public void ZP040_nothing_differs_before_the_editor_remembers_what_it_loaded()
    {
        var edited = new EditedValues();

        Assert.False(edited.IsRemembered);
        Assert.False(edited.Differ(new { Name = "Home" }));
    }

    [Fact]
    public void ZP040_a_changed_field_differs_and_a_value_set_back_does_not()
    {
        var tab = new Tab { Name = "Content", SortOrder = 1 };
        var edited = new EditedValues();
        edited.Remember(new { tab.Name, tab.SortOrder });

        tab.Name = "Main";
        Assert.True(edited.Differ(new { tab.Name, tab.SortOrder }));

        tab.Name = "Content";
        Assert.False(edited.Differ(new { tab.Name, tab.SortOrder }));
    }

    [Fact]
    public void ZP040_no_text_and_an_empty_text_are_the_same()
    {
        // A box bound to a value that was null gives "" once typed in and cleared
        var edited = new EditedValues();
        edited.Remember(new { Name = (string?)null, Values = new List<string?> { null } });

        Assert.False(edited.Differ(new { Name = "", Values = new List<string?> { "" } }));
        Assert.True(edited.Differ(new { Name = " ", Values = new List<string?> { "" } }));
    }

    [Fact]
    public void ZP040_a_change_inside_a_list_or_its_order_differs()
    {
        var properties = new List<PropertyType>
        {
            new() { Name = "Heading", SortOrder = 1 },
            new() { Name = "Body", SortOrder = 2 }
        };
        var edited = new EditedValues();
        edited.Remember(new { Properties = properties });

        // A row edited in place (a property editor's own row changes the shared object)
        properties[1].IsRequired = true;
        Assert.True(edited.Differ(new { Properties = properties }));
        properties[1].IsRequired = false;
        Assert.False(edited.Differ(new { Properties = properties }));

        properties.Reverse();
        Assert.True(edited.Differ(new { Properties = properties }));
    }

    [Fact]
    public void ZP040_a_save_starts_again_from_the_values_saved()
    {
        var model = new SettingsModel { SiteName = "Before" };
        var edited = new EditedValues();
        edited.Remember(new { model.SiteName });

        model.SiteName = "After";
        Assert.True(edited.Differ(new { model.SiteName }));

        edited.Remember(new { model.SiteName });
        Assert.False(edited.Differ(new { model.SiteName }));
    }

    [Fact]
    public void ZP040_values_that_refer_to_each_other_are_compared_without_looping()
    {
        var parent = new Node { Name = "Parent" };
        parent.Children.Add(new Node { Name = "Child", Parent = parent });
        var edited = new EditedValues();
        edited.Remember(parent);

        parent.Children[0].Name = "Renamed";
        Assert.True(edited.Differ(parent));
    }

    [Fact]
    public void ZP040_a_property_settings_component_differs_while_its_settings_are_not_the_ones_it_was_given()
    {
        // Any IContentPropertySettings<T>, a plugin's too: read through the interface
        var settings = new FakeSettings { SettingsModel = """{"MaxLength":10,"Placeholder":null}""" };
        settings.Settings = new LengthSettings { MaxLength = 10 };
        Assert.False(PropertySettingsChanges.Differ(settings, settings.SettingsModel));

        settings.Settings.MaxLength = 12;
        Assert.True(PropertySettingsChanges.Differ(settings, settings.SettingsModel));

        // None stored yet: a new model is what it was given
        var fresh = new FakeSettings { Settings = new LengthSettings() };
        Assert.False(PropertySettingsChanges.Differ(fresh, null));
        fresh.Settings.Placeholder = "Type here";
        Assert.True(PropertySettingsChanges.Differ(fresh, ""));

        // Not a settings component, or stored settings it cannot read: nothing to compare
        Assert.False(PropertySettingsChanges.Differ(new object(), "{}"));
        Assert.False(PropertySettingsChanges.Differ(null, "{}"));
        Assert.False(PropertySettingsChanges.Differ(settings, "not json"));
    }

    [Fact]
    public void ZP040_defaults_a_settings_component_fills_in_as_it_loads_are_no_change()
    {
        // The List editor's settings add an empty first row: an untouched panel closes without the question
        var list = new FakeSettings { SettingsModel = "", Settings = new LengthSettings { Placeholder = "first row" } };
        var loaded = PropertySettingsChanges.Snapshot(list);

        Assert.False(PropertySettingsChanges.Differ(list, list.SettingsModel, loaded));
        list.Settings.MaxLength = 3;
        Assert.True(PropertySettingsChanges.Differ(list, list.SettingsModel, loaded));
        Assert.Null(PropertySettingsChanges.Snapshot(new object()));
    }

    [Fact]
    public void ZP040_an_item_loading_after_another_has_nothing_to_lose_until_it_is_remembered()
    {
        // ZA-413: the page loads another type over the one shown; meanwhile nothing differs
        var edited = new EditedValues();
        edited.Remember(new { Name = "Blog" });
        edited.Forget();

        Assert.False(edited.IsRemembered);
        Assert.False(edited.Differ(new { Name = "Blog Post (half loaded)" }));
    }

    private sealed class LengthSettings
    {
        public int MaxLength { get; set; }
        public string? Placeholder { get; set; }
    }

    private sealed class FakeSettings : IContentPropertySettings<LengthSettings>
    {
        public EventCallback<string> ValueChanged { get; set; }
        public string? SettingsModel { get; set; }
        public LengthSettings Settings { get; set; } = new();
    }

    private sealed class SettingsModel
    {
        public string? SiteName { get; set; }
    }

    private sealed class Node
    {
        public string? Name { get; set; }
        public Node? Parent { get; set; }
        public List<Node> Children { get; } = [];
    }
}
