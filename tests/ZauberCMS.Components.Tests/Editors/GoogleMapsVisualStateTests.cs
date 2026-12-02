using System.Text.Json;
using Blazored.Modal.Services;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Tests.Admin;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Settings;
using ZauberCMS.Core.Settings.Interfaces;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// The map (E13, UI redesign R3.17; mock-up <c>editors/e13-a</c>): the saved place as text over the map; in error the
/// map's danger edge; read-only the place as text over a map that only pans. Without the site's GoogleMaps key the map
/// is not loaded at all (no request to Google, whose own error would sit over a broken map; guide §2.1): the warning
/// alert says the key is needed, and the stored place is kept as it is.
/// </summary>
public class GoogleMapsVisualStateTests
{
    private static readonly string Place = JsonSerializer.Serialize(new { Lat = 51.5426, Lng = -0.0612 });

    [Fact]
    public void Default_the_place_over_the_map()
    {
        using var context = NewContext(apiKey: "maps-browser-key");
        var host = EditorHost.Render<GoogleMapsProperty>(context, "Location", Place);

        Assert.Equal("Latitude: 51.5426, Longitude: -0.0612", host.Rendered.Find("p.zauber-map-place").TextContent);
        var map = host.Rendered.Find(".zauber-map");
        Assert.NotEmpty(map.Children);
        Assert.DoesNotContain("zauber-invalid-edge", map.ClassList);
        Assert.Empty(host.Rendered.FindAll(".zauber-alert"));
    }

    [Fact]
    public void Focus_the_ring_round_the_map_while_it_has_the_keyboard()
    {
        var css = EditorPanelFixesTests.Source("Editors/GoogleMapsProperty.razor.css");

        var focus = MaterialIconsPickerVisualStateTests.Rule(css, ".zauber-map:has(:focus-visible)");
        Assert.Contains("outline: var(--zauber-focus-width) solid var(--zauber-color-focus)", focus);
    }

    [Fact]
    public void Error_the_maps_danger_edge()
    {
        using var context = NewContext(apiKey: "maps-browser-key");
        var host = EditorHost.Render<GoogleMapsProperty>(context, "Location", invalid: true);

        Assert.Contains("zauber-invalid-edge", host.Rendered.Find(".zauber-map").ClassList);
        Assert.Equal("true", host.Group.GetAttribute("data-zauber-invalid"));
        Assert.Contains(host.Message, host.Rendered.Find(".zauber-field-message").TextContent);
    }

    [Fact]
    public void Read_only_the_place_as_text()
    {
        using var context = NewContext(apiKey: "maps-browser-key");
        var host = EditorHost.Render<GoogleMapsProperty>(context, "Location", Place, readOnly: true);

        Assert.Equal("Latitude: 51.5426, Longitude: -0.0612", host.Rendered.Find(".zauber-ro.zauber-map-place-ro").TextContent);
        Assert.Empty(host.Rendered.FindAll("p.zauber-map-place"));
        // The map stays, to pan and zoom; a click does not move the pin (OnMapClick)
        Assert.Single(host.Rendered.FindAll(".zauber-map"));
    }

    // Decision (R3.17, for Lee's M3 review): the map loaded without a key, so Google drew its own error over a broken map
    // (GoogleMapsProperty.razor:19). No key: no map, the warning alert, and the stored place kept
    [Fact]
    public void Without_a_key_the_map_is_not_loaded_and_the_warning_says_why()
    {
        using var context = NewContext(apiKey: null);
        var host = EditorHost.Render<GoogleMapsProperty>(context, "Location", Place);

        Assert.Empty(host.Rendered.FindAll(".zauber-map"));
        Assert.Empty(host.Rendered.FindAll(".rz-map"));
        var alert = host.Rendered.Find(".zauber-alert.zauber-alert-warning.zauber-alert-compact.zauber-alert-before");
        Assert.Contains("There is no API key named 'GoogleMaps'", alert.TextContent);
        // The place is still shown, above the warning, and nothing changes it
        Assert.Equal("Latitude: 51.5426, Longitude: -0.0612", host.Rendered.Find("p.zauber-map-place").TextContent);
        Assert.Empty(host.Changes);
    }

    // Bug (R3.17): the place's text showed only when neither its latitude nor its longitude was 0
    // (GoogleMapsProperty.razor:9, Lat: not 0, Lng: not 0), so a place on the prime meridian (Greenwich) had none
    [Fact]
    public void A_place_on_the_prime_meridian_is_shown()
    {
        using var context = NewContext(apiKey: "maps-browser-key");
        var host = EditorHost.Render<GoogleMapsProperty>(context, "Location",
            JsonSerializer.Serialize(new { Lat = 51.4779, Lng = 0.0 }));

        Assert.Equal("Latitude: 51.4779, Longitude: 0", host.Rendered.Find("p.zauber-map-place").TextContent);

        // Nothing saved and the settings give no default place: no text
        var none = EditorHost.Render<GoogleMapsProperty>(context, "Location",
            settings: """{"DefaultLat":null,"DefaultLng":null}""");
        Assert.Empty(none.Rendered.FindAll("p.zauber-map-place"));
    }

    private static AdminTestContext NewContext(string? apiKey)
    {
        var context = new AdminTestContext();
        context.Services.AddSingleton(Options.Create(new ZauberSettings()));
        context.Services.AddSingleton(Fake<IModalService>.Create((method, _) =>
            throw new InvalidOperationException($"{method.Name} was not expected")));
        context.Services.AddSingleton(Fake<IApiKeyService>.Create((method, args) => method.Name switch
        {
            nameof(IApiKeyService.GetApiKeyAsync) when (string)args![0]! == "GoogleMaps" => Task.FromResult(apiKey),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));
        return context;
    }
}
