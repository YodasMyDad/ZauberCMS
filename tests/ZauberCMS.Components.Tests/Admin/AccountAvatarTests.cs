using ZauberCMS.Components.Admin.Layout;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// The account menu's avatar in the header (UI redesign R2.1, guide §7.1): the user's initials, as Umbraco's avatar
/// draws them, instead of a picture fetched from Gravatar.
/// </summary>
public class AccountAvatarTests
{
    [Theory]
    [InlineData("Ada Admin", "AA")]
    [InlineData("ada", "A")]
    [InlineData("  lee  van der   messenger ", "LM")]
    [InlineData("élodie durand", "ÉD")]
    [InlineData("ada@example.test", "A")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    [InlineData(null, "")]
    public void The_initials_are_the_first_letters_of_the_first_and_last_words(string? name, string initials) =>
        Assert.Equal(initials, UserProfile.Initials(name));
}
