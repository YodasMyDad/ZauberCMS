using Microsoft.Extensions.Localization;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Shared.Validation;
using ZauberCMS.Core.Shared.Validation.Interfaces;
using ZauberCMS.Core.Shared.Validation.Models;

namespace ZauberCMS.Core.Membership.Validation;

public class ValidateRole(IStringLocalizer<ZauberText> text) : IValidate<Role>
{
    public Task<ValidateResult> Validate(Role item)
    {
        var validateResult = new ValidateResult();
        
        if (item.Name.IsNullOrWhiteSpace())
        {
            validateResult.AddFieldError(nameof(Role.Name), text["membership_nameRequired"]);
        }

        // Under each property that has no name (Roadmap D230)
        foreach (var property in item.Properties.Where(x => x.Name.IsNullOrWhiteSpace()))
        {
            validateResult.AddFieldError(ValidationFields.PropertyName(property.Id), text["membership_propertyNameRequired"]);
        }

        // A pattern .NET cannot read would refuse every user in the role: refused here, under its property (D270)
        PropertyPatterns.AddInvalidPatternErrors(validateResult, item.Properties, text);

        return Task.FromResult(validateResult);
    }
}
