using Microsoft.AspNetCore.Components;

namespace ZauberCMS.Components.Shared;

/// <summary>
/// What an admin confirm asks (UI-UX guide §6.6, Roadmap R3.9; mock-ups <c>screens-05-12/s12-a</c>, <c>s12-d</c>), for
/// <see cref="AdminConfirmExtensions.ConfirmAsync"/>: a title that says what will happen and ends with "?", the
/// consequence, Cancel and the verb. Every text comes from <c>IStringLocalizer&lt;ZauberText&gt;</c>. With
/// <see cref="RunAsync"/> the confirm stays open to show the progress and the result of what it started (R3.13,
/// <c>workspace/c19-*</c>).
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

    /// <summary>
    /// True for what can't be undone: the verb is red (the danger role). Otherwise it is the primary role. Not read on
    /// an <see cref="Alert"/>.
    /// </summary>
    public bool Danger { get; init; }

    /// <summary>
    /// True for a short alert that only tells (guide §6.6: "confirms and short alerts"), such as why something can't be
    /// done (a language in use, <c>admin/p20-a</c>; <c>types/t11-a</c>): no Cancel, and the verb (<see cref="ConfirmText"/>,
    /// "Close") is its one button, primary and focused. Its title says what is so ("'Welsh' can't be deleted") rather
    /// than asking. <see cref="AdminConfirmExtensions.ConfirmAsync"/> answers true when the button closes it. An alert
    /// only tells, so <see cref="Danger"/> and <see cref="RunAsync"/> are not read: its one button is never red and
    /// starts nothing (ZA-1219).
    /// </summary>
    public bool Alert { get; init; }

    /// <summary>The lead icon before the title (Material Symbols: "delete", "delete_forever", "edit_note"); none when not set.</summary>
    public string? Icon { get; init; }

    /// <summary>The lead icon's colour: danger when <see cref="Danger"/> is set, information otherwise, when not set.</summary>
    public AdminConfirmTone? IconTone { get; init; }

    /// <summary>
    /// More of the body, under <see cref="Text"/> (or in its place): the consequence with a name in bold, or an option
    /// the answer takes, as Publish with descendants' "Include unpublished pages" (<c>workspace/c19-a</c>).
    /// </summary>
    public RenderFragment? Body { get; init; }

    /// <summary>
    /// What the verb starts, with the confirm kept open (guide §6.6; R3.13, <c>workspace/c19-b</c>, <c>c19-c</c>): while
    /// it runs the confirm shows <see cref="RunningTitle"/> and the progress it reports, the verb busy
    /// (<see cref="BusyText"/>), no Cancel, and Escape does nothing; then the <see cref="AdminConfirmResult"/> it gives,
    /// with Close. <see cref="AdminConfirmExtensions.ConfirmAsync"/> then answers true. Such a confirm is a dialog of
    /// its own (<c>size-dialog-wide</c>, full width at the top at 768px and below, <c>c19-e</c>), not a sheet. One that
    /// throws shows "Action failed", and the details are in the site's log. Not read on an <see cref="Alert"/>.
    /// </summary>
    public Func<IProgress<AdminConfirmProgress>, Task<AdminConfirmResult>>? RunAsync { get; init; }

    /// <summary>The title while <see cref="RunAsync"/> runs: "Publishing 'Journal' and the pages under it"; <see cref="Title"/> when not set.</summary>
    public string? RunningTitle { get; init; }

    /// <summary>The verb's label while <see cref="RunAsync"/> runs: "Publishing…"; "Saving…" (<c>general_saving</c>) when not set.</summary>
    public string? BusyText { get; init; }

    /// <summary>The progress bar's accessible name while <see cref="RunAsync"/> runs: "Publishing progress".</summary>
    public string? ProgressLabel { get; init; }

    // While RunAsync runs the dialog can't be closed (Escape); once it has run, the answer is true however it closes
    internal bool Running { get; set; }

    internal bool Ran { get; set; }
}
