using Bunit;
using Microsoft.AspNetCore.Components;
using ZauberCMS.Components.Shared;

namespace ZauberCMS.Components.Tests.Shared;

/// <summary>
/// The footer's start slot (R5.2; UI-UX guide §6.1; mock-ups types/t04-c, t04-d): a panel's own destructive action sits
/// at the start of the footer, apart from Cancel and Save at its end. A breadcrumb, when there is one, wins.
/// </summary>
public class AdminFooterActionsTests
{
    private static readonly RenderFragment DeleteTab = builder =>
    {
        builder.OpenElement(0, "button");
        builder.AddAttribute(1, "type", "button");
        builder.AddContent(2, "Delete tab");
        builder.CloseElement();
    };

    [Fact]
    public void Start_content_renders_before_the_end_actions()
    {
        using var context = new AdminTestContext();
        var footer = context.Render<AdminFooterActions>(p => p
            .Add(f => f.StartContent, DeleteTab)
            .Add(f => f.Cancel, () => { })
            .Add(f => f.Save, () => { }));

        var start = footer.Find(".zauber-footer-actions > .zauber-footer-actions-start");
        Assert.Equal("Delete tab", start.TextContent.Trim());
        // A button's first face is its label (a Save shows its busy and done faces in the same cell, R3.3)
        var buttons = footer.FindAll(".zauber-footer-actions button");
        Assert.Equal(["Delete tab", "Cancel", "Save"],
            buttons.Select(b => (b.QuerySelector(".rz-button-text") ?? b).TextContent.Trim()));
        Assert.Empty(start.QuerySelectorAll(".zauber-footer-actions-end"));
    }

    [Fact]
    public void A_breadcrumb_takes_the_start_and_the_start_content_is_not_shown()
    {
        using var context = new AdminTestContext();
        RenderFragment crumbs = builder => builder.AddContent(0, "Structure");
        var footer = context.Render<AdminFooterActions>(p => p
            .Add(f => f.Breadcrumb, crumbs)
            .Add(f => f.StartContent, DeleteTab)
            .Add(f => f.Save, () => { }));

        Assert.Equal("Structure", footer.Find(".zauber-footer-actions-start").TextContent.Trim());
        Assert.DoesNotContain("Delete tab", footer.Markup, StringComparison.Ordinal);
    }
}
