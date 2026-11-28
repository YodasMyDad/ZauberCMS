using System.Globalization;
using System.Security.Claims;

namespace ZauberCMS.Core.Languages.Interfaces;

/// <summary>
/// The languages of the admin and the one each back-office user sees it in (Roadmap D180–D185). Every back-office
/// user may choose one of <see cref="GetLanguages"/> in "Your account" (an administrator, or someone who may change
/// that user, on the user's page in Users); a user who chose none sees <see cref="DefaultLanguage"/>
/// (<c>Zauber:AdminDefaultLanguage</c>). <c>CultureMiddleware</c> (admin requests) and the admin circuits apply
/// <see cref="GetLanguageAsync"/>. Register your own after <c>AddZauberCms</c> to list other languages (texts kept
/// outside ZauberCMS's <c>ZauberText</c> files) or keep the choice somewhere else.
/// </summary>
public interface IAdminLanguageService
{
    /// <summary>The admin's language for anyone who has chosen none: <c>Zauber:AdminDefaultLanguage</c>.</summary>
    CultureInfo DefaultLanguage { get; }

    /// <summary>
    /// The languages a back-office user may choose, by their native names: <see cref="DefaultLanguage"/>, ZauberCMS's
    /// own English, and every culture a <c>ZauberText</c> file of the site, a plugin or a language pack is
    /// translated into (Roadmap D90). Read once; a new language pack is listed after a restart.
    /// </summary>
    IReadOnlyList<CultureInfo> GetLanguages();

    /// <summary>The listed language named <paramref name="cultureName"/> (without case), or null when it is not one.</summary>
    CultureInfo? FindLanguage(string? cultureName);

    /// <summary>
    /// The language the admin is shown in for <paramref name="user"/>: the one they chose when it is still listed,
    /// else <see cref="DefaultLanguage"/> (nobody signed in, no choice, or a language pack since removed). The choice
    /// is read through the cache, under the <c>User</c> prefix that every save of a user clears; a failure to read
    /// it is logged and gives the default. Checks no access (Roadmap D27).
    /// </summary>
    Task<CultureInfo> GetLanguageAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default);
}
