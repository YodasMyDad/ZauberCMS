namespace ZauberCMS.Core.Shared.Validation.Models;

/// <summary>
/// What an <c>IValidate&lt;T&gt;</c> found. A message that belongs to one field goes in <see cref="FieldErrors"/>
/// (<see cref="AddFieldError"/>), so the admin shows it under that field (Docs/AdminUI.md "Validation next to the field"); a message
/// about the item as a whole stays in <see cref="ErrorMessages"/>, which a form shows in its summary. A validator
/// that only fills <see cref="ErrorMessages"/>, as every one did before fields, works as before.
/// </summary>
public class ValidateResult
{
    /// <summary>The messages that belong to no field.</summary>
    public List<string> ErrorMessages { get; set; } = [];

    /// <summary>
    /// The messages that belong to a field, by the field's key: the model's property name as FluentValidation writes
    /// it (<c>Name</c>, <c>User.UserName</c>), or <see cref="ValidationFields"/> for a page's, media item's or user's
    /// property values (Roadmap D230).
    /// </summary>
    public List<ValidateFieldError> FieldErrors { get; set; } = [];

    /// <summary>True when there is no message at all.</summary>
    public bool IsValid => ErrorMessages.Count == 0 && FieldErrors.Count == 0;

    /// <summary>
    /// Every message, the fields' too, for code that shows them without their fields (a notification): each text
    /// once, in the order they were added, the item's first.
    /// </summary>
    public IEnumerable<string> AllMessages => ErrorMessages.Concat(FieldErrors.Select(e => e.Message)).Distinct();

    /// <summary>Adds a message about the item as a whole.</summary>
    public ValidateResult AddError(string message)
    {
        ErrorMessages.Add(message);
        return this;
    }

    /// <summary>Adds a message that belongs to <paramref name="field"/>.</summary>
    public ValidateResult AddFieldError(string field, string message)
    {
        FieldErrors.Add(new ValidateFieldError(field, message));
        return this;
    }
}
