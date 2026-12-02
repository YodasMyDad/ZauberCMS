using Bunit;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Settings.Interfaces;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// The API key picker (E11, UI redesign R3.17; mock-up <c>editors/e11-a</c>; RV-34): a drop-down of the site's key
/// names; in error the property's message marks it; a saved value no key has now is the warning alert tied to the
/// box; read-only the chosen name as text, never a value.
/// </summary>
public class ApiKeysPickerVisualStateTests
{
    private const string Secret = "sk-live-0123456789";

    [Fact]
    public void Default_a_drop_down_of_key_names_named_by_the_property()
    {
        using var context = NewContext();
        var host = EditorHost.Render<ApiKeysPickerProperty>(context, "Map key", "GoogleMaps");

        var list = host.Rendered.Find(".rz-dropdown");
        Assert.Contains("GoogleMaps", list.TextContent);
        Assert.Contains("aria-label=\"Map key\"", host.Rendered.Markup);
        Assert.DoesNotContain("aria-invalid", host.Rendered.Markup);
        Assert.Empty(host.Rendered.FindAll(".zauber-alert"));
    }

    [Fact]
    public void Error_marks_the_drop_down_and_ties_it_to_the_message()
    {
        using var context = NewContext();
        var host = EditorHost.Render<ApiKeysPickerProperty>(context, "Map key", invalid: true);

        Assert.Equal("true", host.Group.GetAttribute("data-zauber-invalid"));
        // A combo box takes aria-invalid (guide §6.2): the danger edge is the theme's rule on it
        var list = host.Rendered.Find(".rz-dropdown[aria-invalid=true]");
        Assert.Equal(host.MessageId, list.GetAttribute("aria-describedby"));
        Assert.Contains(host.Message, host.Rendered.Find(".zauber-field-message").TextContent);
    }

    [Fact]
    public void A_saved_key_the_site_does_not_have_is_the_warning_alert_tied_to_the_box()
    {
        using var context = NewContext();
        var host = EditorHost.Render<ApiKeysPickerProperty>(context, "Map key", "an-old-rotated-key");

        var alert = host.Rendered.Find(".zauber-alert.zauber-alert-warning.zauber-alert-compact");
        Assert.Contains("The saved key is not one of the site's keys now", alert.TextContent);
        // Its kind in words before it (WCAG 1.4.1)
        Assert.Contains("Warning", alert.QuerySelector(".zauber-visually-hidden")!.TextContent);
        Assert.Equal(alert.GetAttribute("id"), host.Rendered.Find(".rz-dropdown").GetAttribute("aria-describedby"));
        Assert.Empty(host.Changes);
    }

    [Fact]
    public void Read_only_the_chosen_name_as_text_and_never_a_saved_value()
    {
        using var context = NewContext();
        var host = EditorHost.Render<ApiKeysPickerProperty>(context, "Map key", "GoogleMaps", readOnly: true);

        var text = host.Rendered.Find(".zauber-ro");
        Assert.Equal("GoogleMaps", text.TextContent);
        Assert.Equal("textbox", text.GetAttribute("role"));
        Assert.Equal("true", text.GetAttribute("aria-readonly"));
        Assert.Equal("Map key", text.GetAttribute("aria-label"));
        Assert.Empty(host.Rendered.FindAll(".rz-dropdown"));

        // A value saved before v5 is the key itself: read-only it is shown as its key's name, and never written out
        var legacy = EditorHost.Render<ApiKeysPickerProperty>(context, "Map key", Secret, readOnly: true);
        Assert.Equal("GoogleMaps", legacy.Rendered.Find(".zauber-ro").TextContent);
        Assert.Empty(legacy.Changes);
        var unknown = EditorHost.Render<ApiKeysPickerProperty>(context, "Map key", "an-old-rotated-key", readOnly: true);
        Assert.Equal(string.Empty, unknown.Rendered.Find(".zauber-ro").TextContent);
        Assert.DoesNotContain("an-old-rotated-key", unknown.Rendered.Markup);
        Assert.Single(unknown.Rendered.FindAll(".zauber-alert-warning"));
    }

    private static AdminTestContext NewContext()
    {
        var keys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["GoogleMaps"] = Secret,
            ["Mailchimp"] = "mc-key"
        };
        var context = new AdminTestContext();
        context.Services.AddSingleton(Fake<IApiKeyService>.Create((method, args) => method.Name switch
        {
            nameof(IApiKeyService.GetApiKeyNamesAsync) => Task.FromResult<IReadOnlyList<string>>(keys.Keys.Order().ToList()),
            nameof(IApiKeyService.GetApiKeyAsync) => Task.FromResult(keys.GetValueOrDefault((string)args![0]!)),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));
        return context;
    }
}
