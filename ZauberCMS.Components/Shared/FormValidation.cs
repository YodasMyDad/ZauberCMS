using FluentValidation.Results;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Validation.Models;

namespace ZauberCMS.Components.Shared;

/// <summary>
/// The validation messages of one admin form, shown next to their fields (Docs/AdminUI.md "Validation next to the field", Roadmap
/// D230–D233). A form keeps one, puts a <see cref="FieldMessage"/> under each field (its input gets
/// <see cref="InputAttributes(string, string, string?)"/>) and one <see cref="FormErrorSummary"/> at its top, and fills
/// it from <c>ValidateService&lt;T&gt;.CanSave(item, validation)</c>, a service's <see cref="ResultMessage"/>s, a
/// FluentValidation result or its own checks. A message whose field the form does not show goes in the summary, so
/// none is lost. One instance per form, used on the circuit's thread only.
/// </summary>
public sealed class FormValidation
{
    private readonly List<string> _errors = [];
    private readonly List<ValidateFieldError> _fieldErrors = [];

    // The fields a FieldMessage shows, with how many show each (a field can be shown twice while a list re-renders)
    private readonly Dictionary<string, int> _shownFields = new(StringComparer.Ordinal);

    // The input each shown field's message is under (its FieldMessage's For), for the summary's links (R3.8)
    private readonly Dictionary<string, string> _inputIds = new(StringComparer.Ordinal);
    private bool _focusRequested;

    /// <summary>Raised after every change, for the components that show the messages.</summary>
    public event Action? Changed;

    /// <summary>True when there is any message.</summary>
    public bool HasErrors => _errors.Count != 0 || _fieldErrors.Count != 0;

    /// <summary>True when <paramref name="field"/> has a message.</summary>
    public bool IsInvalid(string field) => _fieldErrors.Exists(e => e.Field == field);

    /// <summary>True when any of <paramref name="fields"/> has a message.</summary>
    public bool IsInvalid(IEnumerable<string> fields) => fields.Any(IsInvalid);

    /// <summary>The messages of <paramref name="field"/>, each text once.</summary>
    public IReadOnlyList<string> MessagesFor(string field) =>
        _fieldErrors.Where(e => e.Field == field).Select(e => e.Message).Distinct().ToList();

    /// <summary>How many of <paramref name="fields"/> have a message (a tab's count of fields to correct).</summary>
    public int InvalidFieldCount(IEnumerable<string> fields) => fields.Distinct(StringComparer.Ordinal).Count(IsInvalid);

    /// <summary>How many fields shown on the form have a message.</summary>
    public int InvalidShownFieldCount =>
        _fieldErrors.Where(e => _shownFields.ContainsKey(e.Field)).Select(e => e.Field).Distinct().Count();

    /// <summary>
    /// The messages the summary shows: those about the item as a whole, and those of fields the form does not show
    /// (a field of a site's validator that this form has no box for), each text once.
    /// </summary>
    public IReadOnlyList<string> SummaryMessages => _errors
        .Concat(_fieldErrors.Where(e => !_shownFields.ContainsKey(e.Field)).Select(e => e.Message))
        .Distinct()
        .ToList();

    /// <summary>
    /// <see cref="SummaryMessages"/> without the messages of <paramref name="fields"/>: the fields the summary links
    /// though the form does not show them (<see cref="FormErrorSummaryField.Opens"/>), so they are not said twice.
    /// </summary>
    internal IReadOnlyList<string> SummaryMessagesExcept(IReadOnlySet<string> fields) => _errors
        .Concat(_fieldErrors.Where(e => !_shownFields.ContainsKey(e.Field) && !fields.Contains(e.Field)).Select(e => e.Message))
        .Distinct()
        .ToList();

    /// <summary>Removes every message, before the next save.</summary>
    public void Clear()
    {
        _focusRequested = false;
        if (!HasErrors)
        {
            return;
        }

        _errors.Clear();
        _fieldErrors.Clear();
        OnChanged();
    }

    /// <summary>Removes the messages of <paramref name="field"/>: its value was changed, so they may no longer hold.</summary>
    public void ClearField(string field)
    {
        if (_fieldErrors.RemoveAll(e => e.Field == field) > 0)
        {
            OnChanged();
        }
    }

    /// <summary>Adds a message about the item as a whole (the summary shows it).</summary>
    public void AddError(string message)
    {
        _errors.Add(message);
        OnChanged();
    }

    /// <summary>Adds a message that belongs to <paramref name="field"/>.</summary>
    public void AddFieldError(string field, string message)
    {
        _fieldErrors.Add(new ValidateFieldError(field, message));
        OnChanged();
    }

    /// <summary>Adds what an <c>IValidate&lt;T&gt;</c> found: its field messages by their fields, the others to the summary.</summary>
    public void Add(ValidateResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        _errors.AddRange(result.ErrorMessages);
        _fieldErrors.AddRange(result.FieldErrors);
        OnChanged();
    }

    /// <summary>
    /// Adds what a FluentValidation validator found: a failure's <c>PropertyName</c> (<c>Name</c>,
    /// <c>User.UserName</c>) is its field; one without goes to the summary.
    /// </summary>
    public void Add(ValidationResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        foreach (var failure in result.Errors)
        {
            if (string.IsNullOrEmpty(failure.PropertyName))
            {
                _errors.Add(failure.ErrorMessage);
            }
            else
            {
                _fieldErrors.Add(new ValidateFieldError(failure.PropertyName, failure.ErrorMessage));
            }
        }

        OnChanged();
    }

    /// <summary>
    /// Adds the error messages of a service's result that name a field this form shows (<see cref="ResultMessage.Field"/>),
    /// and gives back the others (the rest of the errors, and every warning, info and success message), for the caller
    /// to show as it did before (a notification). <paramref name="formFields"/> are the keys of fields the form has a box for
    /// that is not rendered now (a property on a tab Radzen renders only when it is open): their messages are kept for
    /// when it is shown, and counted, instead of becoming a notification.
    /// </summary>
    public IReadOnlyList<ResultMessage> Add(IEnumerable<ResultMessage> messages, IReadOnlyCollection<string>? formFields = null)
    {
        ArgumentNullException.ThrowIfNull(messages);
        var others = new List<ResultMessage>();
        var added = false;
        foreach (var message in messages)
        {
            if (message is { MessageType: ResultMessageType.Error, Field: { Length: > 0 } field } &&
                (_shownFields.ContainsKey(field) || formFields?.Contains(field) == true))
            {
                _fieldErrors.Add(new ValidateFieldError(field, message.Message));
                added = true;
            }
            else
            {
                others.Add(message);
            }
        }

        if (added)
        {
            OnChanged();
        }

        return others;
    }

    /// <summary>
    /// Moves the focus to the first field with a message once the form has rendered, or to the summary when no field
    /// shown has one. The form's <see cref="FormErrorSummary"/> does it; nothing happens when there is no message.
    /// </summary>
    public void FocusFirstError()
    {
        if (!HasErrors)
        {
            return;
        }

        _focusRequested = true;
        OnChanged();
    }

    /// <summary>
    /// The attributes that tie an input to its message: <c>aria-invalid="true"</c> and <c>aria-describedby</c> the
    /// message's id while <paramref name="field"/> has one (Radzen draws an invalid box from <c>aria-invalid</c> through
    /// ZauberCMS's stylesheet). Give the input's own description's id as <paramref name="describedBy"/> instead of an
    /// <c>aria-describedby</c> of its own, which would replace this one. <paramref name="inputId"/> is the input's
    /// <c>Name</c>, as the <see cref="FieldMessage"/>'s <c>For</c>.
    /// </summary>
    public IReadOnlyDictionary<string, object> InputAttributes(string inputId, string field, string? describedBy = null) =>
        InputAttributes(inputId, [field], describedBy);

    /// <summary>As <see cref="InputAttributes(string, string, string?)"/>, for an input whose message shows several fields.</summary>
    public IReadOnlyDictionary<string, object> InputAttributes(string inputId, IReadOnlyCollection<string> fields,
        string? describedBy = null)
    {
        var invalid = IsInvalid(fields);
        var describedByIds = string.IsNullOrWhiteSpace(describedBy) ? null : describedBy;
        if (invalid)
        {
            describedByIds = describedByIds == null ? MessageId(inputId) : $"{MessageId(inputId)} {describedByIds}";
        }

        // Both keys always, null when they do not apply (Blazor leaves a null attribute out): a component keeps the
        // attributes it was last given when none of its unmatched ones are left, so a valid input kept aria-invalid
        return new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["aria-invalid"] = invalid ? "true" : null!,
            ["aria-describedby"] = describedByIds!
        };
    }

    /// <summary>The id of the message under the input <paramref name="inputId"/> (its <c>aria-describedby</c>).</summary>
    public static string MessageId(string inputId) => $"{inputId}-error";

    /// <summary>Whether a focus was asked for since the last time this was called (the summary takes it).</summary>
    internal bool TakeFocusRequest()
    {
        var requested = _focusRequested;
        _focusRequested = false;
        return requested;
    }

    /// <summary>The fields with a message, each once, in the order their first message came.</summary>
    internal IEnumerable<string> InvalidFields => _fieldErrors.Select(e => e.Field).Distinct(StringComparer.Ordinal);

    /// <summary>
    /// The id of the message under <paramref name="field"/>'s input while a <see cref="FieldMessage"/> shows it (the
    /// input is described by it), for a link to the field; null when none shows it.
    /// </summary>
    internal string? MessageIdOf(string field) =>
        _shownFields.ContainsKey(field) && _inputIds.TryGetValue(field, out var inputId) ? MessageId(inputId) : null;

    /// <summary>
    /// A <see cref="FieldMessage"/> shows <paramref name="field"/> under the input <paramref name="inputId"/> (its
    /// <c>For</c>): its messages leave the summary.
    /// </summary>
    internal void Show(string field, string? inputId = null)
    {
        if (!string.IsNullOrEmpty(inputId))
        {
            _inputIds[field] = inputId;
        }

        _shownFields[field] = _shownFields.GetValueOrDefault(field) + 1;
        if (_shownFields[field] == 1 && IsInvalid(field))
        {
            OnChanged();
        }
    }

    /// <summary>A <see cref="FieldMessage"/> no longer shows <paramref name="field"/>.</summary>
    internal void Hide(string field)
    {
        if (!_shownFields.TryGetValue(field, out var count))
        {
            return;
        }

        if (count > 1)
        {
            _shownFields[field] = count - 1;
            return;
        }

        _shownFields.Remove(field);
        _inputIds.Remove(field);
        if (IsInvalid(field))
        {
            OnChanged();
        }
    }

    private void OnChanged() => Changed?.Invoke();
}
