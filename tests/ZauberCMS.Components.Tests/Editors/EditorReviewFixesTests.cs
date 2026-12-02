using System.Text.Json;
using Blazored.Modal.Services;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Dialogs;
using ZauberCMS.Components.Editors.Models;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Components.Trees;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Shared.Models;
using MediaType = ZauberCMS.Core.Media.Models.MediaType;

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

    // ZA-993 ---------------------------------------------------------------------------------------------------------

    // R6.6 moved the choosing into the grid panel: a folder opens on a click and is chosen only by its checkbox when the
    // property ticks Folder (MediaTreeWithUploadVisualStateTests.ZA993_…). The property hands the panel its types and
    // maximum, and writes what the panel chose, a folder too
    [Fact]
    public async Task ZA993_the_picker_hands_its_types_to_the_panel_and_writes_a_folder_chosen_there()
    {
        using var context = MediaFixture.Context();
        var panel = new MediaPickerPropertyVisualStateTests.RecordingPanels();
        var values = new List<string>();
        var cut = RenderMediaPicker(context, panel, values,
            new MediaPickerSettings { MaxAllowed = 3, AllowedMediaTypes = [MediaType.Folder, MediaType.Image] });

        cut.Find("button.zauber-picker-add").Click();
        var parameters = Assert.Single(panel.Opened).Parameters;
        Assert.Equal([MediaType.Folder, MediaType.Image],
            parameters.Get<List<MediaType>>(nameof(MediaTreeWithUpload.AllowedMediaTypes)));

        await cut.InvokeAsync(() => panel.Complete(0, ModalResult.Ok(new List<ZauberCMS.Core.Media.Models.Media> { MediaFixture.Folder })));
        cut.WaitForAssertion(() => Assert.Equal(MediaFixture.Ids(MediaFixture.Folder), Assert.Single(values)));
        Assert.Empty(context.Services.GetRequiredService<NotificationService>().Messages);
    }

    private static IRenderedComponent<CascadingValue<IModalService>> RenderMediaPicker(BunitContext context,
        MediaPickerPropertyVisualStateTests.RecordingPanels panel, List<string> values, MediaPickerSettings settings) =>
        context.Render<CascadingValue<IModalService>>(p => p
            .Add(c => c.Value, panel.Service)
            .Add(c => c.ChildContent, (RenderFragment)(builder =>
            {
                builder.OpenComponent<MediaPickerProperty>(0);
                builder.AddComponentParameter(1, nameof(MediaPickerProperty.Value), string.Empty);
                builder.AddComponentParameter(2, nameof(MediaPickerProperty.Settings), JsonSerializer.Serialize(settings));
                builder.AddComponentParameter(3, nameof(MediaPickerProperty.ValueChanged),
                    EventCallback.Factory.Create<string>(values, values.Add));
                builder.CloseComponent();
            })));

    // ZA-986 ---------------------------------------------------------------------------------------------------------

    // The noun agrees with the total it follows (D170): one form for a total of one, another for more
    [Fact]
    public void ZA986_the_character_counter_says_character_for_a_limit_of_one()
    {
        using var context = new AdminTestContext();
        var text = new EditorHost("Initial").Render<TextProperty>(context, string.Empty, """{"MaxLength":1}""");
        Assert.Equal("0 of 1 character", text.Find(".zauber-field-meta .zauber-visually-hidden").TextContent);

        var area = new EditorHost("Initial").Render<TextAreaProperty>(context, "A", """{"MaxLength":1}""");
        Assert.Equal("1 of 1 character", area.Find(".zauber-field-meta .zauber-visually-hidden").TextContent);
    }

    [Fact]
    public void ZA986_a_rating_of_one_star_says_star()
    {
        using var context = new AdminTestContext();
        var cut = new EditorHost("Client rating").Render<RatingProperty>(context, "1", """{"AmountOfStars":1}""", readOnly: true);
        Assert.Equal("1 of 1 star", cut.Find(".zauber-ro[role=img]").GetAttribute("aria-label"));
    }

    // Publish with descendants' progress (ContentEditor): the pages in all are the count, the page it is on the other
    // number; a page with nothing under it is "1 of 1 page"
    [Theory]
    [InlineData(1, 1, "1 of 1 page")]
    [InlineData(13, 4, "4 of 13 pages")]
    public void ZA986_the_publish_progress_says_page_for_one_page(int total, int current, string expected)
    {
        using var context = new AdminTestContext();
        var text = context.Services.GetRequiredService<IStringLocalizer<ZauberText>>();
        Assert.Equal(expected, text.Plural("content_publishDescendantsProgressValue", total, current).Value);
    }
}
