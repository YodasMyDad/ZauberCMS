
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System.Linq.Dynamic.Core;
using ZauberCMS.Core.Audit.Interfaces;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Languages.Interfaces;
using ZauberCMS.Core.Languages.Models;
using ZauberCMS.Core.Languages.Parameters;
using ZauberCMS.Core.Languages.Mapping;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Services;
using ZauberCMS.Core.Shared.Validation;

namespace ZauberCMS.Core.Languages.Services;

public class LanguageService(
    IServiceScopeFactory serviceScopeFactory,
    ICacheService cacheService,
    ICurrentUserAccessor currentUserAccessor,
    ExtensionManager extensionManager,
    IStringLocalizer<ZauberText> text)
    : ILanguageService
{
    /// <summary>
    /// Retrieves a language by id or ISO code.
    /// </summary>
    /// <param name="parameters">Id or ISO code, and tracking flag.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Language or null.</returns>
    public async Task<Language?> GetLanguageAsync(GetLanguageParameters parameters, CancellationToken cancellationToken = default)
    {
        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
        var query = dbContext.Languages.AsQueryable();

        if (parameters.AsNoTracking)
        {
            query = query.AsNoTracking();
        }

        if (parameters.LanguageIsoCode != null)
        {
            return await query.FirstOrDefaultAsync(x => x.LanguageIsoCode == parameters.LanguageIsoCode, cancellationToken: cancellationToken);
        }

        if (parameters.Id != null)
        {
            return await query.FirstOrDefaultAsync(x => x.Id == parameters.Id, cancellationToken: cancellationToken);
        }

        // Should never get here
        return await query.FirstOrDefaultAsync(cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Creates or updates a language from a CultureInfo. Prevents duplicates and logs audit.
    /// </summary>
    /// <param name="parameters">CultureInfo and optional id to update.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Result including success and messages.</returns>
    public async Task<HandlerResult<Language>> SaveLanguageAsync(SaveLanguageParameters parameters, CancellationToken cancellationToken = default)
    {
        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
        var user = await currentUserAccessor.GetUserAsync(cancellationToken);
        var handlerResult = new HandlerResult<Language>();

        if (parameters.CultureInfo != null)
        {
            var isUpdate = false;

            var language = new Language();
            if (parameters.Id != null)
            {
                var lang = await dbContext.Languages.FirstOrDefaultAsync(x => x.Id == parameters.Id, cancellationToken);
                if (lang != null)
                {
                    if (parameters.CultureInfo.Name == lang.LanguageIsoCode)
                    {
                        // Just return if they are trying to save the same culture
                        handlerResult.Success = true;
                        return handlerResult;
                    }

                    isUpdate = true;
                    language = lang;
                }
                else
                {
                    // Caller asked to update a specific language id but it doesn't exist —
                    // don't silently fall through and create a new one with that id, that's
                    // not what the caller asked for.
                    handlerResult.AddMessage(text["languages_languageNotFound"], ResultMessageType.Error);
                    return handlerResult;
                }
            }

            // Does this already exist (excluding the language we're currently updating)
            var existing = await dbContext.Languages.FirstOrDefaultAsync(x =>
                x.LanguageIsoCode == parameters.CultureInfo.Name && x.Id != language.Id, cancellationToken);
            if (existing != null)
            {
                handlerResult.AddMessage(text["languages_languageExists"], ResultMessageType.Error,
                    nameof(SaveLanguageParameters.CultureInfo));
                return handlerResult;
            }

            // The code it had: what holds the language by its code follows the change (below)
            var previousCode = isUpdate ? language.LanguageIsoCode : null;
            language.LanguageCultureName = parameters.CultureInfo.EnglishName;
            language.LanguageIsoCode = parameters.CultureInfo.Name;

            if (!isUpdate)
            {
                dbContext.Languages.Add(language);
            }
            else
            {
                language.DateUpdated = DateTime.UtcNow;
            }

            var auditService = scope.ServiceProvider.GetRequiredService<IAuditService>();
            await user.AddAudit(language, $"Language ({language.LanguageCultureName})",
                isUpdate ? AuditExtensions.AuditAction.Update : AuditExtensions.AuditAction.Create, auditService,
                cancellationToken);
            var saved = await dbContext.SaveChangesAndLog(language, handlerResult, cacheService, extensionManager, cancellationToken);
            if (saved.Success)
            {
                // Cached front-end pages hold their language
                cacheService.ClearCachedItemsWithPrefix(nameof(Content.Models.Content));
                if (previousCode != null)
                {
                    await FollowCodeChangeAsync(scope.ServiceProvider, previousCode, language.LanguageIsoCode);
                }
            }

            return saved;
        }

        handlerResult.AddMessage(text["languages_cultureMissing"], ResultMessageType.Error,
            nameof(SaveLanguageParameters.CultureInfo));
        return handlerResult;
    }

    /// <summary>
    /// Queries languages with filtering, ordering and paging.
    /// </summary>
    /// <param name="parameters">Query options including ids and ISO codes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Paged list of languages.</returns>
    public async Task<PaginatedList<Language>> QueryLanguageAsync(QueryLanguageParameters parameters, CancellationToken cancellationToken = default)
    {
        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
        var query = dbContext.Languages.AsQueryable();

        if (parameters.Query != null)
        {
            query = parameters.Query.Invoke();
        }
        else
        {
            if (parameters.AsNoTracking)
            {
                query = query.AsNoTracking();
            }

            var idCount = parameters.Ids.Count;
            if (parameters.Ids.Count != 0)
            {
                query = query.Where(x => parameters.Ids.Contains(x.Id));
                parameters.AmountPerPage = idCount;
            }

            if (parameters.LanguageIsoCodes.Count != 0)
            {
                query = query.Where(x =>
                    x.LanguageIsoCode != null && parameters.LanguageIsoCodes.Contains(x.LanguageIsoCode));
            }
        }

        if (parameters.WhereClause != null)
        {
            query = query.Where(parameters.WhereClause);
        }

        query = parameters.OrderBy switch
        {
            GetLanguageOrderBy.DateCreated => query.OrderBy(p => p.DateCreated),
            GetLanguageOrderBy.DateCreatedDescending => query.OrderByDescending(p => p.DateCreated),
            GetLanguageOrderBy.LanguageIsoCode => query.OrderBy(p => p.LanguageIsoCode),
            GetLanguageOrderBy.LanguageCultureName => query.OrderBy(p => p.LanguageCultureName),
            _ => query.OrderByDescending(p => p.DateCreated)
        };

        return await query.ToPaginatedListAsync(parameters.PageIndex, parameters.AmountPerPage, cancellationToken);
    }

    /// <summary>
    /// Deletes a language by id or ISO code, with its dictionary texts, in one change; logs audit. Refused, with a
    /// message that says why, for the site's default language and while a page or a domain has it (Roadmap D430):
    /// a page here is never a variant of another, so a delete would remove the page itself, which Umbraco never does.
    /// </summary>
    /// <param name="parameters">Id or ISO code to delete.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Result including success and messages.</returns>
    public async Task<HandlerResult<Language?>> DeleteLanguageAsync(DeleteLanguageParameters parameters, CancellationToken cancellationToken = default)
    {
        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
        var handlerResult = new HandlerResult<Language?>();

        var language = await FindLanguageAsync(dbContext.Languages, parameters, cancellationToken);
        if (language == null)
        {
            handlerResult.AddMessage(text["languages_languageNotFound"], ResultMessageType.Error);
            return handlerResult;
        }

        var refusal = DeleteRefusal(await GetUsageAsync(scope.ServiceProvider, dbContext, language, cancellationToken));
        if (refusal != null)
        {
            handlerResult.AddMessage(refusal, ResultMessageType.Error);
            return handlerResult;
        }

        // Its dictionary texts go with it, in the same change, so their save hooks run (Umbraco deletes a language's
        // dictionary values with it); the dictionary items stay, with their texts in the other languages
        var texts = await dbContext.LanguageTexts.Where(x => x.LanguageId == language.Id).ToListAsync(cancellationToken);
        dbContext.LanguageTexts.RemoveRange(texts);

        // The audit row is part of the change, so a refused or failed delete leaves none (AGENTS.md rule 5)
        var user = await currentUserAccessor.GetUserAsync(cancellationToken);
        if (user != null)
        {
            dbContext.Audits.Add(new Audit.Models.Audit
            {
                Description = $"{user.Name} Deleted Language ({language.LanguageCultureName})"
            });
        }

        dbContext.Languages.Remove(language);

        var deleted = await dbContext.SaveChangesAndLog(language, handlerResult, cacheService, extensionManager, cancellationToken);
        if (deleted.Success)
        {
            // Cached front-end pages hold their language, and the cached dictionary holds every language's texts
            cacheService.ClearCachedItemsWithPrefix(nameof(Content.Models.Content));
            cacheService.ClearCachedItemsWithPrefix(nameof(LanguageDictionary));
            return deleted;
        }

        // A page or domain given the language since the check fails the save on its foreign key: say what uses it,
        // never the database's words (ZA-548). A save hook's refusal and a conflict keep their own messages; anything
        // else the save met is in the log
        var now = DeleteRefusal(await GetUsageAsync(scope.ServiceProvider, dbContext, language, cancellationToken));
        string[] ownMessages = [text["shared_saveAbandoned"].Value, text["shared_changedBySomeoneElse"].Value];
        if (now != null)
        {
            deleted.Messages = [new ResultMessage(now, ResultMessageType.Error)];
        }
        else if (deleted.Messages.Any(m => !ownMessages.Contains(m.Message, StringComparer.Ordinal)))
        {
            deleted.Messages = [new ResultMessage(text["languages_deleteFailed",
                language.LanguageCultureName ?? language.LanguageIsoCode ?? string.Empty].Value, ResultMessageType.Error)];
        }

        return deleted;
    }

    /// <summary>
    /// Whether <see cref="DeleteLanguageAsync"/> would delete the language, and what it would delete with it (Roadmap
    /// D430). The entity is what uses the language, also when the delete is refused (null when there is no such
    /// language); the message says why it is refused, in the caller's language.
    /// </summary>
    /// <param name="parameters">Id or ISO code of the language.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async Task<HandlerResult<LanguageUsage>> CanDeleteLanguageAsync(DeleteLanguageParameters parameters, CancellationToken cancellationToken = default)
    {
        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
        var handlerResult = new HandlerResult<LanguageUsage>();

        var language = await FindLanguageAsync(dbContext.Languages.AsNoTracking(), parameters, cancellationToken);
        if (language == null)
        {
            handlerResult.AddMessage(text["languages_languageNotFound"], ResultMessageType.Error);
            return handlerResult;
        }

        var usage = await GetUsageAsync(scope.ServiceProvider, dbContext, language, cancellationToken);
        handlerResult.Entity = usage;
        var refusal = DeleteRefusal(usage);
        if (refusal != null)
        {
            handlerResult.AddMessage(refusal, ResultMessageType.Error);
            return handlerResult;
        }

        handlerResult.Success = true;
        return handlerResult;
    }

    /// <summary>
    /// What uses each of a list's languages (Roadmap D450): the default flag and the counts of pages (the recycle
    /// bin's too), domains and dictionary texts, in one grouped query per kind; the names are not read.
    /// </summary>
    /// <param name="parameters">The languages' ids.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async Task<Dictionary<Guid, LanguageUsage>> GetLanguageUsagesAsync(GetLanguageUsagesParameters parameters,
        CancellationToken cancellationToken = default)
    {
        var ids = parameters.LanguageIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
        var languages = await dbContext.Languages.AsNoTracking().Where(l => ids.Contains(l.Id))
            .ToListAsync(cancellationToken);
        if (languages.Count == 0)
        {
            return [];
        }

        var defaultLanguage = await DefaultLanguageAsync(scope.ServiceProvider);

        // A query per kind for the whole list: one per language and kind was a list's N+1
        List<Guid?> pageLanguageIds = [.. ids.Select(id => (Guid?)id)];
        var pages = await dbContext.Contents.AsNoTracking()
            .Where(c => pageLanguageIds.Contains(c.LanguageId))
            .GroupBy(c => c.LanguageId)
            .Select(g => new { LanguageId = g.Key, Count = g.Count(), InRecycleBin = g.Count(c => c.Deleted) })
            .ToListAsync(cancellationToken);
        var domains = await dbContext.Domains.AsNoTracking()
            .Where(d => ids.Contains(d.LanguageId))
            .GroupBy(d => d.LanguageId)
            .Select(g => new { LanguageId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.LanguageId, x => x.Count, cancellationToken);
        var texts = await dbContext.LanguageTexts.AsNoTracking()
            .Where(t => ids.Contains(t.LanguageId))
            .GroupBy(t => t.LanguageId)
            .Select(g => new { LanguageId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.LanguageId, x => x.Count, cancellationToken);

        return languages.ToDictionary(l => l.Id, l =>
        {
            var languagePages = pages.Find(p => p.LanguageId == l.Id);
            return new LanguageUsage
            {
                Language = l,
                IsDefaultLanguage = IsDefault(l, defaultLanguage),
                PageCount = languagePages?.Count ?? 0,
                RecycleBinPageCount = languagePages?.InRecycleBin ?? 0,
                DomainCount = domains.GetValueOrDefault(l.Id),
                DictionaryTextCount = texts.GetValueOrDefault(l.Id)
            };
        });
    }

    // The site's default language: Global Settings' DefaultLanguage, else Zauber:AdminDefaultLanguage (the language of
    // pages that have none of their own)
    private static async Task<string?> DefaultLanguageAsync(IServiceProvider services)
    {
        var globalSettings = await services.GetRequiredService<Data.Interfaces.IDataService>().GetGlobalSettings();
        return string.IsNullOrWhiteSpace(globalSettings.DefaultLanguage)
            ? services.GetRequiredService<Microsoft.Extensions.Options.IOptions<Settings.ZauberSettings>>().Value.AdminDefaultLanguage
            : globalSettings.DefaultLanguage;
    }

    private static bool IsDefault(Language language, string? defaultLanguage) =>
        string.Equals(language.LanguageIsoCode?.Trim(), defaultLanguage?.Trim(), StringComparison.OrdinalIgnoreCase);

    // A language whose culture changed (en-US to en-GB) is still the one its pages, domains and dictionary texts point at
    // by id; what holds it by its code follows (ZA-583): the default language setting, the cached domains (each with
    // its language) and the cached dictionary (by code)
    private async Task FollowCodeChangeAsync(IServiceProvider services, string previousCode, string? newCode)
    {
        var dataService = services.GetRequiredService<Data.Interfaces.IDataService>();
        var globalSettings = await dataService.GetGlobalSettings();
        if (newCode != null && string.Equals(globalSettings.DefaultLanguage?.Trim(), previousCode, StringComparison.OrdinalIgnoreCase))
        {
            globalSettings.DefaultLanguage = newCode;
            await dataService.SaveGlobalSettings(globalSettings);
        }

        cacheService.ClearCachedItemsWithPrefix(nameof(Content.Models.Domain));
        cacheService.ClearCachedItemsWithPrefix(nameof(LanguageDictionary));
    }

    // How many names a refusal lists before "and N more"
    private const int UsageNamesShown = 5;

    private static Task<Language?> FindLanguageAsync(IQueryable<Language> languages, DeleteLanguageParameters parameters,
        CancellationToken cancellationToken) =>
        parameters.Id != null
            ? languages.FirstOrDefaultAsync(l => l.Id == parameters.Id, cancellationToken)
            : parameters.LanguageIsoCode != null
                ? languages.FirstOrDefaultAsync(l => l.LanguageIsoCode == parameters.LanguageIsoCode, cancellationToken)
                : Task.FromResult<Language?>(null);

    // What uses the language: the default language setting, pages (Content.LanguageId), domains, dictionary texts. These
    // are the only rows that refer to a language
    private static async Task<LanguageUsage> GetUsageAsync(IServiceProvider services, IZauberDbContext dbContext,
        Language language, CancellationToken cancellationToken)
    {
        var defaultLanguage = await DefaultLanguageAsync(services);

        var pages = dbContext.Contents.AsNoTracking().Where(c => c.LanguageId == language.Id);
        var pageCount = await pages.CountAsync(cancellationToken);
        var shownPages = pageCount == 0
            ? []
            : await pages.OrderBy(c => c.Deleted).ThenBy(c => c.Name).ThenBy(c => c.Id)
                .Take(UsageNamesShown)
                .Select(c => new LanguageUsagePage(c.Id, c.Name, c.Deleted))
                .ToListAsync(cancellationToken);

        var domains = dbContext.Domains.AsNoTracking().Where(d => d.LanguageId == language.Id);
        var domainCount = await domains.CountAsync(cancellationToken);
        var shownDomains = domainCount == 0
            ? []
            : await domains.OrderBy(d => d.Url).ThenBy(d => d.Id)
                .Take(UsageNamesShown)
                .Select(d => d.Url ?? string.Empty)
                .ToListAsync(cancellationToken);

        return new LanguageUsage
        {
            Language = language,
            IsDefaultLanguage = IsDefault(language, defaultLanguage),
            PageCount = pageCount,
            RecycleBinPageCount = pageCount == 0 ? 0 : await pages.CountAsync(c => c.Deleted, cancellationToken),
            Pages = shownPages,
            DomainCount = domainCount,
            DomainUrls = shownDomains,
            DictionaryTextCount = await dbContext.LanguageTexts.AsNoTracking()
                .CountAsync(t => t.LanguageId == language.Id, cancellationToken)
        };
    }

    // Why the language may not be deleted, in the caller's language; null when it may
    private string? DeleteRefusal(LanguageUsage usage)
    {
        var name = usage.Language.LanguageCultureName ?? usage.Language.LanguageIsoCode ?? string.Empty;
        if (usage.IsDefaultLanguage)
        {
            return text["languages_deleteRefusedDefault", name].Value;
        }

        var usedBy = new List<string>();
        if (usage.PageCount > 0)
        {
            var pageNames = usage.Pages.Select(p =>
            {
                var pageName = string.IsNullOrWhiteSpace(p.Name) ? text["languages_usageNoName"].Value : p.Name;
                return p.InRecycleBin ? text["languages_usageInRecycleBin", pageName].Value : pageName;
            });
            usedBy.Add(text.Plural("languages_usagePages", usage.PageCount, Names(pageNames, usage.PageCount)).Value);
        }

        if (usage.DomainCount > 0)
        {
            usedBy.Add(text.Plural("languages_usageDomains", usage.DomainCount, Names(usage.DomainUrls, usage.DomainCount)).Value);
        }

        if (usedBy.Count == 0)
        {
            return null;
        }

        var what = usedBy.Count == 1 ? usedBy[0] : text["languages_usagePagesAndDomains", usedBy[0], usedBy[1]].Value;
        // Culture & Domains is not in the recycle bin's menu: a page there keeps the language until it is deleted
        return usage.RecycleBinPageCount > 0
            ? text["languages_deleteRefusedInUseRecycleBin", name, what].Value
            : text["languages_deleteRefusedInUse", name, what].Value;
    }

    private string Names(IEnumerable<string> shown, int total)
    {
        var list = shown.ToList();
        var names = string.Join(", ", list);
        return total > list.Count ? text.Plural("languages_usageNamesAndMore", total - list.Count, names).Value : names;
    }

    /// <summary>
    /// Creates or updates a language dictionary and its texts. Clears relevant cache.
    /// </summary>
    /// <param name="parameters">Dictionary with texts to save.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Result including success and messages.</returns>
    public async Task<HandlerResult<LanguageDictionary>> SaveLanguageDictionaryAsync(SaveLanguageDictionaryParameters parameters, CancellationToken cancellationToken = default)
    {
        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
        var user = await currentUserAccessor.GetUserAsync(cancellationToken);
        var handlerResult = new HandlerResult<LanguageDictionary>();

        if (parameters.LanguageDictionary != null)
        {
            // A key names one item: a second one with the same key, in any case, would leave the site using whichever
            // it met first (ZA-319). Umbraco refuses a duplicate dictionary key in the same way
            var key = parameters.LanguageDictionary.Key?.Trim();
            if (!string.IsNullOrEmpty(key))
            {
                // Compared here, not in SQL: SQLite's LOWER() folds ASCII only, and a stored key may have spaces round
                // it. The keys are short and a dictionary save is rare
                parameters.LanguageDictionary.Key = key;
                var dictionaryId = parameters.LanguageDictionary.Id;
                var keys = await dbContext.LanguageDictionaries.AsNoTracking()
                    .Where(x => x.Id != dictionaryId)
                    .Select(x => x.Key)
                    .ToListAsync(cancellationToken);
                var taken = keys.Any(k => string.Equals(k?.Trim(), key, StringComparison.OrdinalIgnoreCase));
                if (taken)
                {
                    handlerResult.Success = false;
                    handlerResult.AddMessage(text["languages_dictionaryKeyExists", key], ResultMessageType.Error,
                        nameof(LanguageDictionary.Key));
                    return handlerResult;
                }
            }

            // A text in a language deleted since the panel opened has nowhere to go: it is left out, not refused by the
            // database's foreign key half-way through the save, after the item (ZA-584)
            var languageIds = await dbContext.Languages.AsNoTracking().Select(x => x.Id).ToListAsync(cancellationToken);
            var langTexts = parameters.LanguageDictionary.Texts.Where(t => languageIds.Contains(t.LanguageId)).ToList();

            // The texts are saved one by one after the item: one longer than its column is refused before anything is
            // written, under its language's box (ZA-361, D281), not after the item and the texts before it are saved
            if (dbContext is DbContext db)
            {
                foreach (var languageText in langTexts)
                {
                    if (ColumnLengths.Find(db, languageText) is { } tooLong)
                    {
                        handlerResult.Success = false;
                        handlerResult.AddMessage(
                            text["shared_valueTooLong", tooLong.Field, tooLong.Length, tooLong.MaxLength],
                            ResultMessageType.Error, ValidationFields.DictionaryText(languageText.LanguageId));
                        return handlerResult;
                    }
                }
            }

            parameters.LanguageDictionary.Texts = [];

            // Save the language dictionary first
            var langDictionary =
                await dbContext.LanguageDictionaries.FirstOrDefaultAsync(x => x.Id == parameters.LanguageDictionary.Id, cancellationToken);
            if (langDictionary == null)
            {
                // Copies, not the caller's objects: tracked, they are tied to this save, and a panel that saves the same
                // item again after a refusal (ZA-380) would add a second instance of it (ZA-384)
                langDictionary = parameters.LanguageDictionary.MapToNew();
                dbContext.LanguageDictionaries.Add(langDictionary);
            }
            else
            {
                parameters.LanguageDictionary.MapTo(langDictionary);
            }

            var auditService = scope.ServiceProvider.GetRequiredService<IAuditService>();
            await user.AddAudit(langDictionary, $"Language Dictionary ({langDictionary.Key})",
                AuditExtensions.AuditAction.Update, auditService,
                cancellationToken);
            handlerResult = await dbContext.SaveChangesAndLog(langDictionary, handlerResult, cacheService, extensionManager, cancellationToken);
            if (handlerResult.Success)
            {
                var langTextResult = new HandlerResult<LanguageText>();
                foreach (var languageText in langTexts)
                {
                    var lt = await dbContext.LanguageTexts.FirstOrDefaultAsync(x => x.Id == languageText.Id, cancellationToken);
                    if (lt == null)
                    {
                        lt = languageText.MapTo(new LanguageText());
                        dbContext.LanguageTexts.Add(lt);
                    }
                    else
                    {
                        languageText.MapTo(lt);
                    }

                    var saveResult = await dbContext.SaveChangesAndLog(lt, langTextResult, cacheService, extensionManager, cancellationToken);
                    if (!saveResult.Success)
                    {
                        handlerResult.Success = false;
                        handlerResult.Messages = saveResult.Messages;
                        return handlerResult;
                    }
                }
            }
            else
            {
                return handlerResult;
            }

            // Clear Cache
            cacheService.ClearCachedItemsWithPrefix(nameof(LanguageDictionary));
            return handlerResult;
        }

        handlerResult.Success = false;
        return handlerResult;
    }

    /// <summary>
    /// Deletes a language dictionary by id and logs audit.
    /// </summary>
    /// <param name="parameters">Dictionary id to delete.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Result including success and messages.</returns>
    public async Task<HandlerResult<LanguageDictionary?>> DeleteLanguageDictionaryAsync(DeleteLanguageDictionaryParameters parameters, CancellationToken cancellationToken = default)
    {
        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
        var auditService = scope.ServiceProvider.GetRequiredService<IAuditService>();
        var user = await currentUserAccessor.GetUserAsync(cancellationToken);
        var handlerResult = new HandlerResult<LanguageDictionary>();

        LanguageDictionary? langDict = null;
        if (parameters.Id != null)
        {
            langDict = await dbContext.LanguageDictionaries.FirstOrDefaultAsync(l => l.Id == parameters.Id,
                cancellationToken: cancellationToken);
            if (langDict != null)
            {
                await user.AddAudit(langDict, $"Language Dictionary ({langDict.Key})",
                    AuditExtensions.AuditAction.Delete, auditService,
                    cancellationToken);
                dbContext.LanguageDictionaries.Remove(langDict);
            }
        }

        return (await dbContext.SaveChangesAndLog(langDict, handlerResult, cacheService, extensionManager, cancellationToken))!;
    }

    /// <summary>
    /// Returns a nested dictionary of all language keys and values per language from cache. Both are looked up in
    /// any case (Roadmap D280, as Umbraco's dictionary is): a view asking for "header" finds "Header", and "en-gb"
    /// finds "en-GB". A key is matched without spaces round it, as the save stores it (D203).
    /// </summary>
    /// <param name="parameters">Unused. Reserved for future options.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Dictionary ISO -> (Key -> Value).</returns>
    public async Task<Dictionary<string, Dictionary<string, string>>> GetCachedAllLanguageDictionariesAsync(GetCachedAllLanguageDictionariesParameters parameters, CancellationToken cancellationToken = default)
    {
        var cacheKey = typeof(LanguageDictionary).ToCacheKey("GetCachedAllLanguageDictionaries");

        return (await cacheService.GetSetCachedItemAsync(cacheKey, async () =>
        {
            using var scope = serviceScopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();

            // Three queries and a lookup: the dictionaries were read again for every language, and each text was
            // found by a linear search (ZA-071)
            var languages = await dbContext.Languages.AsNoTracking()
                .Where(x => x.LanguageIsoCode != null)
                .Select(x => new { x.Id, x.LanguageIsoCode })
                .ToListAsync(cancellationToken);
            // Of two keys stored before D203 that differ only in case (or in spaces round them), the first in ordinal
            // order (capitals first) is the one found, the same one every time
            var dictionaries = (await dbContext.LanguageDictionaries.AsNoTracking()
                    .Select(x => new { x.Id, x.Key })
                    .ToListAsync(cancellationToken))
                .OrderBy(x => x.Key.Trim(), StringComparer.Ordinal)
                .ThenBy(x => x.Id)
                .ToList();
            var texts = new Dictionary<(Guid LanguageId, Guid DictionaryId), string>();
            foreach (var row in await dbContext.LanguageTexts.AsNoTracking()
                         .Select(x => new { x.LanguageId, x.LanguageDictionaryId, x.Value })
                         .ToListAsync(cancellationToken))
            {
                texts.TryAdd((row.LanguageId, row.LanguageDictionaryId), row.Value);
            }

            var returnDict = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var language in languages)
            {
                var langTextDict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var dictionary in dictionaries)
                {
                    langTextDict.TryAdd(dictionary.Key.Trim(),
                        texts.GetValueOrDefault((language.Id, dictionary.Id)) ?? string.Empty);
                }

                returnDict.TryAdd(language.LanguageIsoCode!, langTextDict);
            }

            return returnDict;
        }))!;
    }

    /// <summary>
    /// Returns language dictionaries for a data grid with filtering, sort and paging.
    /// </summary>
    /// <param name="parameters">Grid options including filter and order.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Data grid result including total count and items.</returns>
    public async Task<DataGridResult<LanguageDictionary>> GetDataGridLanguageDictionaryAsync(DataGridLanguageDictionaryParameters parameters, CancellationToken cancellationToken = default)
    {
        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
        
        var result = new DataGridResult<LanguageDictionary>();

        // Now you have the DbSet<T> and can query it
        var query = dbContext.LanguageDictionaries
            .Include(x => x.Texts)
            .AsSplitQuery()
            .AsTracking()
            .AsQueryable();
        
        // The strings are parsed into expressions; GridQueryGuard refuses anything but ordinary column use.
        query = GridQueryGuard.Filter(query, parameters.Filter);
        query = string.IsNullOrEmpty(parameters.Order)
            ? query.OrderBy(x => x.Key)
            : GridQueryGuard.OrderBy(query, parameters.Order);

        // Important!!! Make sure the Count property of RadzenDataGrid is set.
        result.Count = await query.CountAsync(cancellationToken);

        // Perform paging via Skip and Take.
        result.Items = await query.Skip(parameters.Skip).Take(parameters.Take).ToListAsync(cancellationToken: cancellationToken);

        return result;
    }
}
