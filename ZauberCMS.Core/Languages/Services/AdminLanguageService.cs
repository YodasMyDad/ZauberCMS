using System.Globalization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Languages.Interfaces;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Settings;
using ZauberCMS.Core.Shared.Services;

namespace ZauberCMS.Core.Languages.Services;

/// <summary>
/// The default <see cref="IAdminLanguageService"/> (Roadmap D180–D182). The languages are the default, ZauberCMS's
/// English and the cultures of the <c>ZauberText</c> files of the scanned assemblies (when the site's
/// <c>IStringLocalizer&lt;ZauberText&gt;</c> is ZauberCMS's own; override <see cref="TranslatedCultures"/> for texts
/// kept elsewhere). A user's choice is stored on the user (<see cref="AdminCulture.GetAdminLanguage"/>) and read once
/// per server into the cache under the <see cref="User"/> prefix, which every save of a user clears (on every server
/// with Redis), so an admin request or circuit costs one cache lookup.
/// </summary>
public class AdminLanguageService(
    IOptions<ZauberSettings> settings,
    ICacheService cacheService,
    IServiceScopeFactory serviceScopeFactory,
    IStringLocalizer<ZauberText> text,
    ILogger<AdminLanguageService> logger) : IAdminLanguageService
{
    /// <summary>The culture ZauberCMS's own (neutral) text is written in.</summary>
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en");

    private IReadOnlyList<CultureInfo>? _languages;

    /// <summary>The cache key of a user's stored choice; under the <see cref="User"/> prefix.</summary>
    public static string LanguageCacheKey(Guid userId) => $"{nameof(User)}-AdminLanguage-{userId:N}";

    /// <inheritdoc />
    public virtual CultureInfo DefaultLanguage => AdminCulture.Get(settings.Value);

    /// <inheritdoc />
    public virtual IReadOnlyList<CultureInfo> GetLanguages() => _languages ??= BuildLanguages();

    /// <inheritdoc />
    public virtual CultureInfo? FindLanguage(string? cultureName)
    {
        var name = cultureName?.Trim();
        return string.IsNullOrEmpty(name)
            ? null
            : GetLanguages().FirstOrDefault(language =>
                string.Equals(language.Name, name, StringComparison.OrdinalIgnoreCase));
    }

    /// <inheritdoc />
    public virtual async Task<CultureInfo> GetLanguageAsync(ClaimsPrincipal user,
        CancellationToken cancellationToken = default)
    {
        // Only one of our accounts: a request signed in by another scheme may carry an id that is not a GUID
        if (user.Identity?.IsAuthenticated != true ||
            !Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return DefaultLanguage;
        }

        string? chosen;
        try
        {
            chosen = await cacheService.GetSetCachedItemAsync(LanguageCacheKey(userId), async () =>
            {
                using var scope = serviceScopeFactory.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
                var extendedData = await dbContext.Users.AsNoTracking()
                    .Where(x => x.Id == userId && !x.Deleted)
                    .Select(x => x.ExtendedData)
                    .FirstOrDefaultAsync(cancellationToken);
                // Cached as empty when there is none, so a user who chose nothing costs no query either
                return AdminCulture.ReadAdminLanguage(extendedData) ?? string.Empty;
            });
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Could not read the admin language of user {UserId}; the default is used", userId);
            return DefaultLanguage;
        }

        return FindLanguage(chosen) ?? DefaultLanguage;
    }

    /// <summary>
    /// The cultures the admin's text is translated into, besides ZauberCMS's English: those of the <c>ZauberText</c>
    /// files of the scanned assemblies when the site's text is ZauberCMS's (<c>IStringLocalizer&lt;ZauberText&gt;</c>
    /// not replaced), else none. A site that keeps its texts elsewhere overrides this.
    /// </summary>
    protected virtual IEnumerable<CultureInfo> TranslatedCultures()
    {
        if (text is not ZauberTextLocalizer)
        {
            return [];
        }

        using var scope = serviceScopeFactory.CreateScope();
        return scope.ServiceProvider.GetService<ZauberTextCatalog>()?.Cultures() ?? [];
    }

    // The default, ZauberCMS's English and every translation, by native name. A culture whose text the default
    // already shows is not listed apart from it: a parent of the default ("en" for "en-US", a file that only
    // rewords the English), and the English base when the default is an English.
    private List<CultureInfo> BuildLanguages()
    {
        var defaultLanguage = DefaultLanguage;
        var shownByDefault = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var step = defaultLanguage.Parent; step.Name.Length != 0; step = step.Parent)
        {
            shownByDefault.Add(step.Name);
        }

        var candidates = TranslatedCultures().ToList();
        if (!string.Equals(defaultLanguage.TwoLetterISOLanguageName, English.TwoLetterISOLanguageName,
                StringComparison.OrdinalIgnoreCase))
        {
            candidates.Add(English);
        }

        var nameOrder = StringComparer.Create(CultureInfo.InvariantCulture, CompareOptions.IgnoreCase);
        return candidates
            .Where(culture => culture.Name.Length != 0 && !shownByDefault.Contains(culture.Name))
            .Prepend(defaultLanguage)
            .DistinctBy(culture => culture.Name, StringComparer.OrdinalIgnoreCase)
            .OrderBy(culture => culture.NativeName, nameOrder)
            .ToList();
    }
}
