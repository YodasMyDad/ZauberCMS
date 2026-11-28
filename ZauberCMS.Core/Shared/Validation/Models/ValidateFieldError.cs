namespace ZauberCMS.Core.Shared.Validation.Models;

/// <summary>A validation message and the key of the field it belongs to (<see cref="ValidateResult.FieldErrors"/>).</summary>
public class ValidateFieldError
{
    public ValidateFieldError()
    {
    }

    public ValidateFieldError(string field, string message)
    {
        Field = field;
        Message = message;
    }

    /// <summary>The field's key: a property name (<c>Name</c>), a path (<c>User.UserName</c>) or a <see cref="ValidationFields"/> key.</summary>
    public string Field { get; set; } = string.Empty;

    /// <summary>The text shown under the field, in the reader's language (Roadmap D92).</summary>
    public string Message { get; set; } = string.Empty;
}
