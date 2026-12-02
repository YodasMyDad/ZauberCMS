using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using ZauberCMS.Components.Editors.Dialogs;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// The P3 review's editor fixes (UI programme, `ui-p3v`): a read-only navigation item's "Open in new window" as text
/// (ZA-992), a folder clicked in the media picker's panel (ZA-993), and the "N of M things" sentences read with their
/// plural forms (ZA-986). Each failed before its fix.
/// </summary>
public class EditorReviewFixesTests
{
    // ZA-992 ---------------------------------------------------------------------------------------------------------

    // Read-only (a page in the recycle bin), the item's values are text (guide §6.2, RV-199), "Open in new window" too:
    // "On" or "Off" in a read-only box named by its row and described by its help, as SwitchProperty's; no switch
    [Theory]
    [InlineData(true, "On")]
    [InlineData(false, "Off")]
    public void ZA992_a_read_only_item_shows_open_in_new_window_as_text(bool openInNewWindow, string shown)
    {
        using var context = new AdminTestContext();
        var cut = context.Render<NavigationItemEditor>(p => p
            .Add(c => c.ReadOnly, true)
            .Add(c => c.NavigationItem, new NavigationItem { Name = "Projects", Url = "/projects", OpenInNewWindow = openInNewWindow }));

        Assert.Empty(cut.FindAll(".rz-switch"));
        var box = cut.Find("#navigationItemOpenInNewWindow");
        Assert.Contains("zauber-ro", box.ClassList);
        Assert.Equal(shown, box.TextContent.Trim());
        Assert.Equal("textbox", box.GetAttribute("role"));
        Assert.Equal("true", box.GetAttribute("aria-readonly"));
        Assert.Equal("Open in new window", cut.Find($"#{box.GetAttribute("aria-labelledby")}").TextContent.Trim());
        Assert.Equal(context.Services.GetRequiredService<IStringLocalizer<ZauberText>>()["editorDialogs_openInNewWindowDescription"].Value,
            cut.Find($"#{box.GetAttribute("aria-describedby")}").TextContent.Trim());
        // No label points at a control that isn't there
        Assert.Empty(cut.FindAll("label[for=navigationItemOpenInNewWindow]"));
    }

    // Editable, it is still the switch
    [Fact]
    public void ZA992_an_editable_item_keeps_the_switch()
    {
        using var context = new AdminTestContext();
        var cut = context.Render<NavigationItemEditor>(p => p
            .Add(c => c.NavigationItem, new NavigationItem { Name = "Projects", Url = "/projects", OpenInNewWindow = true }));

        Assert.Single(cut.FindAll(".rz-switch"));
        Assert.Empty(cut.FindAll("div#navigationItemOpenInNewWindow.zauber-ro"));
    }
}
