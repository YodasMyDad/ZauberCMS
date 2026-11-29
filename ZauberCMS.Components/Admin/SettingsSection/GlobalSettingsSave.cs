using ZauberCMS.Core;
using ZauberCMS.Core.Data.Interfaces;
using ZauberCMS.Core.Data.Parameters;
using ZauberCMS.Core.Extensions;
using SettingsModel = ZauberCMS.Core.Settings.GlobalSettings;

namespace ZauberCMS.Components.Admin.SettingsSection;

/// <summary>
/// Saves Global Settings the way the Sitemaps page saves one sitemap (D452, D481): only the fields the page
/// changed, copied onto the settings as they are stored now. A language's culture change (D433) or another
/// admin's save of a field this page did not touch stays.
/// </summary>
internal static class GlobalSettingsSave
{
    /// <summary>A copy the page can keep. The model's lists are edited in place, so the loaded copy must not share them.</summary>
    internal static SettingsModel Copy(SettingsModel source) => new()
    {
        SiteName = source.SiteName,
        DefaultLanguage = source.DefaultLanguage,
        MaxUploadFileSizeInBytes = source.MaxUploadFileSizeInBytes,
        MaxImageSizeInPixels = source.MaxImageSizeInPixels,
        AllowRegistration = source.AllowRegistration,
        AllowedFileTypes = [.. source.AllowedFileTypes],
        AllowedAdminIpAddress = [.. source.AllowedAdminIpAddress],
        AdminEmailAddresses = [.. source.AdminEmailAddresses],
        ApiKeys = new Dictionary<string, string>(source.ApiKeys, StringComparer.Ordinal)
    };

    /// <summary>
    /// Reads the stored settings (never a cached copy) and saves them with <paramref name="edited"/>'s changes
    /// since <paramref name="loaded"/> applied. Returns what was saved, or null when the save was refused.
    /// </summary>
    internal static async Task<SettingsModel?> SaveChangedAsync(IDataService dataService, SettingsModel loaded,
        SettingsModel edited, CancellationToken cancellationToken = default)
    {
        var row = await dataService.GetGlobalDataAsync(new GetGlobalDataParameters
        {
            Alias = Constants.GlobalSettings, Cached = false
        }, cancellationToken);
        var stored = row?.GetValue<SettingsModel>() ?? new SettingsModel();
        Apply(loaded, edited, stored);
        return await dataService.SaveGlobalSettings(stored) ? stored : null;
    }

    /// <summary>
    /// Copies onto <paramref name="stored"/> each field of <paramref name="edited"/> that differs from
    /// <paramref name="loaded"/>. A field this page did not change stays as stored, including one another save
    /// wrote since the page was opened. API keys are merged by name: one the page added, changed or removed is
    /// applied, and one only the stored settings have stays.
    /// </summary>
    internal static void Apply(SettingsModel loaded, SettingsModel edited, SettingsModel stored)
    {
        if (!Same(loaded.SiteName, edited.SiteName)) stored.SiteName = edited.SiteName;
        if (!Same(loaded.DefaultLanguage, edited.DefaultLanguage)) stored.DefaultLanguage = edited.DefaultLanguage;
        if (loaded.MaxUploadFileSizeInBytes != edited.MaxUploadFileSizeInBytes)
            stored.MaxUploadFileSizeInBytes = edited.MaxUploadFileSizeInBytes;
        if (loaded.MaxImageSizeInPixels != edited.MaxImageSizeInPixels)
            stored.MaxImageSizeInPixels = edited.MaxImageSizeInPixels;
        if (loaded.AllowRegistration != edited.AllowRegistration) stored.AllowRegistration = edited.AllowRegistration;
        if (!SameList(loaded.AllowedFileTypes, edited.AllowedFileTypes))
            stored.AllowedFileTypes = [.. edited.AllowedFileTypes];
        if (!SameList(loaded.AllowedAdminIpAddress, edited.AllowedAdminIpAddress))
            stored.AllowedAdminIpAddress = [.. edited.AllowedAdminIpAddress];
        if (!SameList(loaded.AdminEmailAddresses, edited.AdminEmailAddresses))
            stored.AdminEmailAddresses = [.. edited.AdminEmailAddresses];
        ApplyKeys(loaded.ApiKeys, edited.ApiKeys, stored.ApiKeys);
    }

    private static void ApplyKeys(IReadOnlyDictionary<string, string> loaded, IReadOnlyDictionary<string, string> edited,
        Dictionary<string, string> stored)
    {
        foreach (var name in loaded.Keys)
        {
            if (!ContainsKey(edited, name)) RemoveKey(stored, name);
        }

        foreach (var (name, value) in edited)
        {
            if (!TryGet(loaded, name, out var previous) || previous != value) stored[name] = value;
        }
    }

    private static bool Same(string? loaded, string? edited) =>
        string.Equals(loaded ?? string.Empty, edited ?? string.Empty, StringComparison.Ordinal);

    private static bool SameList(IReadOnlyList<string> loaded, IReadOnlyList<string> edited) =>
        loaded.SequenceEqual(edited, StringComparer.Ordinal);

    private static bool ContainsKey(IReadOnlyDictionary<string, string> keys, string name) =>
        keys.Keys.Any(key => string.Equals(key, name, StringComparison.OrdinalIgnoreCase));

    private static bool TryGet(IReadOnlyDictionary<string, string> keys, string name, out string? value)
    {
        foreach (var (key, stored) in keys)
        {
            if (string.Equals(key, name, StringComparison.OrdinalIgnoreCase))
            {
                value = stored;
                return true;
            }
        }

        value = null;
        return false;
    }

    private static void RemoveKey(Dictionary<string, string> keys, string name)
    {
        var match = keys.Keys.FirstOrDefault(key => string.Equals(key, name, StringComparison.OrdinalIgnoreCase));
        if (match != null) keys.Remove(match);
    }
}
