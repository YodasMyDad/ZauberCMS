using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ZauberCMS.Core.Languages.Models;
using ZauberCMS.Core.Languages.Parameters;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Core.Languages.Interfaces;

public interface ILanguageService
{
    Task<Language?> GetLanguageAsync(GetLanguageParameters parameters, CancellationToken cancellationToken = default);
    Task<HandlerResult<Language>> SaveLanguageAsync(SaveLanguageParameters parameters, CancellationToken cancellationToken = default);
    Task<PaginatedList<Language>> QueryLanguageAsync(QueryLanguageParameters parameters, CancellationToken cancellationToken = default);
    /// <summary>
    /// Deletes a language with its dictionary texts, in one change (Roadmap D430). Refused, with a message that says
    /// why, for the site's default language and while a page or a domain has it (<see cref="CanDeleteLanguageAsync"/>).
    /// </summary>
    Task<HandlerResult<Language?>> DeleteLanguageAsync(DeleteLanguageParameters parameters, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether <see cref="DeleteLanguageAsync"/> would delete the language, and what it would delete with it (Roadmap
    /// D430): success when it may go; a message that says why not (it is the default language, or names the pages
    /// and domains that have it) when it may not. The entity is what uses the language either way, null when there
    /// is no such language. Ask it before the question that confirms the delete.
    /// </summary>
    Task<HandlerResult<LanguageUsage>> CanDeleteLanguageAsync(DeleteLanguageParameters parameters, CancellationToken cancellationToken = default);

    /// <summary>
    /// What uses each of a list's languages, by language id (Roadmap D450): whether it is the default language and how
    /// many pages, domains and dictionary texts have it, in one grouped query per kind for the whole list (the
    /// Languages page's Default and Used by columns). The counts only: <see cref="LanguageUsage.Pages"/> and
    /// <see cref="LanguageUsage.DomainUrls"/> are empty here (<see cref="CanDeleteLanguageAsync"/> names them).
    /// </summary>
    Task<Dictionary<Guid, LanguageUsage>> GetLanguageUsagesAsync(GetLanguageUsagesParameters parameters, CancellationToken cancellationToken = default);

    Task<HandlerResult<LanguageDictionary>> SaveLanguageDictionaryAsync(SaveLanguageDictionaryParameters parameters, CancellationToken cancellationToken = default);
    Task<HandlerResult<LanguageDictionary?>> DeleteLanguageDictionaryAsync(DeleteLanguageDictionaryParameters parameters, CancellationToken cancellationToken = default);
    Task<Dictionary<string, Dictionary<string, string>>> GetCachedAllLanguageDictionariesAsync(GetCachedAllLanguageDictionariesParameters parameters, CancellationToken cancellationToken = default);
    Task<DataGridResult<LanguageDictionary>> GetDataGridLanguageDictionaryAsync(DataGridLanguageDictionaryParameters parameters, CancellationToken cancellationToken = default);
}