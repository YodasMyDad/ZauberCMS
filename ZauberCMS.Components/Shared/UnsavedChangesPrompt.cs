using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Core.Localization;

namespace ZauberCMS.Components.Shared;

/// <summary>
/// The default <see cref="IUnsavedChangesPrompt"/>: the admin's confirm (<see cref="AdminConfirmExtensions.ConfirmAsync"/>,
/// UI-UX guide §7.3, Roadmap R3.9; mock-up <c>screens-05-12/s12-a</c>), in the admin's language: "Discard unsaved
/// changes?", what is lost, "Keep editing" first with the focus, then a red "Discard" (RV-32; Umbraco's
/// discard-changes modal). A subclass may ask its own way (<see cref="AskAsync"/>) and keep the sharing of one open
/// question.
/// </summary>
public class UnsavedChangesPrompt(DialogService dialogService, IStringLocalizer<ZauberText> text) : IUnsavedChangesPrompt
{
    private Task<bool>? _open;

    /// <inheritdoc />
    public Task<bool> ConfirmDiscardAsync()
    {
        if (_open is { IsCompleted: false })
        {
            return _open;
        }

        _open = AskAsync();
        return _open;
    }

    /// <summary>Asks once: true to discard the changes, false to keep editing.</summary>
    protected virtual Task<bool> AskAsync() => dialogService.ConfirmAsync(new AdminConfirmOptions
    {
        Title = text["shared_discardChangesTitle"],
        Text = text["shared_discardChangesMessage"],
        ConfirmText = text["shared_discard"],
        CancelText = text["shared_keepEditing"],
        Danger = true,
        Icon = "edit_note",
        IconTone = AdminConfirmTone.Warning
    });
}
