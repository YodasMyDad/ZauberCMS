using Microsoft.Extensions.Localization;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Shared.Validation;
using ZauberCMS.Core.Shared.Validation.Interfaces;
using ZauberCMS.Core.Shared.Validation.Models;

namespace ZauberCMS.Core.Content.Validation;

public class ValidateContent(IContentService contentService, IStringLocalizer<ZauberText> text)
    : IValidate<Models.Content>
{
    /// <summary>
    /// A type's properties with its compositions' (null: no such type), read once per type by whoever checks many items
    /// in one run: the page save's check of its blocks (UI redesign R4.18) gives the types its walk read, so a page of
    /// many blocks is not one query per block. Unset, each item's type is read through <see cref="IContentService"/>.
    /// </summary>
    internal Func<Guid, Task<IReadOnlyList<PropertyType>?>>? PropertiesOfType { get; set; }

    public async Task<ValidateResult> Validate(Models.Content item)
    {
        var validateResult = new ValidateResult();
        if (item.Name.IsNullOrWhiteSpace())
        {
            validateResult.AddFieldError(nameof(Models.Content.Name), text["content_nameEmpty"]);
        }
        
        // This might be new content, so we need to get the content type manually! 
        var properties = PropertiesOfType != null
            ? await PropertiesOfType(item.ContentTypeId)
            : await LoadPropertiesAsync(item.ContentTypeId);
        if (properties == null)
        {
            validateResult.ErrorMessages.Add(text["content_pageContentTypeNotFound"]);
        }
        else
        {
            var valuesInDict = item.PropertyData.ToDictionary(x => x.ContentTypePropertyId, x => x);
            foreach (var p in properties)
            {
                // A property with no value row (added to the type after the page was saved, the page checked as stored
                // by the tree's Publish) is empty, as the editor's row for it is: a required one is refused (ZA-720)
                valuesInDict.TryGetValue(p.Id, out var contentValue);
                var value = contentValue?.Value;

                // Required with its own message, else the pattern with its own (Umbraco's property validation, D270)
                if (p.IsRequired && PropertyPatterns.IsMissing(p, value))
                {
                    validateResult.AddFieldError(ValidationFields.PropertyValue(p.Id),
                        PropertyPatterns.RequiredError(p, text["content_propertyRequired", p.Name ?? string.Empty]));
                }
                else if (PropertyPatterns.PatternError(p, value, text) is { } patternError)
                {
                    validateResult.AddFieldError(ValidationFields.PropertyValue(p.Id), patternError);
                }
            }
        }
        
        return validateResult;
    }

    // The type and its compositions' properties: the page edits its compositions' properties too, so their "required"
    // holds as the type's own (ZA-385), by the one rule (ContentTypeCompositions, COMP-8)
    private async Task<IReadOnlyList<PropertyType>?> LoadPropertiesAsync(Guid contentTypeId)
    {
        var contentType = await contentService.GetContentTypeAsync(new GetContentTypeParameters { Id = contentTypeId });
        if (contentType == null)
        {
            return null;
        }

        var compositionIds = ContentTypeCompositions.CompositionIdsOf(contentType).ToList();
        var compositions = compositionIds.Count == 0
            ? []
            : (await contentService.QueryContentTypesAsync(new QueryContentTypesParameters
            {
                Ids = compositionIds, OnlyCompositions = true, AmountPerPage = compositionIds.Count
            })).Items;
        return ContentTypeCompositions.PropertiesOf(contentType, compositions);
    }
}
