using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Editors.Settings;

/// <summary>
/// What a property's settings panel is about (UI redesign R5.5), cascaded by the panel
/// (<c>ContentTypePropertySettingsEditor</c>) to the settings component it shows: the property, its editor and the
/// type or role it is on. A form on the one pattern (<see cref="PropertySettingsForm"/>) draws the line saying so
/// (<see cref="PropertySettingsInfo"/>) in its place and says it has; for a settings component that does not use the
/// pattern (a plugin's own form) the panel draws it above it.
/// </summary>
internal sealed class PropertySettingsContext
{
    public PropertySettingsContext(PropertyType property, IContentProperty editor, string? ownerName)
    {
        Property = property;
        Editor = editor;
        OwnerName = ownerName;
    }

    /// <summary>The property whose settings are edited.</summary>
    public PropertyType Property { get; }

    /// <summary>The property's editor.</summary>
    public IContentProperty Editor { get; }

    /// <summary>The name of the type (or role) the property is on, when the panel's opener gave it.</summary>
    public string? OwnerName { get; }

    /// <summary>True once a form on the pattern has drawn the line: the panel then draws none of its own.</summary>
    public bool InfoShown { get; set; }

    /// <summary>
    /// True once the panel has drawn the line itself, because nothing had when it first drew: a form on the pattern
    /// shown only later (after a load of its own) then draws none, so the line is never there twice.
    /// </summary>
    public bool PanelShowsInfo { get; set; }
}
