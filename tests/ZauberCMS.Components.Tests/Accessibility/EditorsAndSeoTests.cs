using System.Text.RegularExpressions;
using Blazored.Modal.Services;
using Microsoft.Extensions.DependencyInjection;
using Radzen;
using ZauberCMS.Components.Admin;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Models;
using ZauberCMS.Components.Editors.Settings;
using ZauberCMS.Components.Seo;
using ZauberCMS.Components.Seo.Dialogs;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Media.Services;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Accessibility;

/// <summary>
/// The property editors, their settings screens and the SEO screens say what each control is called (Roadmap
/// D150–D153): an editor's single input is named by its property, a label names the input it is for, Radzen's
/// drop-downs and numerics are given their names (Radzen names them by the chosen text or by their Name), and the
/// Open Graph image picker takes only an image (ZA-263).
/// </summary>
public class EditorsAndSeoTests
{
    [Fact]
    public void ZA263_the_open_graph_image_picker_takes_one_image_and_no_other_media()
    {
        // What the SEO editor gives its media picker, read as the picker reads it
        var settings = SeoProperty.OpenGraphImagePickerSettings.FromJson<MediaPickerSettings>();

        Assert.Equal(1, settings.MaxAllowed);
        Assert.Equal(MediaType.Image, Assert.Single(settings.AllowedMediaTypes!));
    }

    [Fact]
    public async Task ZA261_the_redirect_panels_domain_list_is_named_Domain_not_by_its_value()
    {
        var html = await AdminRenderer.RenderAsync<AddEditRedirect>(services =>
        {
            AddScreenServices(services);
            services.AddSingleton(Fake<IContentService>.Create((method, _) => method.Name switch
            {
                nameof(IContentService.QueryDomainAsync) => Task.FromResult(new PaginatedList<Domain>()),
                _ => throw new InvalidOperationException($"{method.Name} was not expected")
            }));
        });

        var domainList = TagWith(html, "role=\"combobox\"");
        Assert.Contains("aria-label=\"Domain\"", domainList);
        Assert.DoesNotContain(Guid.Empty.ToString(), domainList);
        AssertEveryFieldIsNamed(html);
        Assert.Contains("for=\"redirectFromUrl\"", html);
        Assert.Contains("for=\"redirectIsPermanent\"", html);
    }

    [Fact]
    public async Task ZA261_R75_the_page_checkers_address_box_is_labelled_and_described_by_its_help()
    {
        var html = await AdminRenderer.RenderAsync<SeoChecker>(AddScreenServices);

        // A labelled row with its help (p23-a; guide §6.2: a placeholder is not a label): the box is named by its
        // label and described by the help, and has no placeholder
        var id = Regex.Match(html, "<label[^>]*for=\"(?<id>seoChecker[0-9a-f]{32}-address)\"[^>]*>Page address").Groups["id"].Value;
        Assert.NotEmpty(id);
        var address = TagWith(html, $"id=\"{id}\"");
        Assert.StartsWith("<input", address);
        Assert.Contains($"aria-describedby=\"{id}-help\"", address);
        Assert.Contains($"id=\"{id}-help\">The full address, starting with https://", html);
        Assert.DoesNotContain("placeholder=", address);
        Assert.Contains("inputmode=\"url\"", address);
    }

    [Fact]
    public async Task The_seo_editors_fields_are_named_by_their_labels_and_described_by_their_help()
    {
        var html = await RenderInHostAsync(typeof(SeoProperty), "SEO", string.Empty);

        AssertEveryFieldIsNamed(html);
        // The ids carry the editor's own prefix (seo + a Guid): two SEO editors on a page do not share them
        var prefix = Regex.Match(html, "id=\"(?<prefix>seo[0-9a-f]{32})PageTitle\"").Groups["prefix"].Value;
        Assert.NotEmpty(prefix);
        var title = TagWith(html, $"id=\"{prefix}PageTitle\"");
        Assert.Contains($"aria-describedby=\"{prefix}PageTitleDescription\"", title);
        Assert.Contains($"id=\"{prefix}PageTitleDescription\"", html);
        Assert.Contains($"for=\"{prefix}MetaDescription\"", html);
    }

    [Fact]
    public async Task A_single_input_editor_is_named_by_its_property_and_described_by_its_limit()
    {
        var html = await RenderInHostAsync(typeof(TextProperty), "Page heading", """{"MaxLength":60}""");

        var input = Regex.Match(html, "<input [^>]*>").Value;
        Assert.Contains("aria-label=\"Page heading\"", input);
        var hint = Regex.Match(input, "aria-describedby=\"(?<id>[^\"]+)\"");
        Assert.True(hint.Success, "The length limit does not describe the input");
        // The counter under the box, "0 / 60" (R3.17), in place of "Max length: 60"
        Assert.Contains($"id=\"{hint.Groups["id"].Value}\"><span aria-hidden=\"true\">0 / 60</span>", html);
    }

    [Fact]
    public async Task A_drop_down_editor_is_named_by_its_property_not_by_its_chosen_text()
    {
        var html = await RenderInHostAsync(typeof(DropdownListProperty), "Colours",
            """{"Items":[{"Name":"Red","Value":"red"}],"MaxAmount":2}""");

        var list = TagWith(html, "role=\"combobox\"");
        Assert.Contains("aria-label=\"Colours\"", list);
        var hint = Regex.Match(list, "aria-describedby=\"(?<id>[^\"]+)\"");
        Assert.True(hint.Success, "The most a page may pick does not describe the list");
        Assert.Contains($"id=\"{hint.Groups["id"].Value}\"", html);
    }

    // ZA-536: the checkbox list's "most allowed" line was not tied to the list, as the drop-down's is
    [Fact]
    public async Task ZA536_the_checkbox_list_is_described_by_the_most_it_may_pick()
    {
        var html = await RenderInHostAsync(typeof(CheckboxListProperty), "Options",
            """{"Items":[{"Name":"One","Value":"1"}],"MaxAmount":2}""");

        var list = TagWith(html, "class=\"rz-listbox ");
        Assert.Contains("aria-label=\"Options\"", list);
        var hint = Regex.Match(list, "aria-describedby=\"(?<id>[^\"]+)\"");
        Assert.True(hint.Success, "The most a page may pick does not describe the list");
        Assert.Contains($"id=\"{hint.Groups["id"].Value}\"", html);
    }

    [Fact]
    public async Task A_drop_down_editor_used_on_its_own_still_has_a_name()
    {
        var html = await AdminRenderer.RenderAsync<DropdownListProperty>(AddScreenServices,
            new Dictionary<string, object?>
            {
                [nameof(DropdownListProperty.Settings)] = """{"Items":[{"Name":"Red","Value":"red"}]}"""
            });

        Assert.Contains("aria-label=\"Select items\"", TagWith(html, "role=\"combobox\""));
    }

    [Fact]
    public async Task Each_theme_colour_is_a_button_named_by_its_value_and_pressed_when_it_is_chosen()
    {
        var html = await RenderInHostAsync(typeof(ColourThemePickerProperty), "Theme",
            """{"HexColours":["#ff0000","#00ff00"]}""", value: "#00ff00");

        var red = TagWith(html, "aria-label=\"#ff0000\"");
        var green = TagWith(html, "aria-label=\"#00ff00\"");
        Assert.StartsWith("<button type=\"button\"", red);
        Assert.Contains("aria-pressed=\"false\"", red);
        Assert.Contains("aria-pressed=\"true\"", green);
    }

    [Fact]
    public async Task The_icon_pickers_button_says_what_it_does_and_the_chosen_icon_is_named()
    {
        var html = await RenderInHostAsync(typeof(MaterialIconsPickerProperty), "Icon", string.Empty, value: "home");

        // One button that shows the chosen icon (R3.17, editors/e12-a): named by what it does and the icon it shows
        var button = Regex.Match(html, "<button [^>]*>").Value;
        Assert.Contains("aria-label=\"Choose an icon. Current icon: home\"", button);
        Assert.Contains("aria-haspopup=\"dialog\"", button);
    }

    [Theory]
    [InlineData(typeof(NumericPropertySettings))]
    [InlineData(typeof(DatePickerPropertySettings))]
    [InlineData(typeof(RichTextEditorSettings))]
    [InlineData(typeof(GoogleMapsPropertySettings))]
    [InlineData(typeof(TextContentSettings))]
    [InlineData(typeof(RatingPropertySettings))]
    [InlineData(typeof(ZauberCMSEditorSettings))]
    [InlineData(typeof(CodeEditorPropertySettings))]
    [InlineData(typeof(MediaPickerPropertySettings))]
    [InlineData(typeof(EditorNotePropertySettings))]
    [InlineData(typeof(ColourThemePickerPropertySettings))]
    public async Task Every_field_on_an_editor_settings_screen_has_a_name(Type screen)
    {
        var html = await RenderAsync(screen, AddScreenServices);

        AssertEveryFieldIsNamed(html);
        Assert.Contains("<label ", html);
    }

    [Fact]
    public async Task The_media_type_checkboxes_are_a_group_named_by_their_label()
    {
        var html = await AdminRenderer.RenderAsync<MediaPickerPropertySettings>(AddScreenServices);

        Assert.Contains("<div role=\"group\" aria-labelledby=\"mediaPickerSettingsMediaTypesLabel\" class=\"zauber-choices-vertical\">", html);
        Assert.Contains("id=\"mediaPickerSettingsMediaTypesLabel\">Media types<", html);
    }

    [Fact]
    public async Task The_editor_note_settings_name_the_colour_picker_the_note_and_the_icon_button()
    {
        var html = await AdminRenderer.RenderAsync<EditorNotePropertySettings>(AddScreenServices);

        // Found by its name: the note's editor has colour pickers of its own in its toolbar
        Assert.Contains("class=\"rz-colorpicker ", TagWith(html, "aria-label=\"Background colour\""));
        var note = TagWith(html, "class=\"rz-html-editor ");
        Assert.Contains("role=\"group\"", note);
        Assert.Contains("aria-label=\"Note\"", note);
        Assert.Contains("aria-label=\"Choose an icon\"", TagWith(html, "class=\"zauber-plain-button "));
    }

    [Fact]
    public async Task A_theme_colour_in_the_settings_is_a_button_that_says_it_removes_that_colour()
    {
        var html = await AdminRenderer.RenderAsync<ColourThemePickerPropertySettings>(AddScreenServices,
            new Dictionary<string, object?>
            {
                [nameof(ColourThemePickerPropertySettings.SettingsModel)] = """{"HexColours":["#123456"]}"""
            });

        Assert.StartsWith("<button type=\"button\"", TagWith(html, "aria-label=\"Remove #123456\""));
        // The colour picker on its own, without a page's property, is named by the editor's name
        Assert.Contains("class=\"rz-colorpicker ", TagWith(html, "aria-label=\"Colour picker\""));
    }

    // Every label names an element on the page, once; every input a person can reach has a name, and Radzen's
    // numeric did not make its Name (a code like "seoPriority") its name; every drop-down has a name.
    private static void AssertEveryFieldIsNamed(string html)
    {
        var ids = Regex.Matches(html, " id=\"(?<id>[^\"]+)\"").Select(m => m.Groups["id"].Value).ToList();
        var labelled = Regex.Matches(html, "<label [^>]*for=\"(?<for>[^\"]+)\"").Select(m => m.Groups["for"].Value)
            .ToList();
        var problems = new List<string>();
        foreach (var target in labelled.Distinct())
        {
            var count = ids.Count(x => x == target);
            if (count != 1)
            {
                problems.Add($"<label for=\"{target}\"> names {count} elements");
            }
        }

        foreach (Match input in Regex.Matches(html, "<(input|textarea) [^>]*>"))
        {
            var tag = input.Value;
            if (tag.Contains("aria-hidden=\"true\"") || tag.Contains("type=\"hidden\"") || tag.Contains(" inert"))
            {
                continue;
            }

            var label = Regex.Match(tag, "aria-label=\"(?<name>[^\"]*)\"").Groups["name"].Value;
            var id = Regex.Match(tag, " id=\"(?<id>[^\"]+)\"").Groups["id"].Value;
            if (label.Length == 0 && !labelled.Contains(id))
            {
                problems.Add($"no name: {tag}");
            }
            else if (label.Length > 0 && label == id)
            {
                problems.Add($"named by its id: {tag}");
            }
        }

        // Radzen always gives a drop-down an aria-label (its chosen text, or its placeholder): the name must be one the
        // screen gave it, the text of a label on the page, not what happens to be chosen
        var labelTexts = Regex.Matches(html, "<label [^>]*>(?<text>[^<]+)</label>")
            .Select(m => System.Net.WebUtility.HtmlDecode(m.Groups["text"].Value.Trim())).ToHashSet();
        foreach (Match list in Regex.Matches(html, "<div [^>]*role=\"combobox\"[^>]*>"))
        {
            var name = System.Net.WebUtility.HtmlDecode(
                Regex.Match(list.Value, "aria-label=\"(?<name>[^\"]*)\"").Groups["name"].Value);
            if (!list.Value.Contains("aria-labelledby=") && !labelTexts.Contains(name))
            {
                problems.Add($"drop-down not named by its label (\"{name}\"): {list.Value}");
            }
        }

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    // The opening tag that holds the given text
    private static string TagWith(string html, string text)
    {
        var match = Regex.Match(html, "<[a-z]+ [^>]*" + Regex.Escape(text) + "[^>]*>");
        Assert.True(match.Success, $"No element with {text}");
        return match.Value;
    }

    // What an editor or a settings screen is given: Radzen's services, the modal service, the extension manager
    // (not asked for anything while these render) and an HTTP client factory for the SEO checker
    private static void AddScreenServices(IServiceCollection services)
    {
        services.AddRadzenComponents();
        services.AddSingleton<ExtensionManager>();
        // The media picker in the SEO editor writes its thumbnails through the site's writer of image addresses
        services.AddSingleton<IImageUrlGenerator, ImageResizeUrlGenerator>();
        services.AddSingleton(Fake<IModalService>.Create((method, _) =>
            throw new InvalidOperationException($"{method.Name} was not expected")));
        services.AddSingleton(Fake<IHttpClientFactory>.Create((method, _) =>
            throw new InvalidOperationException($"{method.Name} was not expected")));
    }

    // The editor as the content editor shows it: in DynamicContentProperty, given the property's name
    private static async Task<string> RenderInHostAsync(Type editor, string propertyName, string settings,
        string value = "")
    {
        var caught = new List<Exception>();
        var html = await AdminRenderer.RenderAsync<DynamicContentProperty>(AddScreenServices,
            new Dictionary<string, object?>
            {
                [nameof(DynamicContentProperty.ComponentType)] = editor,
                [nameof(DynamicContentProperty.PropertyName)] = propertyName,
                [nameof(DynamicContentProperty.Settings)] = settings,
                [nameof(DynamicContentProperty.Value)] = value
            }, caught);

        Assert.Empty(caught);
        Assert.Contains($"<div role=\"group\" aria-label=\"{propertyName}\">", html);
        return html;
    }

    private static Task<string> RenderAsync(Type component, Action<IServiceCollection> addServices) =>
        (Task<string>)typeof(AdminRenderer).GetMethod(nameof(AdminRenderer.RenderAsync))!
            .MakeGenericMethod(component)
            .Invoke(null, [addServices, null, null])!;
}
