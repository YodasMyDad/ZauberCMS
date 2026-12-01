using Microsoft.Extensions.Localization;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Shared.Validation;
using ZauberCMS.Core.Shared.Validation.Interfaces;
using ZauberCMS.Core.Shared.Validation.Models;

namespace ZauberCMS.Core.Membership.Validation;

public class ValidateUser(IStringLocalizer<ZauberText> text) : IValidate<User>
{
    public Task<ValidateResult> Validate(User item)
    {
        var validateResult = new ValidateResult();
        if (item.UserName.IsNullOrWhiteSpace())
        {
            validateResult.AddFieldError(nameof(User.UserName), text["membership_nameRequired"]);
        }
        
        var roles = item!.UserRoles.Select(x => x.Role);
        var enumerable = roles as Role[] ?? roles.ToArray();
        var contentProperties = enumerable.SelectMany(x => x.Properties).ToList();
        var valuesInDict = item.PropertyData.ToDictionary(x => x.ContentTypePropertyId, x => x);
        foreach (var p in contentProperties)
        {
            valuesInDict.TryGetValue(p.Id, out var contentValue);
            if (contentValue == null)
            {
                continue;
            }

            // Required with its own message, else the pattern with its own (Umbraco's property validation, D270)
            if (p.IsRequired && PropertyPatterns.IsMissing(p, contentValue.Value))
            {
                validateResult.AddFieldError(ValidationFields.PropertyValue(p.Id),
                    PropertyPatterns.RequiredError(p, text["membership_propertyRequired", p.Name ?? string.Empty]));
            }
            else if (PropertyPatterns.PatternError(p, contentValue.Value, text) is { } patternError)
            {
                validateResult.AddFieldError(ValidationFields.PropertyValue(p.Id), patternError);
            }
        }

        return Task.FromResult(validateResult);
    }
}