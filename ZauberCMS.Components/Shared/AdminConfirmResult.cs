using Microsoft.AspNetCore.Components;

namespace ZauberCMS.Components.Shared;

/// <summary>
/// What an <see cref="AdminConfirm"/> shows once what it started has finished (<see cref="AdminConfirmOptions.RunAsync"/>;
/// guide §6.6, mock-ups <c>workspace/c19-c</c>, <c>c19-d</c>): its title, lead icon and body, with Close.
/// </summary>
public sealed class AdminConfirmResult
{
    /// <summary>What happened: "Publishing finished", "Nothing was published".</summary>
    public required string Title { get; init; }

    /// <summary>What it did, or why it did nothing.</summary>
    public RenderFragment? Body { get; init; }

    /// <summary>The lead icon (Material Symbols); the confirm's own when not set.</summary>
    public string? Icon { get; init; }

    /// <summary>The lead icon's colour; the confirm's own when not set.</summary>
    public AdminConfirmTone? IconTone { get; init; }

    /// <summary>True for a summary that lists what it did: the dialog is wider (<c>size-dialog-summary</c>, <c>c19-c</c>).</summary>
    public bool Wide { get; init; }
}
