using System.Text.Json;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Tests.Accessibility;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Validation;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// The custom component picker (E13, UI redesign R3.17; mock-up <c>editors/e13-a</c>): a multiple drop-down with chips
/// and Clear of the site's <see cref="ICustomContentComponent"/>s by name; in error the 2px danger edge (aria-invalid,
/// which a combo box has) and the message; read-only the choices as text, never chips (Radzen keeps their remove
/// buttons under ReadOnly). These tests set the assemblies discovery scans, so they run on their own.
/// </summary>
[Collection(ScannedAssembliesCollection.Name)]
public class CustomComponentPickerVisualStateTests
{
    private static readonly string Chosen =
        JsonSerializer.Serialize(new[] { typeof(SidebarContactForm).FullName, typeof(SidebarOfficeMap).FullName });

    [Fact]
    public void Default_the_chosen_components_as_chips_named_by_the_property() => WithProbes(context =>
    {
        var host = EditorHost.Render<CustomComponentPicker>(context, "Sidebar", Chosen);

        var list = host.Rendered.Find(".rz-dropdown");
        Assert.Contains("aria-label=\"Sidebar\"", host.Rendered.Markup);
        Assert.Equal(["Contact form", "Office map"], list.QuerySelectorAll(".rz-chip-text").Select(c => c.TextContent.Trim()));
        Assert.Null(list.GetAttribute("aria-invalid"));
    });

    [Fact]
    public void Error_the_danger_edge_and_the_message_tied_to_the_box() => WithProbes(context =>
    {
        var host = EditorHost.Render<CustomComponentPicker>(context, "Sidebar", invalid: true);

        // The theme draws the 2px danger edge on a drop-down with aria-invalid (zauber-theme.css)
        var list = host.Rendered.Find(".rz-dropdown[aria-invalid=true]");
        Assert.Equal(host.MessageId, list.GetAttribute("aria-describedby"));
        Assert.Contains(host.Message, host.Rendered.Find(".zauber-field-message").TextContent);
        Assert.Equal("true", host.Group.GetAttribute("data-zauber-invalid"));
    });

    [Fact]
    public void Read_only_the_choices_as_text() => WithProbes(context =>
    {
        var host = EditorHost.Render<CustomComponentPicker>(context, "Sidebar", Chosen, readOnly: true);

        Assert.Equal("Contact form, Office map", host.Rendered.Find(".zauber-ro").TextContent);
        Assert.Empty(host.Rendered.FindAll(".rz-dropdown"));
        Assert.Empty(host.Rendered.FindAll("button"));
    });

    // Bug (ZA-868): with its last component removed (its chip's remove, or Clear) the picker stored "[]", which the
    // page's required check took for a value
    [Theory]
    [InlineData(".rz-chip button")]
    [InlineData(".rz-dropdown-clear-icon")]
    public void ZA868_a_required_picker_whose_last_component_is_removed_is_refused(string remove) => WithProbes(context =>
    {
        var host = EditorHost.Render<CustomComponentPicker>(context, "Sidebar",
            JsonSerializer.Serialize(new[] { typeof(SidebarContactForm).FullName }));

        host.Rendered.Find(remove).Click();

        var sent = host.Changes[^1];
        Assert.True(PropertyPatterns.IsMissing(
            new PropertyType { ComponentAlias = "ZauberCMS.CustomComponentPicker", IsRequired = true }, sent), sent);
    });

    private static void WithProbes(Action<AdminTestContext> test)
    {
        var previous = AssemblyManager.Assemblies.ToArray();
        AssemblyManager.SetAssemblies([typeof(SidebarContactForm).Assembly]);
        ExtensionManager.ClearCaches();
        try
        {
            using var context = new AdminTestContext();
            context.Services.AddSingleton<ExtensionManager>();
            test(context);
        }
        finally
        {
            AssemblyManager.SetAssemblies(previous);
            ExtensionManager.ClearCaches();
        }
    }
}

/// <summary>A component an editor can pick (<see cref="CustomComponentPickerVisualStateTests"/>).</summary>
public sealed class SidebarContactForm : ComponentBase, ICustomContentComponent
{
    public string Name => "Contact form";

    [Parameter] public Guid ContentId { get; set; }
}

/// <summary>A component an editor can pick (<see cref="CustomComponentPickerVisualStateTests"/>).</summary>
public sealed class SidebarOfficeMap : ComponentBase, ICustomContentComponent
{
    public string Name => "Office map";

    [Parameter] public Guid ContentId { get; set; }
}
