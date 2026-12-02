using Bunit;
using ZauberCMS.Components.Admin.StructureSection.Dialogs;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// Move to another tab (R5.2; mock-up types/t04-b). ZA-1063: the role page opens it with the tabs only, so it says no
/// sentence with blanks in it and chooses nothing for the property, whose own tab it does not know; Move waits.
/// </summary>
public class ChangeTabTests
{
    private static readonly Tab Content = new() { Name = "Content", SortOrder = 1 };
    private static readonly Tab Media = new() { Name = "Media", SortOrder = 2 };

    [Fact]
    public void ZA1063_without_its_tab_said_nothing_is_chosen_and_there_is_no_lede()
    {
        using var context = new AdminTestContext();
        var panel = context.Render<ChangeTab>(p => p.Add(c => c.Tabs, [Content, Media]));

        Assert.Empty(panel.FindAll(".zauber-change-tab-lede"));
        Assert.Empty(panel.FindAll("[aria-selected=true]"));
        Assert.Empty(panel.FindAll(".zauber-change-tab-current"));
        var move = panel.Find("button[type=submit]");
        Assert.True(move.HasAttribute("disabled") || move.GetAttribute("aria-disabled") == "true");
    }

    [Fact]
    public void With_its_tab_said_that_one_is_marked_and_the_next_is_chosen()
    {
        using var context = new AdminTestContext();
        var panel = context.Render<ChangeTab>(p => p
            .Add(c => c.Tabs, [Content, Media])
            .Add(c => c.CurrentTabAlias, Content.Alias)
            .Add(c => c.PropertyName, "Author")
            .Add(c => c.TypeName, "Article"));

        Assert.Equal("Move Author to another tab on Article. Its value is kept.",
            panel.Find(".zauber-change-tab-lede").TextContent.Trim());
        Assert.Equal("current tab", panel.Find(".zauber-change-tab-current").TextContent.Trim());
        Assert.Contains("Media", panel.Find("[aria-selected=true]").TextContent, StringComparison.Ordinal);
    }
}
