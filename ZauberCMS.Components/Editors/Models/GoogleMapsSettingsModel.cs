namespace ZauberCMS.Components.Editors.Models;

public class GoogleMapsSettingsModel
{
    /// <summary>London's latitude: where a new map starts when its settings give no other place.</summary>
    internal const double LondonLatitude = 51.5074;

    /// <summary>
    /// London's longitude, west of Greenwich (R5.11, B6-R1): it was <c>0.1278</c>, a point east of the city. Only a
    /// property made after the fix starts there; a saved property keeps the value it stored.
    /// </summary>
    internal const double LondonLongitude = -0.1278;

    public double? DefaultLat { get; set; } = LondonLatitude;
    public double? DefaultLng { get; set; } = LondonLongitude;
    public int ZoomLevel { get; set; } = 3;
}
