using Microsoft.Extensions.Localization;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Shared.Validation;
using ZauberCMS.Core.Shared.Validation.Interfaces;
using ZauberCMS.Core.Shared.Validation.Models;

namespace ZauberCMS.Core.Content.Validation;

public class ValidateContentType(IStringLocalizer<ZauberText> text) : IValidate<ContentType>
{
    public Task<ValidateResult> Validate(ContentType item)
    {
        var validateResult = new ValidateResult();
        if (item.Name.IsNullOrWhiteSpace())
        {
            validateResult.AddFieldError(nameof(ContentType.Name), text["content_nameEmpty"]);
        }

        // Under each property that has no name, as Umbraco marks the property (Roadmap D230); a composition's shown on
        // the type is the composition's to name, and refused the type's save (ZA-451)
        foreach (var property in item.ContentProperties.Where(x => x.Name.IsNullOrWhiteSpace() && (item.IsComposition || !x.IsFromComposition)))
        {
            validateResult.AddFieldError(ValidationFields.PropertyName(property.Id), text["content_propertyNameRequired"]);
        }

        // A property with a name but no alias (Change alias emptied, or a name an alias can't be made from): its values
        // are read by the alias, so it is refused under its name, where the alias is shown (ZA-1289)
        foreach (var property in item.ContentProperties.Where(x => !x.Name.IsNullOrWhiteSpace() && x.Alias.IsNullOrWhiteSpace() &&
                                                                   (item.IsComposition || !x.IsFromComposition)))
        {
            validateResult.AddFieldError(ValidationFields.PropertyName(property.Id), text["content_propertyAliasRequired"]);
        }

        // A pattern .NET cannot read would refuse every page of the type: refused here, under its property (D270).
        // A composition's properties shown on the type are the composition's to correct
        PropertyPatterns.AddInvalidPatternErrors(validateResult,
            item.ContentProperties.Where(x => item.IsComposition || !x.IsFromComposition), text);

        return Task.FromResult(validateResult);
    }
}
