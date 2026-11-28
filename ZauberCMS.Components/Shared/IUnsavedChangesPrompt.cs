namespace ZauberCMS.Components.Shared;

/// <summary>
/// The question an <see cref="UnsavedChangesGuard"/> asks before unsaved changes are dropped (ZA-317): "Discard
/// changes?", with "Discard changes" and "Stay". One per circuit (scoped). A site or plugin with a question of its own
/// registers its implementation after <c>AddZauberCms</c>.
/// </summary>
public interface IUnsavedChangesPrompt
{
    /// <summary>
    /// Asks whether to discard the changes: true to go on and drop them, false to stay. Callers that ask while the
    /// question is open (a page and a side panel over it, for one navigation) share it and its answer.
    /// </summary>
    Task<bool> ConfirmDiscardAsync();
}
