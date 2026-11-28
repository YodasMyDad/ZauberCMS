using Microsoft.Extensions.Localization;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Languages.Models;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Shared.Validation;
using ZauberCMS.Core.Shared.Validation.Interfaces;
using ZauberCMS.Core.Shared.Validation.Models;

namespace ZauberCMS.Core.Languages.Validation;

public class ValidateLanguageDictionary(IStringLocalizer<ZauberText> text) : IValidate<LanguageDictionary>
{
    public Task<ValidateResult> Validate(LanguageDictionary item)
    {
        var validateResult = new ValidateResult();
        if (item.Key.IsNullOrWhiteSpace())
        {
            validateResult.AddFieldError(nameof(LanguageDictionary.Key), text["languages_dictionaryKeyRequired"]);
        }
        
        // Every language's text, each under its own box (Roadmap D230)
        foreach (var languageText in item.Texts.Where(x => x.Value.IsNullOrWhiteSpace()))
        {
            validateResult.AddFieldError(ValidationFields.DictionaryText(languageText.LanguageId),
                text["languages_dictionaryValueRequired"]);
        }
        
        return Task.FromResult(validateResult);
    }
}
