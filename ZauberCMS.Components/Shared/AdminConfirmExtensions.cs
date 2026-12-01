using Radzen;

namespace ZauberCMS.Components.Shared;

/// <summary>
/// Opens the admin's confirm (<see cref="AdminConfirm"/>; UI-UX guide §6.6, Roadmap R3.9) through Radzen's
/// <see cref="DialogService"/>, which the admin uses only for confirms and short alerts. Radzen's own
/// <c>DialogService.Confirm</c> can't make the verb red or start the focus on Cancel; this one does both, and Escape
/// cancels. Every confirm in the admin uses it.
/// </summary>
public static class AdminConfirmExtensions
{
    /// <summary>The class of the confirm's Radzen dialog: rz-dialog-confirm keeps Radzen's 768px rule from pinning it to the top.</summary>
    internal const string DialogClass = "rz-dialog-confirm zauber-dlg";

    /// <summary>
    /// Asks <paramref name="options"/>' question and waits for the answer: true when the user chose the verb, false for
    /// Cancel, Escape or the dialog closed another way.
    /// </summary>
    public static async Task<bool> ConfirmAsync(this DialogService dialogService, AdminConfirmOptions options)
    {
        ArgumentNullException.ThrowIfNull(dialogService);
        ArgumentNullException.ThrowIfNull(options);

        var result = await dialogService.OpenAsync<AdminConfirm>(options.Title,
            new Dictionary<string, object?> { [nameof(AdminConfirm.Options)] = options },
            new DialogOptions
            {
                // AdminConfirm draws its own title; the dialog is named by it
                ShowTitle = false,
                ShowClose = false,
                AriaLabel = options.Title,
                CloseDialogOnEsc = true,
                CloseDialogOnOverlayClick = false,
                // AdminConfirm puts the focus on Cancel itself (RV-32)
                AutoFocusFirstElement = false,
                Width = "var(--zauber-size-dialog)",
                CssClass = DialogClass,
                WrapperCssClass = "zauber-dlg-wrap"
            });
        return result is true;
    }
}
