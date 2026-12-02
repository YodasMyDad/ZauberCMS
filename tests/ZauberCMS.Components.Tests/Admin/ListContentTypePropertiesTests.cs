using Bunit;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.Admin.StructureSection.Dialogs;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Tests.Accessibility;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Plugins;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// The type editor's editor picker (UI redesign R5.4, R5.14; mock-ups <c>types/t02-a</c>, <c>t02-b</c>; RV-10,
/// RV-38): every editor in a group by its category, groups and editors in name order under plain headings with no
/// counts; the search filters by name across every group, a group with no match left goes, and the status line says
/// how many match. These tests set the assemblies discovery scans (a static list), so they run on their own.
/// </summary>
[Collection(ScannedAssembliesCollection.Name)]
public class ListContentTypePropertiesTests
{
    [Fact]
    public void Editors_are_grouped_by_category_and_search_spans_groups()
    {
        var previous = AssemblyManager.Assemblies.ToArray();
        AssemblyManager.SetAssemblies([typeof(TextProperty).Assembly]);
        try
        {
            using var context = new AdminTestContext();
            context.Services.AddSingleton<ExtensionManager>();
            var picker = context.Render<ListContentTypeProperties>();

            // RV-10's groups, in name order, under plain headings (no counts)
            Assert.Equal(["Common", "Lists", "Media", "Pickers", "Rich content", "Structure"], Headings(picker));
            Assert.Equal(["Numeric text field", "Rating", "SEO", "Tags", "Text area", "Text box", "True/false"],
                Group(picker, "Common"));
            Assert.Equal(["Checkbox list", "Dropdown list", "Radio button list", "Simple dictionary manager", "Simple list manager"],
                Group(picker, "Lists"));
            Assert.Equal(["Image cropper", "Media picker"], Group(picker, "Media"));
            Assert.Equal(["Block list", "Navigation tree"], Group(picker, "Structure"));
            Assert.Equal(5, Group(picker, "Rich content").Count);
            Assert.Equal(8, Group(picker, "Pickers").Count);

            // Each group a section named by its heading; the groups one group named for a screen reader
            var groups = picker.Find(".zauber-item-chooser-groups");
            Assert.Equal("group", groups.GetAttribute("role"));
            Assert.Equal("Property editors", groups.GetAttribute("aria-label"));
            foreach (var section in picker.FindAll("section.zauber-item-chooser-group"))
            {
                var heading = section.QuerySelector("h3")!;
                Assert.Equal(heading.Id, section.GetAttribute("aria-labelledby"));
            }

            // Nothing typed: the status line is empty (no count line)
            Assert.Equal(string.Empty, picker.Find("[role=status]").TextContent.Trim());

            // "picker" matches names in two groups; True/false, whose description says "picker", is not a name match
            picker.Find("input[type=search]").Input("picker");
            Assert.Equal(["Media", "Pickers"], Headings(picker));
            Assert.Equal(["Media picker"], Group(picker, "Media"));
            Assert.Equal(8, Group(picker, "Pickers").Count);
            Assert.Equal("9 items match.", picker.Find("[role=status]").TextContent.Trim());

            picker.Find("input[type=search]").Input("nothing like it");
            Assert.Empty(Headings(picker));
            Assert.Equal("Nothing matches the search.", picker.Find("[role=status]").TextContent.Trim());
        }
        finally
        {
            AssemblyManager.SetAssemblies(previous);
        }
    }

    private static List<string> Headings(IRenderedComponent<ListContentTypeProperties> picker) =>
        picker.FindAll("h3.zauber-item-chooser-heading").Select(h => h.TextContent.Trim()).ToList();

    private static List<string> Group(IRenderedComponent<ListContentTypeProperties> picker, string heading) =>
        picker.FindAll("section.zauber-item-chooser-group")
            .Single(s => s.QuerySelector("h3")!.TextContent.Trim() == heading)
            .QuerySelectorAll(".zauber-item-chooser-name").Select(n => n.TextContent.Trim()).ToList();
}
