using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using ZauberCMS.Core.Content;
using ZauberCMS.Core.Languages.Interfaces;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Middleware;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Settings;

namespace ZauberCMS.Core.Languages;

/// <summary>
/// The admin runs in its user's language, whatever language the site's content is in: the language the user chose
/// (<see cref="GetAdminLanguage"/>, Roadmap D180), else <c>Zauber:AdminDefaultLanguage</c>. Which one applies to a
/// user is <see cref="IAdminLanguageService.GetLanguageAsync"/>'s answer.
/// </summary>
public static class AdminCulture
{
    /// <summary>
    /// The admin's default culture, from <see cref="ZauberSettings.AdminDefaultLanguage"/>: the language of everyone
    /// who has chosen none, and of the installer.
    /// </summary>
    public static CultureInfo Get(ZauberSettings settings) => CultureInfo.GetCultureInfo(settings.AdminDefaultLanguage);

    /// <summary>Makes the admin's default culture the current culture of the calling code and everything it calls.</summary>
    public static CultureInfo Apply(ZauberSettings settings) => Apply(Get(settings));

    /// <summary>Makes <paramref name="culture"/> the current culture and UI culture of the calling code and
    /// everything it calls (not of its caller, when called inside an async method).</summary>
    public static CultureInfo Apply(CultureInfo culture)
    {
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
        return culture;
    }

    /// <summary>
    /// The culture name of the admin language <paramref name="user"/> chose, as stored in their
    /// <c>ExtendedData</c> under <see cref="Constants.ExtendedDataKeys.AdminLanguage"/>; null when they chose none
    /// (they follow <c>Zauber:AdminDefaultLanguage</c>). A stored name that is no longer one of the admin's languages
    /// is returned as it is; <see cref="IAdminLanguageService"/> falls back to the default for it.
    /// </summary>
    public static string? GetAdminLanguage(this User user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return ReadAdminLanguage(user.ExtendedData);
    }

    /// <summary>
    /// Sets the admin language <paramref name="user"/> chose: a culture name (<c>fr</c>, <c>en-GB</c>), or null or
    /// blank for none (the default). Saved with the user (<c>IMembershipService.SaveUserAsync</c>, or
    /// <c>ChangeAdminLanguageAsync</c> for this alone). The admin's language pickers offer only
    /// <see cref="IAdminLanguageService.GetLanguages"/>.
    /// </summary>
    public static void SetAdminLanguage(this User user, string? cultureName)
    {
        ArgumentNullException.ThrowIfNull(user);
        var name = cultureName?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            user.ExtendedData.Remove(Constants.ExtendedDataKeys.AdminLanguage);
        }
        else
        {
            user.ExtendedData[Constants.ExtendedDataKeys.AdminLanguage] = name;
        }
    }

    /// <summary>The stored choice in a user's <c>ExtendedData</c>: a string set in memory, a JSON string once read
    /// from the database.</summary>
    internal static string? ReadAdminLanguage(IReadOnlyDictionary<string, object>? extendedData)
    {
        if (extendedData == null ||
            !extendedData.TryGetValue(Constants.ExtendedDataKeys.AdminLanguage, out var value))
        {
            return null;
        }

        var name = value switch
        {
            string text => text,
            JsonElement { ValueKind: JsonValueKind.String } json => json.GetString(),
            _ => null
        };
        return string.IsNullOrWhiteSpace(name) ? null : name.Trim();
    }
}

/// <summary>
/// Keeps an admin circuit in its user's admin language (Roadmap D182). A circuit takes its culture from the request
/// that opened the connection, which is not an admin request: without this, dates and numbers in the admin followed
/// the language of the site's root content (ZA-141). The language is looked up once per circuit, at its first
/// activity, through the cached <see cref="IAdminLanguageService"/>: a change applies from the next full load.
/// </summary>
internal sealed class AdminCultureCircuitHandler(
    NavigationManager navigation,
    IAdminLanguageService adminLanguages,
    ICurrentUserAccessor currentUser,
    ILogger<AdminCultureCircuitHandler> logger) : CircuitHandler
{
    // The culture of this circuit's user, and whether it is known (a signed-in user's); shared by the activities
    // that arrive while it is looked up, as they can arrive at once
    private Task<(CultureInfo Culture, bool Known)>? _culture;

    /// <inheritdoc />
    public override Func<CircuitInboundActivityContext, Task> CreateInboundActivityHandler(
        Func<CircuitInboundActivityContext, Task> next)
    {
        return context =>
        {
            if (!IsAdminCircuit())
            {
                return next(context);
            }

            var pending = _culture ??= LookUpAsync();
            if (pending.IsCompletedSuccessfully)
            {
                // Set before the activity runs, in this (not async) method, so the activity and what it starts see it
                Use(pending, pending.Result);
                return next(context);
            }

            return UseThenRunAsync(pending, context, next);
        };
    }

    private async Task UseThenRunAsync(Task<(CultureInfo Culture, bool Known)> pending,
        CircuitInboundActivityContext context, Func<CircuitInboundActivityContext, Task> next)
    {
        // Set here, before the activity runs inside this method, so the activity and what it starts see it
        Use(pending, await pending);
        await next(context);
    }

    private void Use(Task<(CultureInfo Culture, bool Known)> pending, (CultureInfo Culture, bool Known) result)
    {
        if (!result.Known)
        {
            // Nobody signed in yet, or the lookup threw: ask again at the next activity. A choice the service could
            // not read (it logs that and answers with the default) stays the default until the next full load.
            Interlocked.CompareExchange(ref _culture, null, pending);
        }

        AdminCulture.Apply(result.Culture);
    }

    // Never throws, a cancellation included (the task is shared by the circuit's activities): a failure leaves the
    // activity in the default language, as before D180, and is tried again (D32: an error in one part of the admin
    // never stops the circuit)
    private async Task<(CultureInfo Culture, bool Known)> LookUpAsync()
    {
        try
        {
            var user = await currentUser.GetPrincipalAsync();
            var culture = await adminLanguages.GetLanguageAsync(user);
            return (culture, user.Identity?.IsAuthenticated == true);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not find the admin language of this circuit's user; the default is used");
            return (adminLanguages.DefaultLanguage, false);
        }
    }

    private bool IsAdminCircuit()
    {
        try
        {
            // Below the path base: the address starts with it (ZA-199). Not the preview's frame, a site page in its
            // own language (R3.12, ContentCultureCircuitHandler)
            return AdminAccess.IsAdminPath(navigation) &&
                   !ContentPreview.TryGetPageContentId(new PathString(AdminAccess.GetBaseRelativePath(navigation)), out _);
        }
        catch (InvalidOperationException)
        {
            // The circuit has not been given its address yet.
            return false;
        }
    }
}
