using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.Admin.SettingsSection;
using ZauberCMS.Core.Data.Interfaces;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Tests.Infrastructure;
using SettingsModel = ZauberCMS.Core.Settings.GlobalSettings;

namespace ZauberCMS.Core.Tests.Seo;

/// <summary>
/// ZA-601 (Roadmap D481): Global Settings saved the whole copy the page had loaded, so a language's culture
/// change (D433) or another admin's save was undone. The page saves only the fields it changed, onto the
/// settings as they are stored now.
/// </summary>
public class GlobalSettingsSaveTests : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private TestSite _site = null!;

    public async ValueTask InitializeAsync() => _site = await TestSite.CreateAsync();

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task ZA601_two_saves_from_one_loaded_copy_keep_each_other_s_fields()
    {
        await SaveAsync(new SettingsModel
        {
            SiteName = "Loaded", DefaultLanguage = "en-US", AllowRegistration = true,
            ApiKeys = new Dictionary<string, string> { ["shared"] = "one" }
        });
        var loaded = GlobalSettingsSave.Copy(await ReadAsync());

        // Another admin, or a language's culture change, saves while this page is still open
        var meanwhile = GlobalSettingsSave.Copy(loaded);
        meanwhile.DefaultLanguage = "en-GB";
        meanwhile.ApiKeys["other"] = "theirs";
        await SaveAsync(meanwhile);

        // This page changes the site name and a key, from the copy it loaded, and saves twice
        var edited = GlobalSettingsSave.Copy(loaded);
        edited.SiteName = "From the page";
        edited.ApiKeys["shared"] = "changed";
        var first = await SaveChangedAsync(loaded, edited);
        var afterFirst = await ReadAsync();
        var second = await SaveChangedAsync(loaded, edited);
        var afterSecond = await ReadAsync();

        Assert.NotNull(first);
        Assert.NotNull(second);
        Assert.Equal("From the page", afterFirst.SiteName);
        Assert.Equal("en-GB", afterFirst.DefaultLanguage);
        Assert.True(afterFirst.AllowRegistration);
        Assert.Equal("changed", afterFirst.ApiKeys["shared"]);
        Assert.Equal("theirs", afterFirst.ApiKeys["other"]);
        // The second save from the same loaded copy does not put the old language or the other key back
        Assert.Equal("From the page", afterSecond.SiteName);
        Assert.Equal("en-GB", afterSecond.DefaultLanguage);
        Assert.Equal("theirs", afterSecond.ApiKeys["other"]);
        Assert.Equal("changed", afterSecond.ApiKeys["shared"]);
    }

    [Fact]
    public async Task ZA601_the_page_saves_through_the_changed_fields_not_its_loaded_copy()
    {
        var page = File.ReadAllText(Path.Combine(RepositoryRoot(),
            "ZauberCMS.Components", "Admin", "SettingsSection", "GlobalSettings.razor"));
        Assert.Contains("GlobalSettingsSave.SaveChangedAsync", page, StringComparison.Ordinal);
        Assert.DoesNotContain("SaveGlobalSettings(GlobalSettingsModel)", page, StringComparison.Ordinal);
    }

    private async Task<SettingsModel?> SaveChangedAsync(SettingsModel loaded, SettingsModel edited)
    {
        using var scope = _site.CreateScope();
        return await GlobalSettingsSave.SaveChangedAsync(
            scope.ServiceProvider.GetRequiredService<IDataService>(), loaded, edited, Ct);
    }

    private async Task SaveAsync(SettingsModel settings)
    {
        using var scope = _site.CreateScope();
        Assert.True(await scope.ServiceProvider.GetRequiredService<IDataService>().SaveGlobalSettings(settings));
    }

    private async Task<SettingsModel> ReadAsync()
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IDataService>().GetGlobalSettings();
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "ZauberCMS.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("ZauberCMS.sln was not found.");
    }
}
