namespace ZauberCMS.Components.Shared;

/// <summary>
/// The colour of an <see cref="AdminConfirm"/>'s lead icon (UI-UX guide §6.6, mock-up <c>screens-05-12/s12-a</c>): the
/// round tile before its title.
/// </summary>
public enum AdminConfirmTone
{
    /// <summary>Danger: what can't be undone (Empty recycle bin, Delete).</summary>
    Danger,

    /// <summary>Warning: what is lost if the user goes on (Discard unsaved changes).</summary>
    Warning,

    /// <summary>Information: what can be undone (Move to the recycle bin).</summary>
    Info
}
