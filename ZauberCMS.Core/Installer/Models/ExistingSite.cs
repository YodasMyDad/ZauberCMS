namespace ZauberCMS.Core.Installer.Models;

/// <summary>
/// A database that already has pages, so the installer only creates the administrator (Roadmap D500).
/// Public because <see cref="Interfaces.IInstallService.FindExistingSiteAsync"/> returns it. Not an extension point.
/// </summary>
public sealed class ExistingSite
{
    /// <summary>
    /// The name already stored in <c>GlobalSettings.SiteName</c>, or the root page's name when none is stored.
    /// Empty when neither is set.
    /// </summary>
    public string Name { get; init; } = "";

    /// <summary>Pages already in the database. Blocks are not counted, and recycled pages are not.</summary>
    public int PageCount { get; init; }
}
