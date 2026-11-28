using ZauberCMS.Components.Admin;

namespace ZauberCMS.Components.Editors.Models;

/// <summary>
/// The accessible name of an editor's single input (Docs/AdminUI.md "Accessibility", Roadmap D152): the property's
/// name, which the page gives the editor through <see cref="DynamicContentProperty"/>; and its validation state
/// (Docs/AdminUI.md "Validation next to the field", Roadmap D231).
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

    /// <summary>
    /// The input's <c>aria-describedby</c>: the property's validation message while it has one, then the editor's
    /// own hint (<paramref name="hintId"/>); null when there is neither.
    /// </summary>
    public static string? DescribedBy(this DynamicContentProperty? host, string? hintId = null) =>
        (host?.ValidationMessageId, hintId) switch
        {
            ({ } message, { } hint) => $"{message} {hint}",
            ({ } message, null) => message,
            (null, var hint) => hint
        };

    /// <summary>
    /// The attributes of an input Radzen takes as <c>InputAttributes</c>: its name (<see cref="InputName"/>) and,
    /// while the property has a validation message, <c>aria-invalid</c> and <c>aria-describedby</c>.
    /// </summary>
    public static Dictionary<string, object> InputAttributes(this DynamicContentProperty? host, string? fallbackName)
    {
        var attributes = new Dictionary<string, object>(StringComparer.Ordinal);
        if (host.InputName(fallbackName) is { } name)
        {
            attributes["aria-label"] = name;
        }

        if (host?.AriaInvalid is { } invalid && host.ValidationMessageId is { } messageId)
        {
            attributes["aria-invalid"] = invalid;
            attributes["aria-describedby"] = messageId;
        }

        return attributes;
    }
}
