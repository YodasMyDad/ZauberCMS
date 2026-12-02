using Radzen;
using Microsoft.Extensions.Localization;
using ZauberCMS.Components.Shared;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Shared.Validation.Interfaces;
using ZauberCMS.Core.Shared.Validation.Models;

namespace ZauberCMS.Core.Shared.Services;

/// <summary>
/// Runs every discovered <see cref="IValidate{T}"/> on an item before an admin form saves it (Docs/Services.md
/// "Validation"). A form that shows messages next to its fields calls <see cref="CanSave(T, FormValidation, bool)"/>
/// with <c>notify: false</c>, so the form alone says it (UI guide §6.7); the one-argument <see cref="CanSave(T)"/>,
/// with no form, shows them in the "Not saved" notification (Roadmap D273).
/// </summary>
public class ValidateService<T>(ExtensionManager extensionManager, NotificationService notificationService, IStringLocalizer<ZauberText> text)
{
    private Dictionary<string, IValidate<T>> Validates { get; set; } = extensionManager.GetInstances<IValidate<T>>(true);

    /// <summary>
    /// Runs the validators and shows what they found in one notification, every message in it (Roadmap D273: one
    /// notification for a refused save; it was one per message).
    /// </summary>
    public async Task<bool> CanSave(T item)
    {
        var result = await ValidateAsync(item);
        if (result.IsValid)
        {
            return true;
        }

        // Nothing else says why: the "Not saved" toast with every reason, one a line (UI guide §6.7, s12-f)
        notificationService.ToastError(text["shared_saveRefused"], string.Join(Environment.NewLine, result.AllMessages));
        return false;
    }

    /// <summary>
    /// Runs the validators and shows what they found on the form (Roadmap D230–D232): each field's messages under it,
    /// the others in the form's summary, and the focus on the first field with a message, with the one notification
    /// of a refused save (D273, <see cref="NotificationServiceExtensions.ShowSaveRefused"/>). The form's earlier
    /// messages are cleared first. True when nothing was found. For a save the form's own messages can't explain (the
    /// user page's roles save: the roles just chosen are dropped with it); a form shows no toast for what it shows
    /// itself (UI guide §6.7), <see cref="CanSave(T, FormValidation, bool)"/> with <c>notify: false</c>.
    /// </summary>
    public Task<bool> CanSave(T item, FormValidation validation) => CanSave(item, validation, notify: true);

    /// <summary>
    /// Runs the validators and shows what they found on the form (Roadmap D230–D232): each field's messages under it,
    /// the others in the form's summary, and the focus on the first field with a message. The form's earlier messages
    /// are cleared first. True when nothing was found. With <paramref name="notify"/> false the form alone says it, as
    /// UI guide §6.7 has it (no toast for a validation refusal, R3.2); true adds D273's "Not saved" notification.
    /// </summary>
    public async Task<bool> CanSave(T item, FormValidation validation, bool notify)
    {
        ArgumentNullException.ThrowIfNull(validation);
        validation.Clear();
        var result = await ValidateAsync(item);
        if (result.IsValid)
        {
            return true;
        }

        validation.Add(result);
        validation.FocusFirstError();
        if (notify)
        {
            notificationService.ShowSaveRefused(validation, text);
        }

        return false;
    }

    /// <summary>Runs every validator and gives what they found, together; shows nothing.</summary>
    public async Task<ValidateResult> ValidateAsync(T item)
    {
        var combined = new ValidateResult();
        foreach (var validate in Validates.Values)
        {
            var result = await validate.Validate(item);
            combined.ErrorMessages.AddRange(result.ErrorMessages);
            combined.FieldErrors.AddRange(result.FieldErrors);
        }

        return combined;
    }
}
