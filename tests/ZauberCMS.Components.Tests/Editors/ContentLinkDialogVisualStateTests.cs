using Blazored.Modal;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Radzen.Blazor;
using ZauberCMS.Components.Editors.Dialogs;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.RTE.Models;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// The link panel (E10, UI redesign R3.17, R3.18; mock-ups <c>editors/e10-a</c>, <c>e10-b</c>, <c>e07-d</c>): an existing
/// link opens on Manual, its fields in one card, its main button "Update"; leaving Manual for Content with an address
/// typed asks first with our confirm ("Switch to Content?"), replacing the browser's <c>window.confirm</c>. A new link's
/// Content tab and its "Add" are the E2E <c>RichTextTests</c>'.
/// </summary>
public class ContentLinkDialogVisualStateTests
{
    [Fact]
    public async Task An_existing_link_opens_on_Manual_in_one_card_and_its_button_says_Update()
    {
        await using var context = new AdminTestContext();
        var panel = RenderPanel(context);

        Assert.Equal("Manual", panel.Find(".zauber-link-type .rz-state-active").TextContent.Trim());
        var card = panel.Find(".rz-card.zauber-box.zauber-tabcard");
        Assert.Equal(5, card.QuerySelectorAll(".zauber-prop").Length);
        Assert.Equal("/studio/careers", panel.Find("input[name=contentLinkUrl]").GetAttribute("value"));
        var main = panel.Find(".zauber-footer-actions button[type=submit]");
        Assert.Equal("Update", Face(main));
        Assert.Contains("rz-primary", main.ClassList);
        Assert.Equal(["Cancel", "Update"], panel.FindAll(".zauber-footer-actions button").Select(Face));
    }

    // A button's text; a state button's idle face (it also holds its busy and success faces)
    private static string Face(AngleSharp.Dom.IElement button) =>
        (button.QuerySelector(".zauber-btn-face") ?? button).TextContent.Trim();

    [Fact]
    public async Task Switching_to_Content_after_typing_asks_first_and_Cancel_keeps_Manual()
    {
        await using var context = new AdminTestContext();
        var dialogs = context.Render<RadzenDialog>();
        var panel = RenderPanel(context);

        // Content, with the address and text of the link on the Manual tab
        // Not awaited: the click's handler waits for the answer
        var switching = panel.Find(".zauber-link-type [role=radio]:first-child").ClickAsync(new());

        var confirm = dialogs.WaitForElement(".rz-dialog.zauber-dlg");
        Assert.Equal("Switch to Content?", confirm.QuerySelector("h2")!.TextContent.Trim());
        Assert.Contains("The URL and link text you typed are cleared.", confirm.TextContent);
        var buttons = confirm.QuerySelectorAll(".zauber-dlg-buttons button, .btns button, button.rz-button")
            .Where(b => b.TextContent.Trim().Length > 0).ToList();
        Assert.Equal(["Cancel", "Switch to Content"], buttons.Select(b => b.TextContent.Trim()));
        // Nothing is lost for good: the verb is not red (guide §6.1), its lead the information tone
        Assert.Contains("rz-primary", buttons[1].ClassList);
        Assert.Contains("is-info", confirm.QuerySelector(".zauber-dlg-lead")!.ClassList);

        // Cancel: Manual stays, with what was typed
        await buttons[0].ClickAsync(new());
        await switching;
        dialogs.WaitForAssertion(() => Assert.Empty(dialogs.FindAll(".rz-dialog.zauber-dlg")));
        Assert.Equal("Manual", panel.Find(".zauber-link-type .rz-state-active").TextContent.Trim());
        Assert.Equal("/studio/careers", panel.Find("input[name=contentLinkUrl]").GetAttribute("value"));
    }

    private static IRenderedComponent<CascadingValue<BlazoredModalInstance>> RenderPanel(AdminTestContext context) =>
        context.Render<CascadingValue<BlazoredModalInstance>>(p => p
            .Add(x => x.Value, new BlazoredModalInstance())
            .Add(x => x.ChildContent, (RenderFragment)(builder =>
            {
                builder.OpenComponent<ContentLinkDialog>(0);
                builder.AddComponentParameter(1, nameof(ContentLinkDialog.ExistingLink),
                    new LinkInfo("/studio/careers", "join the studio", null, null));
                builder.CloseComponent();
            })));
}
