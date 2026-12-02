using System.Globalization;
using Microsoft.Extensions.Localization;
using ZauberCMS.Core.Localization;

namespace ZauberCMS.Components.Shared;

/// <summary>
/// A stored moment as a list shows it (R7.4, guide §6.5; mock-ups <c>admin/p07-a</c>, <c>p21-a</c>): "Today, 09:12",
/// "Yesterday, 17:05", else "29 Nov 2026, 15:12", in the server's time and the admin's culture (month names), as the
/// Info view's absolute dates (<c>ContentInfoView</c>). Not <c>Humanize()</c>: an entry's time is what is read.
/// </summary>
internal static class AdminDateText
{
    /// <summary><paramref name="stored"/> (UTC, as the services store it) as a list's date and time.</summary>
    public static string DateAndTime(IStringLocalizer<ZauberText> text, DateTime stored) =>
        DateAndTime(text, stored, DateTime.Now);

    /// <summary>As <see cref="DateAndTime(IStringLocalizer{ZauberText}, DateTime)"/>, on the server's day <paramref name="now"/>.</summary>
    internal static string DateAndTime(IStringLocalizer<ZauberText> text, DateTime stored, DateTime now)
    {
        var local = stored.Kind == DateTimeKind.Local ? stored : DateTime.SpecifyKind(stored, DateTimeKind.Utc).ToLocalTime();
        var culture = CultureInfo.CurrentCulture;
        var time = local.ToString("HH:mm", culture);
        if (local.Date == now.Date)
        {
            return text["general_todayAt", time].Value;
        }

        return local.Date == now.Date.AddDays(-1)
            ? text["general_yesterdayAt", time].Value
            : local.ToString("d MMM yyyy, HH:mm", culture);
    }
}
