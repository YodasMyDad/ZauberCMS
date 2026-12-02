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

    /// <summary>
    /// The value of a property of a block, on the page that holds the block (a page's save refuses a list inside a
    /// block under it, UI redesign R4.7): <paramref name="blockId"/> is the block's content id,
    /// <paramref name="propertyTypeId"/> the property's id on the block's element type. In the block's own editor the
    /// same value is keyed <see cref="PropertyValue"/>.
    /// </summary>
    public static string BlockPropertyValue(Guid blockId, Guid propertyTypeId) =>
        $"Blocks[{blockId:D}].PropertyData[{propertyTypeId:D}].Value";

    /// <summary>
    /// The block and property a <see cref="BlockPropertyValue"/> key names; false for any other key.
    /// </summary>
    public static bool TryParseBlockPropertyValue(string? field, out Guid blockId, out Guid propertyTypeId)
    {
        blockId = propertyTypeId = Guid.Empty;
        const string blocks = "Blocks[";
        const string middle = "].PropertyData[";
        const string end = "].Value";
        if (field == null || !field.StartsWith(blocks, StringComparison.Ordinal) ||
            !field.EndsWith(end, StringComparison.Ordinal))
        {
            return false;
        }

        var inner = field[blocks.Length..^end.Length];
        var split = inner.IndexOf(middle, StringComparison.Ordinal);
        return split > 0 && Guid.TryParse(inner[..split], out blockId) &&
               Guid.TryParse(inner[(split + middle.Length)..], out propertyTypeId);
    }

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
