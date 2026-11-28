namespace ZauberCMS.Components.Editors.Models;

/// <summary>
/// What a content or media picker does at its most items (ZP-026), as Umbraco's pickers do: one that holds a single
/// item replaces it when another is picked; one of more items, once full, offers nothing more to add until one is
/// removed, and says why. No maximum, or 0 or less, is no limit (as Umbraco's 0).
/// </summary>
internal static class PickerLimit
{
    /// <summary>A picker of one item: picking another replaces it.</summary>
    public static bool Replaces(int? maxAllowed) => maxAllowed == 1;

    /// <summary>A picker of more than one item that holds as many as it may: its add button is disabled.</summary>
    public static bool IsFull(int? maxAllowed, int count) => maxAllowed is { } max && max > 1 && count >= max;

    /// <summary>A picked item may be added: not full, or a single picker that replaces what it holds.</summary>
    public static bool CanAdd(int? maxAllowed, int count) => Replaces(maxAllowed) || !IsFull(maxAllowed, count);
}
