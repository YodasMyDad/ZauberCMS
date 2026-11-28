using ZauberCMS.Components.Admin;

namespace ZauberCMS.Components.Editors.Models;

/// <summary>
/// The accessible name of an editor's single input (Docs/AdminUI.md "Accessibility", Roadmap D152): the property's
/// name, which the page gives the editor through <see cref="DynamicContentProperty"/>.
/// </summary>
internal static class EditorAccessibility
{
    /// <summary>
    /// The property's name when the editor is on a page (<paramref name="host"/>), otherwise
    /// <paramref name="fallback"/> (the editor used on its own, in a settings screen). Radzen's drop-downs and lists
    /// lose the name they make up when they are given <c>null</c>, so they pass a fallback.
    /// </summary>
    public static string? InputName(this DynamicContentProperty? host, string? fallback = null) =>
        host is { PropertyName: { } name } && !string.IsNullOrWhiteSpace(name) ? name : fallback;
}
