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
    /// The value of a settings property of a block, on the page that holds the block (UI redesign R4.10d, R4.18,
    /// ZA-1364): <paramref name="blockId"/> is the block's content id, <paramref name="propertyTypeId"/> the property's
    /// id on the block's settings element type (<see cref="Guid.Empty"/> for a whole-settings error). Kept distinct from
    /// <see cref="BlockPropertyValue"/> so a property shared between a block and its settings type (via a composition or
    /// the same element type) keeps its own key.
    /// </summary>
    public static string BlockSettingsPropertyValue(Guid blockId, Guid propertyTypeId) =>
        $"Blocks[{blockId:D}].Settings.PropertyData[{propertyTypeId:D}].Value";

    /// <summary>
    /// The block and property a <see cref="BlockPropertyValue"/> or <see cref="BlockSettingsPropertyValue"/> key names;
    /// false for any other key.
    /// </summary>
    public static bool TryParseBlockPropertyValue(string? field, out Guid blockId, out Guid propertyTypeId) =>
        TryParseBlockPropertyValue(field, out blockId, out propertyTypeId, out _);

    /// <summary>
    /// The block, property and whether it sits on the block's settings row for a <see cref="BlockPropertyValue"/> or
    /// <see cref="BlockSettingsPropertyValue"/> key; false for any other key.
    /// </summary>
    public static bool TryParseBlockPropertyValue(string? field, out Guid blockId, out Guid propertyTypeId,
        out bool inSettings)
    {
        blockId = propertyTypeId = Guid.Empty;
        inSettings = false;
        const string blocks = "Blocks[";
        const string contentMiddle = "].PropertyData[";
        const string settingsMiddle = "].Settings.PropertyData[";
        const string end = "].Value";
        if (field == null || !field.StartsWith(blocks, StringComparison.Ordinal) ||
            !field.EndsWith(end, StringComparison.Ordinal))
        {
            return false;
        }

        var inner = field[blocks.Length..^end.Length];
        string middle;
        var split = inner.IndexOf(settingsMiddle, StringComparison.Ordinal);
        if (split > 0)
        {
            middle = settingsMiddle;
            inSettings = true;
        }
        else
        {
            split = inner.IndexOf(contentMiddle, StringComparison.Ordinal);
            if (split <= 0)
            {
                return false;
            }

            middle = contentMiddle;
        }

        if (!Guid.TryParse(inner[..split], out blockId) ||
            !Guid.TryParse(inner[(split + middle.Length)..], out propertyTypeId))
        {
            blockId = propertyTypeId = Guid.Empty;
            inSettings = false;
            return false;
        }

        return true;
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
