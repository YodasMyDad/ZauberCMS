using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Core.Localization;

namespace ZauberCMS.Components.Shared;

/// <summary>
/// The default <see cref="IUnsavedChangesPrompt"/>: Radzen's confirm dialog, in the admin's language. A subclass may
/// ask its own way (<see cref="AskAsync"/>) and keep the sharing of one open question.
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

    /// <summary>Asks once: true to discard the changes, false to stay.</summary>
    protected virtual async Task<bool> AskAsync()
    {
        var answer = await dialogService.Confirm(text["shared_discardChangesMessage"], text["shared_discardChangesTitle"],
            new ConfirmOptions { OkButtonText = text["shared_discardChanges"], CancelButtonText = text["shared_stay"] });
        return answer == true;
    }
}
