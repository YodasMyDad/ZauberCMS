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
/// "Validation"). A form that shows messages next to its fields calls <see cref="CanSave(T, FormValidation)"/>; the
/// one-argument <see cref="CanSave(T)"/> shows them as notifications, as it always has.
/// </summary>
public class ValidateService<T>(ExtensionManager extensionManager, NotificationService notificationService, IStringLocalizer<ZauberText> text)
{
    private Dictionary<string, IValidate<T>> Validates { get; set; } = extensionManager.GetInstances<IValidate<T>>(true);

    /// <summary>Runs the validators and shows what they found as notifications, one per validator.</summary>
    public async Task<bool> CanSave(T item)
    {
        var canSave = true;
        if (Validates.Count != 0)
        {
            foreach (var validate in Validates)
            {
                var result = await validate.Value.Validate(item);
                if (!result.IsValid)
                {
                    canSave = false;
                    notificationService.ShowNotifications(text["general_validationError"], NotificationSeverity.Error, result.AllMessages.ToList());
                }
            }
        }
        return canSave;
    }

    /// <summary>
    /// Runs the validators and shows what they found on the form (Roadmap D230–D232): each field's messages under it,
    /// the others in the form's summary, and the focus on the first field with a message. The form's earlier
    /// messages are cleared first. True when nothing was found.
    /// </summary>
    public async Task<bool> CanSave(T item, FormValidation validation)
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
