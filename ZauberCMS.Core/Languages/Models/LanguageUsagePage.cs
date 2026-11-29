namespace ZauberCMS.Core.Languages.Models;

/// <summary>A page or block whose own language a language is (<see cref="LanguageUsage.Pages"/>).</summary>
/// <param name="Id">The page's id.</param>
/// <param name="Name">Its name.</param>
/// <param name="InRecycleBin">It is in the recycle bin.</param>
public sealed record LanguageUsagePage(Guid Id, string? Name, bool InRecycleBin);
