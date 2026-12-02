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

    /// <summary>The class of a confirm that stays open for what it starts (<see cref="AdminConfirmOptions.RunAsync"/>).</summary>
    internal const string RunDialogClass = "zauber-dlg zauber-dlg-run";


    /// <summary>
    /// Asks <paramref name="options"/>' question and waits for the answer: true when the user chose the verb, false for
    /// Cancel, Escape or the dialog closed another way.
    /// </summary>
    public static async Task<bool> ConfirmAsync(this DialogService dialogService, AdminConfirmOptions options)
    {
        ArgumentNullException.ThrowIfNull(dialogService);
        ArgumentNullException.ThrowIfNull(options);

        // One that stays open for what it starts (R3.13, c19-*) is a dialog of its own: wider, its summary wider still
        // (size-dialog-summary, a min-width by its body's class), and full width at the top at 768px and below
        // (Radzen's rule for a dialog that is not a confirm), where a confirm is a sheet at the bottom
        // A short alert runs nothing (AdminConfirmOptions.Alert, ZA-1219): it is a confirm's size and place
        var runs = options.RunAsync != null && !options.Alert;
        options.Running = false;
        options.Ran = false;
        var result = await dialogService.OpenAsync<AdminConfirm>(options.Title,
            new Dictionary<string, object?> { [nameof(AdminConfirm.Options)] = options },
            new DialogOptions
            {
                // AdminConfirm draws its own title; the dialog is named by it
                ShowTitle = false,
                ShowClose = false,
                AriaLabel = options.Title,
                CloseDialogOnEsc = true,
                // Escape does nothing while what it started runs (no Cancel then, c19-b)
                CanClose = runs ? () => Task.FromResult(!options.Running) : null,
                CloseDialogOnOverlayClick = false,
                // AdminConfirm puts the focus on Cancel itself (RV-32)
                AutoFocusFirstElement = false,
                Width = runs ? "var(--zauber-size-dialog-wide)" : "var(--zauber-size-dialog)",
                CssClass = runs ? RunDialogClass : DialogClass,
                WrapperCssClass = runs ? "zauber-dlg-wrap is-run" : "zauber-dlg-wrap"
            });
        return result is true || options.Ran;
    }
}
