using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.ContextMenus.ContentMenus;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Sections.Interfaces;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tests.Infrastructure;
using static ZauberCMS.Core.Tests.Infrastructure.ContentBuilder;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// ZA-902: Unpublish takes the stored page off the site, as Umbraco's <c>ContentService.Unpublish</c> does: no field
/// validation, nothing saved but the page's published state (a saved draft over it stays a draft), the save hooks run
/// (a veto stops it) and its audit row is written in the same change. Runs on SQLite here and on PostgreSQL and SQL
/// Server in the classes at the end.
/// </summary>
public class ContentUnpublishTests : IAsyncLifetime
{
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private TestSite _site = null!;
    private ContentBuilder _build = null!;
    private ContentType _pageType = null!;

    public async ValueTask InitializeAsync()
    {
        _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);
        _build = new ContentBuilder(_site);
        _pageType = await _build.TypeAsync("page", properties: [TextBox("heading"), TextBox("summary")]);
    }

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task ZA902_a_page_with_an_empty_required_field_is_unpublished()
    {
        var page = await PageAsync("Retrofit first", summary: string.Empty);
        await RequireSummaryAsync();

        var result = await UnpublishAsync(page.Id);

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        var stored = await _build.LoadAsync(page.Id);
        Assert.False(stored.Published);
        Assert.Equal(string.Empty, stored.GetValue<string>("summary") ?? string.Empty);
    }

    [Fact]
    public async Task ZA902_unpublish_saves_no_other_value_and_a_saved_draft_stays_a_draft()
    {
        var page = await PageAsync("Retrofit first", summary: "Live summary");
        var draft = await _build.LoadAsync(page.Id);
        draft.Name = "Retrofit first, draft";
        SetValue(draft, "heading", "Draft heading");
        var drafted = await _build.SaveTreeAsync(draft, [], draftOnly: true);
        Assert.True(drafted.Success, TestSite.Describe(drafted.Messages));
        var before = await _build.LoadAsync(page.Id);
        var versionsBefore = await _site.QueryDatabaseAsync(db => db.ContentVersions.CountAsync(Ct));

        var result = await UnpublishAsync(page.Id);

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        var stored = await _build.LoadAsync(page.Id);
        Assert.False(stored.Published);
        // The live row as it was: name, URL, values
        Assert.Equal(before.Name, stored.Name);
        Assert.Equal(before.Url, stored.Url);
        Assert.Equal("Retrofit first", stored.GetValue<string>("heading"));
        Assert.Equal("Live summary", stored.GetValue<string>("summary"));
        // The saved draft stays a draft over it, as Umbraco keeps the edited version current when it unpublishes
        Assert.NotNull(before.UnpublishedContentId);
        Assert.Equal(before.UnpublishedContentId, stored.UnpublishedContentId);
        var savedDraft = await _build.WithContentService(s => s.GetContentAsync(new GetContentParameters
        {
            Id = page.Id, IncludeUnpublished = true, IncludeUnpublishedContent = true, Cached = false
        }, Ct));
        Assert.Equal("Retrofit first, draft", savedDraft!.UnpublishedContent!.JsonContent.Name);
        Assert.Equal("Draft heading", savedDraft.UnpublishedContent.JsonContent.PropertyData
            .Single(p => p.Alias == "heading").Value);
        // No values changed, so no version (Umbraco makes none on unpublish)
        Assert.Equal(versionsBefore, await _site.QueryDatabaseAsync(db => db.ContentVersions.CountAsync(Ct)));
    }

    [Fact]
    public async Task ZA902_a_save_hook_veto_stops_it_and_writes_no_audit_row()
    {
        var page = await PageAsync("Retrofit first");
        var vetoed = await PageAsync("Vetoed");
        var audits = await _site.QueryDatabaseAsync(db => db.Audits.CountAsync(Ct));

        HandlerResult<ContentItem> refused;
        using (var recorder = SaveHookRecorder.Start())
        {
            recorder.Veto = (row, _) => row is ContentItem content && content.Id == vetoed.Id;
            refused = await UnpublishAsync(vetoed.Id);
        }

        Assert.False(refused.Success);
        Assert.True((await _build.LoadAsync(vetoed.Id)).Published);
        Assert.Equal(audits, await _site.QueryDatabaseAsync(db => db.Audits.CountAsync(Ct)));

        // Not vetoed: one audit row, in the same change
        var result = await UnpublishAsync(page.Id);

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        Assert.Equal(audits + 1, await _site.QueryDatabaseAsync(db => db.Audits.CountAsync(Ct)));
        Assert.True(await _site.QueryDatabaseAsync(db =>
            db.Audits.AnyAsync(a => a.Description == $"{_site.CurrentUser.Name} Unpublished Retrofit first", Ct)));
    }

    // The tree's Unpublish (and the editor's ▾, which takes the same path): the Content section's check, the service,
    // the notification and the editor's event
    [Fact]
    public async Task ZA902_the_tree_s_unpublish_takes_a_page_with_an_empty_required_field_off_the_site()
    {
        var page = await PageAsync("Retrofit first", summary: string.Empty);
        await RequireSummaryAsync();

        using var scope = _site.CreateScope();
        var services = scope.ServiceProvider;
        var text = services.GetRequiredService<IStringLocalizer<ZauberText>>();
        var notifications = new NotificationService();
        var unpublished = await ContentPublishing.UnpublishAsync(page.Id, "'Retrofit first' unpublished",
            services.GetRequiredService<IContentPublishingService>(), services.GetRequiredService<IBackOfficeAccessService>(),
            new AdministratorSignedIn(_site.CurrentUser.Id), notifications, services.GetRequiredService<AppState>(), text);

        Assert.True(unpublished, string.Join("; ", notifications.Messages.Select(m => $"{m.Summary} {m.Detail}")));
        Assert.Equal("'Retrofit first' unpublished", Assert.Single(notifications.Messages).Summary);
        Assert.False((await _build.LoadAsync(page.Id)).Published);
    }

    private async Task RequireSummaryAsync()
    {
        var type = await _build.StoredTypeAsync(_pageType.Id);
        type.ContentProperties.Single(p => p.Alias == "summary").IsRequired = true;
        var saved = await _build.SaveTypeAsync(type);
        Assert.True(saved.Success, TestSite.Describe(saved.Messages));
    }

    private async Task<ContentItem> PageAsync(string name, string summary = "A summary")
    {
        var page = await _build.NewAsync(_pageType, name, ("heading", name), ("summary", summary));
        page.Published = true;
        var result = await _build.WithContentService(s => s.SaveContentAsync(
            new SaveContentParameters { Content = page }, Ct));
        Assert.True(result.Success, TestSite.Describe(result.Messages));
        return result.Entity!;
    }

    private async Task<HandlerResult<ContentItem>> UnpublishAsync(Guid id)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IContentPublishingService>()
            .UnpublishContentAsync(new UnpublishContentParameters { ContentId = id }, Ct);
    }

    /// <summary>The signed-in administrator, as the admin's circuit sees them (the Admin role opens every section).</summary>
    private sealed class AdministratorSignedIn(Guid userId) : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Name, "test-admin"),
                new Claim(ClaimTypes.Role, Constants.Roles.AdminRoleName)
            ], "Test"))));
    }
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class ContentUnpublishTestsOnPostgreSql : ContentUnpublishTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class ContentUnpublishTestsOnSqlServer : ContentUnpublishTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
