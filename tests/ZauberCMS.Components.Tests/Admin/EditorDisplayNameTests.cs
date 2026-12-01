using Bunit;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.Admin.Shared;
using ZauberCMS.Components.Admin.StructureSection.Dialogs;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Tests.Accessibility;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// One display name per editor (Roadmap R1.9): the type editor's editor picker (<c>ListContentTypeProperties</c>) and a
/// property row's editor chip (<c>PropertyEditor</c>) both show the editor's <see cref="IContentProperty.Name"/>, in
/// ZauberCMS's text ("Text box", "Text area": the R1.8 copy pass). These tests set the assemblies discovery scans (a
/// static list), so they run on their own.
/// </summary>
[Collection(ScannedAssembliesCollection.Name)]
public class EditorDisplayNameTests
{
    [Fact]
    public void Picker_and_property_row_show_the_same_editor_name()
    {
        var previous = AssemblyManager.Assemblies.ToArray();
        AssemblyManager.SetAssemblies([typeof(TextProperty).Assembly]);
        try
        {
            using var context = new AdminTestContext();
            context.Services.AddSingleton<ExtensionManager>();

            var picker = context.Render<ListContentTypeProperties>();
            var pickerNames = picker.FindAll(".zauber-item-chooser-name").Select(n => n.TextContent.Trim()).ToList();

            // Each editor on a property row, as the content type and role pages give it (their own GetInstances)
            var editors = context.Services.GetRequiredService<ExtensionManager>().GetInstances<IContentProperty>(true);
            var rowNames = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var (component, editor) in editors)
            {
                var row = context.Render<PropertyEditor>(p => p
                    .Add(e => e.Property, new PropertyType { Name = "Title", Alias = "title", Component = component })
                    .Add(e => e.ContentProperty, editor)
                    .Add(e => e.SlugHelper, new SlugHelper())
                    .Add(e => e.OnSortUp, _ => { })
                    .Add(e => e.OnSortDown, _ => { })
                    .Add(e => e.OnDelete, _ => { })
                    .Add(e => e.OnChangeTab, _ => { })
                    .Add(e => e.OnSettings, _ => { }));
                rowNames[component] = row.Find(".zauber-property-card .zauber-label").TextContent.Trim();
            }

            Assert.NotEmpty(pickerNames);
            Assert.Equal(pickerNames.Order(StringComparer.Ordinal), rowNames.Values.Order(StringComparer.Ordinal));
            Assert.Equal("Text box", rowNames[typeof(TextProperty).FullName!]);
            Assert.Equal("Text area", rowNames[typeof(TextAreaProperty).FullName!]);
            Assert.Contains("Text box", pickerNames);
            Assert.Contains("Text area", pickerNames);
        }
        finally
        {
            AssemblyManager.SetAssemblies(previous);
        }
    }
}
