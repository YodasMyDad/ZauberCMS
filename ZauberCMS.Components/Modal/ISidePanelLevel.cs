namespace Blazored.Modal;

/// <summary>
/// ZauberCMS (UI redesign R4.4, R4.12; guide §6.6, §8.6): a side panel's content that is a level of a stack of its own,
/// a block's panel: it names the item the stack is on (the page, the breadcrumb's first crumb), shows its level, and
/// decides what going back and the close button do. Set with <see cref="BlazoredModalInstance.SetLevel"/>. A panel
/// without one goes back by closing as its close button does (asking first when it has unsaved changes).
/// </summary>
internal interface ISidePanelLevel
{
    /// <summary>The item the stack is on, the breadcrumb's first crumb when this panel is the first of the stack; null for none.</summary>
    string? RootName { get; }

    /// <summary>The level the chip after the breadcrumb shows (1 for a block on the page); null for no chip.</summary>
    int? Level { get; }

    /// <summary>Back's name and tooltip ("Back to the level above, keeping changes"); null for the shell's own.</summary>
    string? BackLabel { get; }

    /// <summary>The close button's name and tooltip ("Close all panels"); null for the shell's own ("Close").</summary>
    string? CloseLabel { get; }

    /// <summary>True when this panel's content is read-only (a binned page's block, R4.8): omits "changes are kept" copy (ZA-1370).</summary>
    bool ReadOnly => false;

    /// <summary>
    /// Back, a peek or a crumb leaves this level (a block's keeps its changes, R4.12). Returns once it has closed and
    /// what opened it has taken its result in; false when it stays open.
    /// </summary>
    Task<bool> GoBackAsync();

    /// <summary>The close button: a block's closes every block panel, asking first when one has unsaved changes.</summary>
    Task CloseAllAsync();

    /// <summary>
    /// Waits for this level's opener to take in its result (commit or roll back its edit scope) once the panel's
    /// result is resolved, before the panel below becomes interactive (ZA-1362).
    /// </summary>
    Task WaitUntilSettledAsync() => Task.CompletedTask;
}
