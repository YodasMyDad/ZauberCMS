namespace ZauberCMS.Core.Membership.Parameters;

/// <summary>
/// Changes the admin language a user chose and nothing else: see
/// <see cref="Interfaces.IMembershipService.ChangeAdminLanguageAsync"/>.
/// </summary>
public class ChangeAdminLanguageParameters
{
    /// <summary>The user whose admin language changes.</summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// The culture name of one of <c>IAdminLanguageService.GetLanguages</c> (<c>fr</c>, <c>en-GB</c>), or null or
    /// blank for none: the user then follows <c>Zauber:AdminDefaultLanguage</c>.
    /// </summary>
    public string? Language { get; set; }
}
