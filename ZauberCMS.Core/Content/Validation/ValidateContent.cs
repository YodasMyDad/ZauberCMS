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
            var properties = contentType.ContentProperties.ToList();
            var compositionIds = contentType.CompositionIds.Where(id => id != contentType.Id).Distinct().ToList();
            if (compositionIds.Count > 0)
            {
                var compositions = await contentService.QueryContentTypesAsync(new QueryContentTypesParameters
                {
                    // As the page editor finds them
                    Ids = compositionIds, OnlyCompositions = true, AmountPerPage = compositionIds.Count
                });
                properties.AddRange(compositions.Items.SelectMany(x => x.ContentProperties)
                    .Where(x => properties.All(own => own.Id != x.Id)));
            }

            foreach (var p in properties)
            {
                valuesInDict.TryGetValue(p.Id, out var contentValue);
                if (contentValue == null)
                {
                    continue;
                }

                // Required with its own message, else the pattern with its own (Umbraco's property validation, D270)
                if (p.IsRequired && contentValue.Value.IsNullOrWhiteSpace())
                {
                    validateResult.AddFieldError(ValidationFields.PropertyValue(p.Id),
                        PropertyPatterns.RequiredError(p, text["content_propertyRequired", p.Name ?? string.Empty]));
                }
                else if (PropertyPatterns.PatternError(p, contentValue.Value, text) is { } patternError)
                {
                    validateResult.AddFieldError(ValidationFields.PropertyValue(p.Id), patternError);
                }
            }
        }
        
        return validateResult;
    }
}