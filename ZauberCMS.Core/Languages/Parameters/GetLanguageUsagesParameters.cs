namespace ZauberCMS.Core.Languages.Parameters;

/// <summary>Which languages <c>ILanguageService.GetLanguageUsagesAsync</c> counts the uses of (a list's languages).</summary>
public class GetLanguageUsagesParameters
{
    /// <summary>The languages' ids; one that is not a language is left out of the result.</summary>
    public List<Guid> LanguageIds { get; set; } = [];
}
