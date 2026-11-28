using System.Globalization;
using System.Text.Json;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;

namespace ZauberCMS.Core.Content.Services;

/// <summary>A date picker's value in a block label: the date (and the time, when it has one; only the time for a
/// time-only picker) in the admin's culture.</summary>
public class DatePickerBlockLabelFormatter : IBlockLabelValueFormatter
{
    /// <inheritdoc />
    public string EditorAlias => "ZauberCMS.DatePicker";

    /// <inheritdoc />
    public Task<string?> FormatAsync(BlockLabelValueContext context, CancellationToken cancellationToken = default)
    {
        // Stored as an invariant, sortable date and time ("s", ZA-027)
        if (!DateTime.TryParse(context.Value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var date))
        {
            return Task.FromResult<string?>(BlockLabelText.PlainText(context.Value));
        }

        // The picker's "time only" setting stores a time on a date: the time is what the editor chose
        var format = ShowsTimeOnly(context.Property.Settings) ? "t" : date.TimeOfDay == TimeSpan.Zero ? "d" : "g";
        return Task.FromResult<string?>(date.ToString(format, CultureInfo.CurrentCulture));
    }

    // The picker's settings (Components' DatePickerPropertySettingsModel), read here without that type
    private static bool ShowsTimeOnly(string? settings)
    {
        if (string.IsNullOrWhiteSpace(settings)) return false;
        try
        {
            using var document = JsonDocument.Parse(settings);
            return document.RootElement.ValueKind == JsonValueKind.Object &&
                   document.RootElement.EnumerateObject().Any(p =>
                       string.Equals(p.Name, "ShowTimeOnly", StringComparison.OrdinalIgnoreCase) &&
                       p.Value.ValueKind == JsonValueKind.True);
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
