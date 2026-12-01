namespace ZauberCMS.Components.Editors.Models;

/// <summary>
/// Whether a picker's "allowed types" setting lets a type be picked. No types ticked means any type: the settings
/// form's checkbox list stores an empty list once every box is unticked, which is the same choice as never setting
/// it (ZA-650).
/// </summary>
internal static class PickerTypeFilter
{
    /// <summary>True when <paramref name="type"/> may be picked under <paramref name="allowed"/>.</summary>
    public static bool Allows<T>(IEnumerable<T>? allowed, T type)
    {
        if (allowed is null)
        {
            return true;
        }

        var list = allowed as ICollection<T> ?? allowed.ToList();
        return list.Count == 0 || list.Contains(type);
    }
}
