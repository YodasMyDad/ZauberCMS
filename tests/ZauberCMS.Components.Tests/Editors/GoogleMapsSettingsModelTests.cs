using System.Text.Json;
using ZauberCMS.Components.Editors.Models;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// Where a new Google map property starts (UI redesign R5.11, B6-R1): London, whose longitude is west of Greenwich. It
/// was <c>0.1278</c>, a point east of the city; a saved property keeps the value it stored.
/// </summary>
public class GoogleMapsSettingsModelTests
{
    [Fact]
    public void Default_longitude_is_London()
    {
        var settings = new GoogleMapsSettingsModel();

        Assert.Equal(51.5074, settings.DefaultLat);
        Assert.Equal(-0.1278, settings.DefaultLng);

        // Settings saved before the fix keep the longitude they stored; only a new property starts at the new one
        var saved = JsonSerializer.Deserialize<GoogleMapsSettingsModel>("""{"DefaultLat":51.5074,"DefaultLng":0.1278}""");
        Assert.Equal(0.1278, saved!.DefaultLng);
        Assert.Equal(-0.1278, JsonSerializer.Deserialize<GoogleMapsSettingsModel>("{}")!.DefaultLng);
    }
}
