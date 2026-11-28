namespace ZauberCMS.Core.Shared.Validation;

/// <summary>
/// The field keys of what a page, media item or user holds beyond its own properties, for a validator's
/// <c>AddFieldError</c> and a service's <c>AddMessage(…, field)</c>: the admin shows a message with one of these keys
/// under that field (Docs/AdminUI.md "Validation next to the field", Roadmap D230). A model's own property is keyed by its name
/// (<c>nameof(Content.Name)</c>), as FluentValidation keys it.
/// </summary>
public static class ValidationFields
{
    /// <summary>
    /// The value of a property on a page, block, media item or user: <paramref name="propertyTypeId"/> is the
    /// property's id on its content type or role (<c>PropertyType.Id</c>, a value's <c>ContentTypePropertyId</c>).
    /// </summary>
    public static string PropertyValue(Guid propertyTypeId) => $"PropertyData[{propertyTypeId:D}].Value";

    /// <summary>The name of a property being defined, on a content type's or role's page.</summary>
    public static string PropertyName(Guid propertyTypeId) => $"Properties[{propertyTypeId:D}].Name";

    /// <summary>
    /// The validation of a property being defined (its pattern, Roadmap D270), on a content type's or role's page:
    /// shown under the property's Validation button.
    /// </summary>
    public static string PropertyValidation(Guid propertyTypeId) => $"Properties[{propertyTypeId:D}].Validation";

    /// <summary>A dictionary item's text in one language (<c>LanguageText.LanguageId</c>).</summary>
    public static string DictionaryText(Guid languageId) => $"Texts[{languageId:D}].Value";
}
