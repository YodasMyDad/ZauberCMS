using System.Security.Claims;
using Bunit;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.Admin.Layout;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Shared;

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

    [Fact]
    public async Task A_new_name_shows_at_once_and_another_user_s_save_changes_nothing()
    {
        using var context = new AdminTestContext();
        var id = Guid.NewGuid();
        context.Services.AddLogging();
        context.Services.AddSingleton<AppState>();
        context.Services.AddSingleton<AuthenticationStateProvider>(new SignedIn(id, "Ada Admin"));
        var appState = context.Services.GetRequiredService<AppState>();

        var profile = context.Render<UserProfile>();
        Assert.Equal("AA", profile.Find(".zauber-avatar").TextContent.Trim());

        // Another user's save (an administrator renaming someone in Users) leaves this avatar alone
        await appState.NotifyUserSaved(new User { Id = Guid.NewGuid(), UserName = "Cleo Other" }, "ada");
        Assert.Equal("AA", profile.Find(".zauber-avatar").TextContent.Trim());

        // The signed-in user's own new name, though the sign-in cookie still has the old one
        await appState.NotifyUserSaved(new User { Id = id, UserName = "Bea Bauer" }, "ada");
        profile.WaitForAssertion(() => Assert.Equal("BB", profile.Find(".zauber-avatar").TextContent.Trim()));
    }

    private sealed class SignedIn(Guid id, string name) : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.Name, name), new Claim(ClaimTypes.NameIdentifier, id.ToString())], "Test"))));
    }
}
