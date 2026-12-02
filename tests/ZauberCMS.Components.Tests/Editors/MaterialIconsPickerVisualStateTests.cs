using Bunit;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Dialogs;
using ZauberCMS.Components.Tests.Admin;
using ZauberCMS.Components.Tests.Shared;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// The icon picker (E12, UI redesign R3.17; mock-ups <c>editors/e12-a</c>, <c>e12-b</c>; RV-34): one button that shows
/// the chosen icon with its name beside it, or "Choose an icon" before one is chosen; in error the button's danger
/// edge and the message; read-only the icon and its name as text. Its panel: search, an auto-fit grid of icons
/// outlined on hover and focus, Close.
/// </summary>
public class MaterialIconsPickerVisualStateTests
{
    [Fact]
    public void Default_one_button_shows_the_icon_named_by_what_it_does_and_the_icon()
    {
        using var context = new AdminTestContext();
        var host = EditorHost.Render<MaterialIconsPickerProperty>(context, "Card icon", "architecture");

        var button = host.Rendered.Find("button.zauber-icon-pick-button");
        Assert.Equal("Choose an icon. Current icon: architecture", button.GetAttribute("aria-label"));
        Assert.Equal("Choose an icon", button.GetAttribute("title"));
        Assert.Equal("dialog", button.GetAttribute("aria-haspopup"));
        Assert.Contains("architecture", button.TextContent);
        var name = host.Rendered.Find(".zauber-icon-pick-name");
        Assert.Equal("architecture", name.TextContent);
        Assert.Equal("true", name.GetAttribute("aria-hidden"));
        Assert.Single(host.Rendered.FindAll("button"));
    }

    [Fact]
    public void Focus_the_ring_and_accent_border_on_the_button()
    {
        // Focus is CSS: the rule the button's class hangs on (guide §4.8)
        var css = EditorPanelFixesTests.Source("Editors/MaterialIconsPickerProperty.razor.css");

        var focus = Rule(css, ".zauber-icon-pick-button:focus-visible");
        Assert.Contains("outline: var(--zauber-focus-width) solid var(--zauber-color-focus)", focus);
        Assert.Contains("outline-offset: var(--zauber-focus-offset)", focus);
        Assert.Contains("border-color: var(--zauber-color-focus)", focus);
    }

    [Fact]
    public void Empty_the_button_says_what_it_does()
    {
        using var context = new AdminTestContext();
        var host = EditorHost.Render<MaterialIconsPickerProperty>(context, "Card icon");

        var button = host.Rendered.Find("button");
        Assert.Contains("Choose an icon", button.TextContent);
        Assert.Contains("rz-variant-outlined", button.ClassList);
        Assert.Equal("dialog", button.GetAttribute("aria-haspopup"));
        Assert.DoesNotContain("zauber-invalid-edge", button.ClassList);
    }

    [Fact]
    public void Error_the_buttons_danger_edge_and_the_message_tied_to_it()
    {
        using var context = new AdminTestContext();
        var host = EditorHost.Render<MaterialIconsPickerProperty>(context, "Card icon", invalid: true);

        var button = host.Rendered.Find("button");
        Assert.Contains("zauber-invalid-edge", button.ClassList);
        Assert.Equal(host.MessageId, button.GetAttribute("aria-describedby"));
        // A button has no aria-invalid (guide §6.2): the edge and the description say it
        Assert.Null(button.GetAttribute("aria-invalid"));
        Assert.Equal("true", host.Group.GetAttribute("data-zauber-invalid"));
    }

    [Fact]
    public void Read_only_the_icon_and_its_name_as_text()
    {
        using var context = new AdminTestContext();
        var host = EditorHost.Render<MaterialIconsPickerProperty>(context, "Card icon", "architecture", readOnly: true);

        var text = host.Rendered.Find(".zauber-ro.zauber-icon-pick-ro");
        Assert.Equal("img", text.GetAttribute("role"));
        Assert.Equal("architecture", text.GetAttribute("aria-label"));
        Assert.Equal("architecture", text.QuerySelector(".zauber-icon-pick-name")!.TextContent);
        Assert.Empty(host.Rendered.FindAll("button"));
    }

    [Fact]
    public void The_panel_searches_a_grid_of_icons_and_closes()
    {
        using var context = new AdminTestContext();
        var panel = context.Render<ListMaterialIconsDialog>();

        var search = panel.Find(".zauber-icon-search input");
        Assert.Equal("Search icons", search.GetAttribute("aria-label"));
        Assert.Null(search.GetAttribute("placeholder"));
        Assert.Equal(ListMaterialIconsDialog.PageSize, panel.FindAll(".zauber-icon-grid > button.zauber-icon-choice").Count);

        search.Input("arch");
        var names = panel.FindAll(".zauber-icon-choice-name").Select(n => n.TextContent).ToList();
        Assert.Contains("archive", names);
        Assert.Contains("architecture", names);
        Assert.Contains("icons found", panel.Find("[role=status]").TextContent);

        // Close only: one click chooses, there is nothing to save
        var footer = panel.Find(".zauber-footer-actions");
        var close = Assert.Single(footer.QuerySelectorAll("button"));
        Assert.Equal("Close", close.TextContent.Trim());
        Assert.Contains("rz-variant-outlined", close.ClassList);

        // The grid fits as many columns as there is room for; each icon outlined on hover and on keyboard focus
        var css = EditorPanelFixesTests.Source("Editors/Dialogs/ListMaterialIconsDialog.razor.css");
        Assert.Contains("repeat(auto-fill", Rule(css, ".zauber-icon-grid"));
        Assert.Contains("border-color: var(--zauber-color-border-control)", Rule(css, ".zauber-icon-choice:hover"));
        Assert.Contains("outline: var(--zauber-focus-width) solid var(--zauber-color-focus)", Rule(css, ".zauber-icon-choice:focus-visible"));
    }

    // The declarations of the rule whose selector is exactly selector
    internal static string Rule(string css, string selector)
    {
        var start = css.IndexOf(selector + " {", StringComparison.Ordinal);
        Assert.True(start >= 0, $"No rule {selector}");
        return css[start..css.IndexOf('}', start)];
    }
}
