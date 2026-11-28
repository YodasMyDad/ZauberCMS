using ZauberCMS.Components.Admin.Shared;
using ZauberCMS.Components.Admin.StructureSection;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>What Phase 10w's audit found and fixed on the content type page (ZA-451, ZA-452, ZA-454, ZA-456).</summary>
public class ContentTypePageFixTests
{
    private static Task<string> RowAsync(PropertyType property, bool pageIsComposition) =>
        AdminRenderer.RenderAsync<PropertyEditor>(_ => { }, new Dictionary<string, object?>
        {
            [nameof(PropertyEditor.Property)] = property,
            [nameof(PropertyEditor.ContentProperty)] = new TextProperty(),
            [nameof(PropertyEditor.ContentTypeIsComposition)] = pageIsComposition
        });

    [Fact]
    public async Task ZA451_a_compositions_property_on_a_types_page_is_read_only()
    {
        var heading = new PropertyType { Name = "Heading", Alias = "heading", IsFromComposition = true };

        var onType = await RowAsync(heading, pageIsComposition: false);
        var onComposition = await RowAsync(heading, pageIsComposition: true);
        var own = await RowAsync(new PropertyType { Name = "Intro", Alias = "intro" }, pageIsComposition: false);

        // The type's save writes only its own properties: an edit here was dropped after "saved"
        Assert.Contains("readonly", onType);
        Assert.Contains("disabled", onType);
        Assert.DoesNotContain("readonly", onComposition);
        Assert.DoesNotContain("readonly", own);
        Assert.DoesNotContain("disabled", own);
    }

    [Fact]
    public void ZA452_a_property_added_with_the_System_tab_open_goes_on_the_first_other_tab()
    {
        var content = new Tab { Name = "Content", SortOrder = 1 };
        var seo = new Tab { Name = "SEO", SortOrder = 2 };
        var system = new Tab { Name = "System", SortOrder = 100, IsSystemTab = true };
        var tabs = new Dictionary<int, Tab> { [0] = content, [1] = seo, [2] = system };

        Assert.Equal((0, content), ContentTypeTabs.TabForNewProperty(tabs, 2));
        Assert.Equal((1, seo), ContentTypeTabs.TabForNewProperty(tabs, 1));
    }

    [Fact]
    public void ZA454_a_copied_content_type_gets_tab_and_property_ids_of_its_own()
    {
        var content = new Tab { Name = "Content", SortOrder = 1 };
        var heading = new PropertyType { Name = "Heading", TabId = content.Id, TabAlias = content.Alias };
        var copy = new ContentType { IsComposition = true, ContentProperties = [heading] };
        copy.Tabs.Add(content);
        var (oldTab, oldProperty, systemTab) = (content.Id, heading.Id, copy.Tabs.Single(t => t.IsSystemTab).Id);

        ContentTypeTabs.GiveNewIds(copy);

        Assert.NotEqual(oldProperty, heading.Id);
        Assert.NotEqual(oldTab, content.Id);
        Assert.Equal(content.Id, heading.TabId);
        Assert.Equal("content", heading.TabAlias);
        Assert.Equal(systemTab, copy.Tabs.Single(t => t.IsSystemTab).Id);
    }

    [Fact]
    public void ZA456_another_composition_for_one_taken_off_is_a_change()
    {
        var (a, b, c) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        Assert.True(ContentTypeTabs.CompositionsChanged([a, b], [a, c]));
        Assert.True(ContentTypeTabs.CompositionsChanged([a], [a, b]));
        Assert.False(ContentTypeTabs.CompositionsChanged([a, b], [b, a]));
    }
}
