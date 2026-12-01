using Microsoft.Extensions.Localization;
using ZauberCMS.Core.Content.Interfaces;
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
    public async Task<ValidateResult> Validate(Models.Content item)
    {
        var validateResult = new ValidateResult();
        if (item.Name.IsNullOrWhiteSpace())
        {
            validateResult.AddFieldError(nameof(Models.Content.Name), text["content_nameEmpty"]);
        }
        
        // This might be new content, so we need to get the content type manually! 
        var contentType = await contentService.GetContentTypeAsync(new GetContentTypeParameters { Id = item.ContentTypeId });
        if (contentType == null)
        {
            validateResult.ErrorMessages.Add(text["content_pageContentTypeNotFound"]);
        }
        else
        {
            var valuesInDict = item.PropertyData.ToDictionary(x => x.ContentTypePropertyId, x => x);
            // The page edits its compositions' properties too, so their "required" holds as the type's own (ZA-385)
            // By the one rule (ContentTypeCompositions, COMP-8)
            var compositionIds = ContentTypeCompositions.CompositionIdsOf(contentType).ToList();
            var compositions = compositionIds.Count == 0
                ? []
                : (await contentService.QueryContentTypesAsync(new QueryContentTypesParameters
                {
                    Ids = compositionIds, OnlyCompositions = true, AmountPerPage = compositionIds.Count
                })).Items;
            var properties = ContentTypeCompositions.PropertiesOf(contentType, compositions);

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
}