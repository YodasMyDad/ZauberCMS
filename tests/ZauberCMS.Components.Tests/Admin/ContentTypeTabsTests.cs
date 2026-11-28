using ZauberCMS.Components.Admin.StructureSection;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// ZA-383: a property added on a tab that came with a composition was moved to another tab of the type when the type
/// was saved ("1 orphaned property was reassigned to a tab"). It belongs to the type on a tab of that name of its own,
/// as Umbraco's document type editor keeps it (Roadmap D275).
/// </summary>
public class ContentTypeTabsTests
{
    [Fact]
    public void ZA383_a_property_added_on_a_compositions_tab_stays_on_a_tab_of_that_name_of_the_types_own()
    {
        var (type, compositionTab) = ContactUs();
        var intro = new PropertyType { Name = "Intro", TabId = compositionTab.Id, TabAlias = compositionTab.Alias };

        var (reassigned, _) = ContentTypeTabs.AssignTabs(type, [intro], [compositionTab]);

        Assert.Equal(0, reassigned);
        var own = Assert.Single(type.Tabs, t => t.Alias == "content");
        Assert.NotEqual(compositionTab.Id, own.Id);
        Assert.False(own.IsCompositionTab);
        Assert.False(own.IsSystemTab);
        Assert.Equal("Content", own.Name);
        Assert.Equal(compositionTab.SortOrder, own.SortOrder);
        Assert.Equal(own.Id, intro.TabId);
        Assert.Equal("content", intro.TabAlias);
    }

    [Fact]
    public void ZA383_two_properties_on_a_compositions_tab_share_one_tab_of_the_types_own()
    {
        var (type, compositionTab) = ContactUs();
        var intro = new PropertyType { Name = "Intro", TabId = compositionTab.Id, TabAlias = compositionTab.Alias };
        var outro = new PropertyType { Name = "Outro", TabId = compositionTab.Id, TabAlias = compositionTab.Alias };

        ContentTypeTabs.AssignTabs(type, [intro, outro], [compositionTab]);
        // Saved again: the tab is the type's own now, nothing moves
        var (again, _) = ContentTypeTabs.AssignTabs(type, [intro, outro], [compositionTab]);

        var own = Assert.Single(type.Tabs, t => t.Alias == "content");
        Assert.Equal(own.Id, intro.TabId);
        Assert.Equal(own.Id, outro.TabId);
        Assert.Equal(0, again);
        Assert.Equal(3, type.Tabs.Count);
    }

    [Fact]
    public void A_property_whose_tab_is_gone_still_goes_to_the_first_own_tab()
    {
        var (type, compositionTab) = ContactUs();
        var form = type.Tabs.Single(t => t.Name == "Form");
        var lost = new PropertyType { Name = "Lost", TabId = Guid.NewGuid(), TabAlias = "deleted-tab" };

        var (reassigned, fromTabs) = ContentTypeTabs.AssignTabs(type, [lost], [compositionTab]);

        Assert.Equal((1, 1), (reassigned, fromTabs));
        Assert.Equal(form.Id, lost.TabId);
        Assert.Equal("form", lost.TabAlias);
        Assert.DoesNotContain(type.Tabs, t => t.Alias == "content");
    }

    [Fact]
    public void A_property_on_an_own_tab_is_left_where_it_is()
    {
        var (type, compositionTab) = ContactUs();
        var form = type.Tabs.Single(t => t.Name == "Form");
        var email = new PropertyType { Name = "Email", TabId = form.Id, TabAlias = form.Alias };

        var (reassigned, _) = ContentTypeTabs.AssignTabs(type, [email], [compositionTab]);

        Assert.Equal(0, reassigned);
        Assert.Equal(form.Id, email.TabId);
        Assert.Equal(2, type.Tabs.Count);
    }

    // The sample site's Contact Us: a tab of its own ("Form") and a composition with a "Content" tab
    private static (ContentType Type, Tab CompositionTab) ContactUs()
    {
        var type = new ContentType { Name = "Contact Us" };
        type.Tabs.Add(new Tab { Name = "Form", SortOrder = 2 });
        return (type, new Tab { Name = "Content", SortOrder = 1, IsCompositionTab = true });
    }
}
