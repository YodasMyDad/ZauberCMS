namespace ZauberCMS.Components.Shared;

/// <summary>
/// What an admin confirm asks (UI-UX guide §6.6, Roadmap R3.9; mock-ups <c>screens-05-12/s12-a</c>, <c>s12-d</c>), for
/// <see cref="AdminConfirmExtensions.ConfirmAsync"/>: a title that says what will happen and ends with "?", the
/// consequence, Cancel and the verb. Every text comes from <c>IStringLocalizer&lt;ZauberText&gt;</c>.
/// </summary>
public sealed class AdminConfirmOptions
{
    /// <summary>What will happen, ending with "?": "Move 'Home' to the recycle bin?". The dialog's accessible name.</summary>
    public required string Title { get; init; }

    /// <summary>The consequence, a sentence or two: "You can restore it from the recycle bin."</summary>
    public string? Text { get; init; }

    /// <summary>The verb on the button that goes on: "Move to recycle bin", "Delete", "Discard". Never "Yes" or "OK".</summary>
    public required string ConfirmText { get; init; }

    /// <summary>The button that stays, first and focused: "Cancel" (<c>general_cancel</c>) when not set; "Keep editing".</summary>
    public string? CancelText { get; init; }

    /// <summary>True for what can't be undone: the verb is red (the danger role). Otherwise it is the primary role.</summary>
    public bool Danger { get; init; }

    /// <summary>The lead icon before the title (Material Symbols: "delete", "delete_forever", "edit_note"); none when not set.</summary>
    public string? Icon { get; init; }

    /// <summary>The lead icon's colour: danger when <see cref="Danger"/> is set, information otherwise, when not set.</summary>
    public AdminConfirmTone? IconTone { get; init; }
}
