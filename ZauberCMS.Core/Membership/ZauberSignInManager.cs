using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Data.Interfaces;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Settings;

namespace ZauberCMS.Core.Membership;

public class ZauberSignInManager(
    UserManager<User> userManager,
    IHttpContextAccessor contextAccessor,
    IUserClaimsPrincipalFactory<User> claimsFactory,
    IOptions<IdentityOptions> optionsAccessor,
    ILogger<ZauberSignInManager> logger,
    IAuthenticationSchemeProvider schemes,
    IUserConfirmation<User> confirmation,
    IOptions<ZauberSettings> options,
    IDataService dataService,
    IZauberDbContext dbContext,
    RoleManager<Role> roleManager)
    : SignInManager<User>(userManager, contextAccessor, claimsFactory, optionsAccessor, logger, schemes, confirmation)
{
    /// <summary>
    /// Claim an external provider must supply with the value "true" before an account is created from its email
    /// address. Google maps it from its user-info response; Facebook and Microsoft only supply it when
    /// <c>Zauber:Identity:ExternalProviders:&lt;Provider&gt;:TrustEmail</c> is true. A custom
    /// <c>IExternalAuthenticationProvider</c> adds it with <c>options.ClaimActions</c>.
    /// </summary>
    public const string EmailVerifiedClaimType = "email_verified";

    private readonly UserManager<User> _userManager = userManager;

    public override Task<bool> CanSignInAsync(User user)
    {
        if (user.Deleted)
        {
            return Task.FromResult(false);
        }
        return base.CanSignInAsync(user);
    }

    public override async Task<SignInResult> ExternalLoginSignInAsync(string loginProvider, string providerKey,
        bool isPersistent, bool bypassTwoFactor)
    {
        var signInResult =
            await base.ExternalLoginSignInAsync(loginProvider, providerKey, isPersistent, bypassTwoFactor);

        var user = await _userManager.FindByLoginAsync(loginProvider, providerKey);

        // If the user doesn't exist, create them.
        if (user == null)
        {
            var info = await GetExternalLoginInfoAsync();
            if (info == null)
            {
                logger.LogError("Error loading external login information");
                return SignInResult.Failed;
            }

            user = await CreateExternalUserAsync(info);
            if (user == null)
            {
                return SignInResult.Failed;
            }

            // The account, its login and its starting role exist now, so one sign-in carries the right claims.
            signInResult =
                await base.ExternalLoginSignInAsync(loginProvider, providerKey, isPersistent, bypassTwoFactor);
        }

        return signInResult;
    }

    /// <summary>
    /// Creates the local account for a first external sign-in: the user (email confirmed), the external login and
    /// the starting role. Returns null, and creates nothing, when registration is turned off
    /// (<c>GlobalSettings.AllowRegistration</c>), when the provider gave no email address or when it did not
    /// state that the address is verified (<see cref="EmailVerifiedClaimType"/>).
    /// Without that rule an account at the provider with somebody else's unverified address would become that
    /// person here, and an administrator if the address is in <c>GlobalSettings.AdminEmailAddresses</c>.
    /// </summary>
    public async Task<User?> CreateExternalUserAsync(ExternalLoginInfo info)
    {
        // A first sign-in through a provider is a registration: the switch that closes the page closes this too
        if (!(await dataService.GetGlobalSettings()).AllowRegistration)
        {
            logger.LogWarning("External login {LoginProvider}: registration is turned off; refusing to create account", info.LoginProvider);
            return null;
        }

        var email = info.Principal.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrWhiteSpace(email))
        {
            logger.LogWarning("External login {LoginProvider} did not supply an email claim; refusing to create account", info.LoginProvider);
            return null;
        }

        if (!HasVerifiedEmail(info.Principal))
        {
            logger.LogWarning("External login {LoginProvider} did not state that the email address is verified; refusing to create account", info.LoginProvider);
            return null;
        }

        var user = new User
        {
            UserName = await UserNameForAsync(info.Principal.FindFirstValue(ClaimTypes.Name), email),
            Email = email,
            EmailConfirmed = true
        };

        var createUserResult = await _userManager.CreateAsync(user);
        if (!createUserResult.Succeeded)
        {
            logger.LogError("Unable to create user for external login {LoginProvider}: {Errors}", info.LoginProvider,
                string.Join("; ", createUserResult.Errors.Select(e => e.Code)));
            return null;
        }

        var addLoginResult = await _userManager.AddLoginAsync(user,
            new UserLoginInfo(info.LoginProvider, info.ProviderKey, info.ProviderDisplayName ?? info.LoginProvider));
        if (!addLoginResult.Succeeded)
        {
            logger.LogError("Unable to add external login {LoginProvider} for user {UserUserName}", info.LoginProvider, user.UserName);
            // Nobody could ever sign in to the account, and its email address would block the next attempt.
            await _userManager.DeleteAsync(user);
            return null;
        }

        var roleResult = await _userManager.AssignStartingRoleAsync(
            roleManager,
            logger,
            dbContext,
            options,
            dataService,
            user,
            new AuthenticationResult { Success = true });
        if (!roleResult.Success)
        {
            logger.LogError("Unable to assign the starting role to user {UserUserName}: {Messages}", user.UserName,
                string.Join("; ", roleResult.Messages.Select(m => m.Message)));
            await _userManager.DeleteAsync(user);
            return null;
        }

        return user;
    }

    /// <summary>True when the provider supplied <see cref="EmailVerifiedClaimType"/> with the value "true".</summary>
    public static bool HasVerifiedEmail(ClaimsPrincipal principal) =>
        string.Equals(principal.FindFirstValue(EmailVerifiedClaimType), bool.TrueString,
            StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The new account's user name: the provider's name when Identity takes it (only allowed characters, not too long,
    /// no other user has it in any case), else one made from the email address (ZA-437: a second "Ada Lovelace", or a
    /// name with a letter Identity does not allow, could never sign up).
    /// </summary>
    private async Task<string?> UserNameForAsync(string? providerName, string? email)
    {
        var name = providerName?.Trim();
        var allowed = _userManager.Options.User.AllowedUserNameCharacters;
        if (!name.IsNullOrWhiteSpace() && name!.Length <= Services.MembershipService.MaxUserNameLength &&
            (string.IsNullOrEmpty(allowed) || name.All(allowed.Contains)) &&
            await _userManager.FindByNameAsync(name) == null)
        {
            return name;
        }

        return await GenerateUsernameFromEmailAsync(email);
    }

    private async Task<string?> GenerateUsernameFromEmailAsync(string? email)
    {
        if (!email.IsNullOrWhiteSpace())
        {
            var adjectives = new List<string> { "Brave", "Calm", "Eager", "Fancy", "Jolly", "Kind", "Lucky", "Silly", "Witty", "Zany" };
            var nouns = new List<string> { "Lion", "Tiger", "Bear", "Wolf", "Fox", "Hawk", "Shark", "Whale", "Eagle", "Frog" };

            // SHA-256, not MD5 (ZA-031): the hash only picks the words, but MD5 should not be used for anything new
            var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(email));

            var adjectiveIndex = BitConverter.ToUInt16(hashBytes, 0) % adjectives.Count;
            var nounIndex = BitConverter.ToUInt16(hashBytes, 2) % nouns.Count;
            var number = BitConverter.ToUInt16(hashBytes, 4) % 100;

            var words = adjectives[adjectiveIndex] + nouns[nounIndex];

            // The first of the pair's numbers no user has. Includes deleted users — the underlying UserName unique
            // index does not filter on Deleted, so skipping deleted matches here would let CreateAsync hit a
            // constraint violation. Each number is tried once (ZA-430: the steps once grew by one each time, which
            // reaches only some of the hundred, so a pair whose reachable numbers were taken looped for ever). One
            // query for the pair's names, not one per number.
            // Compared normalised, as Identity checks a user name is free (in any case, on every database)
            var normalisedWords = _userManager.NormalizeName(words);
            var taken = (await _userManager.Users
                    .Where(u => u.NormalizedUserName != null && u.NormalizedUserName.StartsWith(normalisedWords))
                    .Select(u => u.NormalizedUserName!)
                    .ToListAsync())
                .ToHashSet(StringComparer.Ordinal);
            for (var attempt = 0; attempt < 100; attempt++)
            {
                var username = words + ((number + attempt) % 100).ToString("D2", CultureInfo.InvariantCulture);
                if (!taken.Contains(_userManager.NormalizeName(username)))
                {
                    return username;
                }
            }

            // Every number of the pair taken: a random suffix (Identity refuses the rare one that is taken too)
            return words + Guid.NewGuid().ToString("N")[..8];
        }

        return email;
    }
}