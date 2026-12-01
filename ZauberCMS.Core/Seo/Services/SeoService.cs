using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using ZauberCMS.Core.Content;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Seo.Interfaces;
using ZauberCMS.Core.Seo.Models;
using ZauberCMS.Core.Seo.Parameters;
using ZauberCMS.Core.Seo.Mapping;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Settings;
using ZauberCMS.Core.Shared.Services;

namespace ZauberCMS.Core.Seo.Services;

public class SeoService(
    IServiceScopeFactory serviceScopeFactory,
    ICacheService cacheService,
    ICurrentUserAccessor currentUserAccessor,
    ExtensionManager extensionManager,
    IStringLocalizer<ZauberText> text)
    : ISeoService
{
    /// <summary>
    /// Creates or updates an SEO redirect. Logs audit and saves changes.
    /// </summary>
    /// <param name="parameters">Redirect to save.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Result including success and messages.</returns>
    public async Task<HandlerResult<SeoRedirect>> SaveRedirectAsync(SaveRedirectParameters parameters, CancellationToken cancellationToken = default)
    {
        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
        var user = await currentUserAccessor.GetUserAsync(cancellationToken);
        
        var handlerResult = new HandlerResult<SeoRedirect>();
        var isUpdate = false;
        if (parameters.Redirect != null)
        {
            if (!RedirectTarget.IsValid(parameters.Redirect.ToUrl))
            {
                handlerResult.AddMessage(text["seo_redirectToInvalid"], ResultMessageType.Error, nameof(SeoRedirect.ToUrl));
                return handlerResult;
            }

            var fromUrlProblem = CheckFromUrl(parameters.Redirect, text);
            if (fromUrlProblem != null)
            {
                handlerResult.AddMessage(fromUrlProblem, ResultMessageType.Error, nameof(SeoRedirect.FromUrl));
                return handlerResult;
            }

            // A redirect that sends visitors round in circles is refused (ZA-116)
            var others = await dbContext.Redirects.AsNoTracking()
                .Where(x => x.Id != parameters.Redirect.Id)
                .ToListAsync(cancellationToken);
            // Followed as requests follow it: the address's domain is worked out at each step (ZA-169)
            var domains = await dbContext.Domains.AsNoTracking().ToListAsync(cancellationToken);
            var loop = RedirectRules.FindLoop(parameters.Redirect, others, domains, text);
            if (loop != null)
            {
                handlerResult.AddMessage(loop, ResultMessageType.Error, nameof(SeoRedirect.ToUrl));
                return handlerResult;
            }

            // Get the DB version
            var redirect = await dbContext.Redirects
                .FirstOrDefaultAsync(x => x.Id == parameters.Redirect.Id, cancellationToken);

            if (redirect == null)
            {
                redirect = parameters.Redirect;
                dbContext.Redirects.Add(redirect);
            }
            else
            {
                isUpdate = true;
                parameters.Redirect.MapTo(redirect);
                redirect.DateUpdated = DateTime.UtcNow;                
            }
            
            // The audit row goes in the change's own save, so a vetoed or failed save leaves none (ZA-800, rule 5)
            AddAuditIfUser(dbContext, user, redirect.FromUrl, isUpdate ? "Updated" : "Created");
            // Clears the SeoRedirect cache prefix on every server, the redirect middleware's compiled list with it
            return await dbContext.SaveChangesAndLog(redirect, handlerResult, cacheService, extensionManager, cancellationToken);
        }

        handlerResult.AddMessage(text["seo_redirectMissing"], ResultMessageType.Error);
        return handlerResult;
    }

    /// <summary>
    /// Queries redirects with filtering, ordering and amount limiting. Can use cache.
    /// </summary>
    /// <param name="parameters">Query options including ids and amount.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of redirects.</returns>
    public async Task<List<SeoRedirect>> QueryRedirectsAsync(QueryRedirectsParameters parameters, CancellationToken cancellationToken = default)
    {
        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
        if (parameters.ContentId is { } contentId)
        {
            return await QueryRedirectsToContentAsync(scope, dbContext, parameters, contentId, cancellationToken);
        }

        var query = BuildQuery(parameters, dbContext);
        if (parameters.Cached)
        {
            var cacheKey = query.GenerateCacheKey<SeoRedirect>();
            return await cacheService.GetSetCachedItemAsync(cacheKey, async () => await query.ToListAsync(cancellationToken: cancellationToken)) ?? new List<SeoRedirect>();
        }

        return await query.ToListAsync(cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Deletes a redirect by id. Logs audit.
    /// </summary>
    /// <param name="parameters">Redirect id to delete.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Result including success and messages.</returns>
    public async Task<HandlerResult<SeoRedirect?>> DeleteRedirectAsync(DeleteRedirectParameters parameters, CancellationToken cancellationToken = default)
    {
        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
        var user = await currentUserAccessor.GetUserAsync(cancellationToken);
        var handlerResult = new HandlerResult<SeoRedirect>();

        SeoRedirect? redirect = null;
        if (parameters.Id != null)
        {
            redirect =
                await dbContext.Redirects.FirstOrDefaultAsync(l => l.Id == parameters.Id,
                    cancellationToken: cancellationToken);
            if (redirect != null)
            {
                // In the delete's own save (ZA-800)
                AddAuditIfUser(dbContext, user, $"Redirect ({redirect.FromUrl} -> {redirect.ToUrl})", "Deleted");
                dbContext.Redirects.Remove(redirect);
            }
        }

        return (await dbContext.SaveChangesAndLog(redirect, handlerResult, cacheService, extensionManager, cancellationToken))!;
    }

    /// <summary>Stages the audit row of a change by <paramref name="user"/> on the change's context; none for nobody.</summary>
    private static void AddAuditIfUser(IZauberDbContext dbContext, Membership.Models.User? user, string? name,
        string action)
    {
        if (user == null) return;
        dbContext.Audits.Add(new Audit.Models.Audit { Description = $"{user.Name} {action} {name ?? string.Empty}" });
    }

    /// <summary>Why the From URL cannot be saved, or null: an exact one is a path, a regular expression must parse.</summary>
    private static string? CheckFromUrl(SeoRedirect redirect, IStringLocalizer text)
    {
        if (string.IsNullOrWhiteSpace(redirect.FromUrl))
        {
            return text["seo_redirectFromEmpty"];
        }

        if (!RedirectRules.IsRegex(redirect))
        {
            return redirect.FromUrl.StartsWith('/') ? null : text["seo_redirectFromNoSlash"].Value;
        }

        try
        {
            RedirectRules.CreateRegex(redirect.FromUrl);
            return null;
        }
        catch (ArgumentException ex)
        {
            return text["seo_redirectFromInvalidRegex", ex.Message];
        }
    }

    /// <summary>
    /// <see cref="QueryRedirectsParameters.ContentId"/>: the redirects whose To URL is the page's address (Roadmap R3.10,
    /// RV-142). Every redirect is read (the redirect middleware reads them all too) and matched here, by the rules the
    /// front end looks a page up by (<see cref="ContentUrl.Normalize"/>), so no provider's string functions decide it.
    /// </summary>
    private static async Task<List<SeoRedirect>> QueryRedirectsToContentAsync(IServiceScope scope,
        IZauberDbContext dbContext, QueryRedirectsParameters parameters, Guid contentId,
        CancellationToken cancellationToken)
    {
        var page = await dbContext.Contents.AsNoTracking()
            .Where(c => c.Id == contentId && !c.IsNestedContent)
            .Select(c => new { c.Url })
            .FirstOrDefaultAsync(cancellationToken);
        if (page == null)
        {
            return [];
        }

        var redirects = await BuildQuery(parameters, dbContext, takeAmount: false).ToListAsync(cancellationToken);
        if (redirects.Count == 0)
        {
            return [];
        }

        var pageUrl = ContentUrl.Normalize(page.Url);
        var domains = await dbContext.Domains.AsNoTracking().ToListAsync(cancellationToken);
        var siteUrl = scope.ServiceProvider.GetService<IOptions<ZauberSettings>>()?.Value.SiteUrl;
        Guid? firstRootPage = null;
        var firstRootPageLoaded = false;

        var matches = new List<SeoRedirect>();
        foreach (var redirect in redirects)
        {
            if (!RedirectTarget.IsValid(redirect.ToUrl) ||
                (RedirectRules.IsRegex(redirect) && redirect.ToUrl.Contains('$', StringComparison.Ordinal)) ||
                !TryReadTarget(redirect.ToUrl, domains, siteUrl, out var path, out var targetDomain))
            {
                continue;
            }

            if (path.Length > 0)
            {
                if (path == pageUrl)
                {
                    matches.Add(redirect);
                }

                continue;
            }

            // The site's root: the page of the domain it is on (the To URL's, else the redirect's own), else the
            // first root page in tree order, as the front end picks it (ContentService.FetchEntryModelAsync)
            var domain = targetDomain ?? domains.FirstOrDefault(d => d.Id == redirect.DomainId);
            if (domain == null && !firstRootPageLoaded)
            {
                firstRootPage = await dbContext.Contents.AsNoTracking()
                    .Where(c => c.IsRootContent && c.Published && !c.Deleted && !c.IsNestedContent)
                    .OrderBy(c => c.SortOrder).ThenBy(c => c.Id)
                    .Select(c => (Guid?)c.Id)
                    .FirstOrDefaultAsync(cancellationToken);
                firstRootPageLoaded = true;
            }

            if ((domain?.ContentId ?? firstRootPage) == contentId)
            {
                matches.Add(redirect);
            }
        }

        return matches.Take(parameters.Amount).ToList();
    }

    /// <summary>
    /// The page address a valid To URL names, in the stored form (<see cref="ContentUrl.Normalize"/>, empty for the
    /// site's root), and the domain a full address is on. False for a full address on another site: a host that is
    /// none of the site's domains and not its <c>Zauber:SiteUrl</c>'s (whose path, the site's path base, is taken off).
    /// </summary>
    private static bool TryReadTarget(string toUrl, List<Domain> domains, string? siteUrl, out string path,
        out Domain? domain)
    {
        domain = null;
        var value = toUrl.Trim();
        if (value.StartsWith('/'))
        {
            var end = value.IndexOfAny(['?', '#']);
            path = ContentUrl.Normalize(end < 0 ? value : value[..end]);
            return true;
        }

        path = string.Empty;
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri))
        {
            return false;
        }

        domain = DomainMatching.FindDomain(domains, uri.Host, uri.AbsolutePath, uri.IsDefaultPort ? null : uri.Port);
        var addressPath = uri.AbsolutePath;
        if (domain == null)
        {
            if (!Uri.TryCreate(siteUrl?.Trim(), UriKind.Absolute, out var site) ||
                !string.Equals(site.Host, uri.Host, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            // Under a path base (Zauber:SiteUrl holds it), a page's address is the base and then its URL
            var basePath = site.AbsolutePath.Trim('/');
            var trimmed = addressPath.Trim('/');
            if (basePath.Length > 0)
            {
                if (!trimmed.StartsWith(basePath, StringComparison.OrdinalIgnoreCase) ||
                    (trimmed.Length > basePath.Length && trimmed[basePath.Length] != '/'))
                {
                    return false;
                }

                addressPath = trimmed[basePath.Length..];
            }
        }

        path = ContentUrl.Normalize(addressPath);
        return true;
    }

    private static IQueryable<SeoRedirect> BuildQuery(QueryRedirectsParameters parameters, IZauberDbContext dbContext,
        bool takeAmount = true)
    {
        var query = dbContext.Redirects.AsQueryable();

        if (parameters.Query != null)
        {
            query = parameters.Query.Invoke();
            return query;
        }

        if (parameters.AsNoTracking)
        {
            query = query.AsNoTracking();
        }
        
        if (parameters.Ids.Count > 0)
        {
            query = query.Where(p => parameters.Ids.Contains(p.Id));
        }
        
        query = parameters.OrderBy switch
        {
            GetSeoRedirectOrderBy.DateCreated => query.OrderBy(p => p.DateCreated),
            GetSeoRedirectOrderBy.DateCreatedDescending => query.OrderByDescending(p => p.DateCreated),
            GetSeoRedirectOrderBy.DateUpdated => query.OrderBy(p => p.DateUpdated),
            GetSeoRedirectOrderBy.DateUpdatedDescending => query.OrderByDescending(p => p.DateUpdated),
            _ => query.OrderByDescending(p => p.FromUrl)
        };

        // The same order every time: the first regular expression that matches wins (ZA-115)
        query = ((IOrderedQueryable<SeoRedirect>)query).ThenBy(p => p.Id);

        return takeAmount ? query.Take(parameters.Amount) : query;
    }
}
