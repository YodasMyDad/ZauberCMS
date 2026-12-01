using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.ContextMenus.ContentMenus;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Sections.Interfaces;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Shared.Services;
using ZauberCMS.Core.Tests.Infrastructure;
using static ZauberCMS.Core.Tests.Infrastructure.ContentBuilder;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// Roadmap R3.6 (RV-140): a publish is refused while a page above the page isn't published, as Umbraco's
/// <c>ContentService.StrategyCanPublish</c> refuses it (<c>IsPathPublished</c>), on every path that publishes: the
/// editor's Save and publish and the tree's Publish (R2.7), both <c>SaveContentAsync</c>. A root page has no parent
/// and is never refused; a save that publishes nothing (Save only, sort, move) is not checked. Runs on SQLite here and
/// on PostgreSQL and SQL Server in the classes at the end.
/// </summary>
public class ContentPublishTests : IAsyncLifetime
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
        _pageType = await _build.TypeAsync("page", properties: [TextBox("heading")]);
    }

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task Publish_refused_when_parent_not_published()
    {
        var parent = await SavePageAsync("Journal", published: false);
        var child = await _build.NewAsync(_pageType, "Shortlist", ("heading", "Six buildings"));
        child.ParentId = parent.Id;
        child.IsRootContent = false;

        // A new page saved and published under it
        var created = await SaveAsync(child);

        Assert.False(created.Success);
        Assert.Equal(
            "Shortlist can't be published because its parent page, Journal, isn't published. Publish that page first.",
            Assert.Single(created.Messages).Message);
        Assert.False(await _build.ExistsAsync(child.Id));

        // The same page saved unpublished, then Save and publish
        child.Published = false;
        var saved = await SaveAsync(child);
        Assert.True(saved.Success, TestSite.Describe(saved.Messages));
        var stored = await _build.LoadAsync(child.Id);
        stored.Published = true;
        SetValue(stored, "heading", "Ranked");

        var published = await SaveAsync(stored);

        Assert.False(published.Success);
        Assert.Contains("its parent page, Journal, isn't published", TestSite.Describe(published.Messages));
        var after = await _build.LoadAsync(child.Id);
        Assert.False(after.Published);
        Assert.Equal("Six buildings", after.GetValue<string>("heading"));
    }

    [Fact]
    public async Task Root_page_is_never_refused()
    {
        var root = await _build.NewAsync(_pageType, "Home", ("heading", "Welcome"));
        root.Published = false;
        Assert.True((await SaveAsync(root)).Success);

        var stored = await _build.LoadAsync(root.Id);
        stored.Published = true;
        var published = await SaveAsync(stored);

        Assert.True(published.Success, TestSite.Describe(published.Messages));
        Assert.True((await _build.LoadAsync(root.Id)).Published);
    }

    [Fact]
    public async Task Publish_under_a_published_parent_goes_through()
    {
        var parent = await SavePageAsync("Journal", published: true);
        var child = await SavePageAsync("Shortlist", published: true, parent.Id);

        Assert.True((await _build.LoadAsync(child.Id)).Published);
    }

    [Fact]
    public async Task Publish_refused_when_a_page_further_up_is_not_published()
    {
        var home = await SavePageAsync("Home", published: true);
        var journal = await SavePageAsync("Journal", published: true, home.Id);
        var post = await SavePageAsync("Post", published: true, journal.Id);
        await UnpublishAsync(home.Id);

        // Journal is still published, Home above it is not: Home is the page to publish first
        var stored = await _build.LoadAsync(post.Id);
        SetValue(stored, "heading", "Changed");
        var published = await SaveAsync(stored);

        Assert.False(published.Success);
        Assert.Equal("Post can't be published because Home, a page above it, isn't published. Publish that page first.",
            Assert.Single(published.Messages).Message);
    }

    [Fact]
    public async Task Saves_that_publish_nothing_are_not_refused()
    {
        var parent = await SavePageAsync("Journal", published: true);
        var child = await SavePageAsync("Post", published: true, parent.Id);
        var other = await SavePageAsync("Archive", published: false);
        await UnpublishAsync(parent.Id);

        // Save only: a draft of the published page
        var draft = await _build.LoadAsync(child.Id);
        SetValue(draft, "heading", "Draft");
        var drafted = await _build.SaveTreeAsync(draft, [], draftOnly: true);
        Assert.True(drafted.Success, TestSite.Describe(drafted.Messages));

        // A move of the published page under another unpublished page (the tree's Move: no property data)
        var moving = await _build.LoadAsync(child.Id);
        moving.ParentId = other.Id;
        var moved = await _build.WithContentService(s => s.SaveContentAsync(
            new SaveContentParameters { Content = moving, ExcludePropertyData = true }, Ct));
        Assert.True(moved.Success, TestSite.Describe(moved.Messages));

        // An unpublished page saved as it is
        var unpublished = await SavePageAsync("Notes", published: false, other.Id);
        Assert.False((await _build.LoadAsync(unpublished.Id)).Published);
    }

    [Fact]
    public async Task Making_a_page_published_without_property_data_is_refused_too()
    {
        var parent = await SavePageAsync("Journal", published: false);
        var child = await SavePageAsync("Post", published: false, parent.Id);

        var stored = await _build.LoadAsync(child.Id);
        stored.Published = true;
        var result = await _build.WithContentService(s => s.SaveContentAsync(
            new SaveContentParameters { Content = stored, ExcludePropertyData = true }, Ct));

        Assert.False(result.Success);
        Assert.False((await _build.LoadAsync(child.Id)).Published);
    }

    [Fact]
    public async Task Tree_publish_is_refused_when_parent_not_published()
    {
        var parent = await SavePageAsync("Journal", published: false);
        var child = await SavePageAsync("Shortlist", published: false, parent.Id);

        using var scope = _site.CreateScope();
        var services = scope.ServiceProvider;
        var text = services.GetRequiredService<IStringLocalizer<ZauberText>>();
        var notifications = new NotificationService();
        var published = await ContentPublishing.SetPublishedAsync(child.Id, publish: true,
            services.GetRequiredService<IContentService>(), services.GetRequiredService<IBackOfficeAccessService>(),
            new AdministratorSignedIn(_site.CurrentUser.Id),
            new ValidateService<ContentItem>(services.GetRequiredService<ExtensionManager>(), notifications, text),
            notifications, services.GetRequiredService<AppState>(), text);

        Assert.False(published);
        Assert.False((await _build.LoadAsync(child.Id)).Published);
        Assert.Contains(notifications.Messages, m =>
            m.Detail == "Shortlist can't be published because its parent page, Journal, isn't published. Publish that page first." ||
            m.Summary == "Shortlist can't be published because its parent page, Journal, isn't published. Publish that page first.");

        // Once the parent is published, the tree's Publish goes through
        Assert.True((await SaveAsync(Published(await _build.LoadAsync(parent.Id)))).Success);
        Assert.True(await ContentPublishing.SetPublishedAsync(child.Id, publish: true,
            services.GetRequiredService<IContentService>(), services.GetRequiredService<IBackOfficeAccessService>(),
            new AdministratorSignedIn(_site.CurrentUser.Id),
            new ValidateService<ContentItem>(services.GetRequiredService<ExtensionManager>(), notifications, text),
            notifications, services.GetRequiredService<AppState>(), text));
        Assert.True((await _build.LoadAsync(child.Id)).Published);
    }

    private static ContentItem Published(ContentItem content)
    {
        content.Published = true;
        return content;
    }

    private async Task<ContentItem> SavePageAsync(string name, bool published, Guid? parentId = null)
    {
        var page = await _build.NewAsync(_pageType, name, ("heading", name));
        page.Published = published;
        page.ParentId = parentId;
        page.IsRootContent = parentId == null;
        var result = await SaveAsync(page);
        Assert.True(result.Success, TestSite.Describe(result.Messages));
        return result.Entity!;
    }

    private async Task UnpublishAsync(Guid id)
    {
        var stored = await _build.LoadAsync(id);
        stored.Published = false;
        var result = await SaveAsync(stored);
        Assert.True(result.Success, TestSite.Describe(result.Messages));
    }

    private Task<ZauberCMS.Core.Shared.Models.HandlerResult<ContentItem>> SaveAsync(ContentItem content) =>
        _build.WithContentService(s => s.SaveContentAsync(new SaveContentParameters { Content = content }, Ct));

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
public class ContentPublishTestsOnPostgreSql : ContentPublishTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class ContentPublishTestsOnSqlServer : ContentPublishTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
