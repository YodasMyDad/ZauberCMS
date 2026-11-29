using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tests.Infrastructure;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// ZP-262 (Roadmap D470): a page whose parent is still in the recycle bin is restored to another place, as Umbraco's
/// Restore offers, with the save the admin's Restore makes (<c>RecycleBinRestore.RestoreContentAsync</c>: the page read
/// with its children, unpublished and binned ones too, then saved without property data, out of the bin and under the
/// place chosen): the pages that went to the bin with it come back too, and every one gets its new path.
/// </summary>
public class ContentRestorePlaceTests : IAsyncLifetime
{
    /// <summary>Overridden by the PostgreSQL and SQL Server copies of this class at the end of the file.</summary>
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private TestSite _site = null!;
    private ContentType _pageType = null!;

    public async ValueTask InitializeAsync()
    {
        _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);
        _pageType = await _site.CreateContentTypeAsync("page");
    }

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ZP262_a_page_under_a_binned_page_is_restored_under_a_live_one_with_the_pages_binned_with_it()
    {
        var home = await _site.CreateContentAsync(_pageType, "Home");
        var old = await _site.CreateContentAsync(_pageType, "Old section");
        var news = await _site.CreateContentAsync(_pageType, "News", old.Id);
        var story = await _site.CreateContentAsync(_pageType, "Story", news.Id);
        Assert.True((await RecycleAsync(news.Id)).Success);
        await Task.Delay(20, Ct);
        Assert.True((await RecycleAsync(old.Id)).Success);

        var refused = await RestoreAsync(news.Id, changeParent: false, parentId: null);
        var result = await RestoreAsync(news.Id, changeParent: true, parentId: home.Id);

        // Back under its binned parent is refused (it would be in neither tree); under Home it comes back with Story
        Assert.False(refused.Success);
        Assert.True(result.Success, TestSite.Describe(result.Messages));
        var stored = await StoredAsync(news.Id, story.Id, old.Id);
        Assert.False(stored[news.Id].Deleted);
        Assert.Equal(home.Id, stored[news.Id].ParentId);
        Assert.False(stored[news.Id].IsRootContent);
        Assert.Equal([home.Id, news.Id], stored[news.Id].Path);
        Assert.False(stored[story.Id].Deleted);
        Assert.Equal([home.Id, news.Id, story.Id], stored[story.Id].Path);
        Assert.True(stored[old.Id].Deleted);
    }

    [Fact]
    public async Task ZP262_a_page_is_restored_at_the_root()
    {
        var old = await _site.CreateContentAsync(_pageType, "Old section");
        var news = await _site.CreateContentAsync(_pageType, "News", old.Id);
        Assert.True((await RecycleAsync(old.Id)).Success);

        var result = await RestoreAsync(news.Id, changeParent: true, parentId: null);

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        var stored = (await StoredAsync(news.Id))[news.Id];
        Assert.False(stored.Deleted);
        Assert.Null(stored.ParentId);
        Assert.True(stored.IsRootContent);
        Assert.Equal([news.Id], stored.Path);
    }

    private async Task<HandlerResult<ContentItem>> RestoreAsync(Guid id, bool changeParent, Guid? parentId)
    {
        using var scope = _site.CreateScope();
        var contentService = scope.ServiceProvider.GetRequiredService<IContentService>();
        var page = (await contentService.GetContentAsync(new GetContentParameters
            { Id = id, IncludeChildren = true, IncludeUnpublished = true, IncludeDeleted = true }, Ct))!;
        page.Deleted = false;
        if (changeParent)
        {
            page.ParentId = parentId;
            page.IsRootContent = parentId == null;
        }

        return await contentService.SaveContentAsync(new SaveContentParameters { Content = page, ExcludePropertyData = true }, Ct);
    }

    private async Task<HandlerResult<ContentItem>> RecycleAsync(Guid id)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IContentService>().DeleteContentAsync(
            new DeleteContentParameters { ContentId = id, MoveToRecycleBin = true }, Ct);
    }

    private async Task<Dictionary<Guid, ContentItem>> StoredAsync(params Guid[] ids) =>
        (await _site.QueryDatabaseAsync(db => db.Contents.AsNoTracking().Where(x => ids.Contains(x.Id)).ToListAsync(Ct)))
        .ToDictionary(x => x.Id);
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class ContentRestorePlaceTestsOnPostgreSql : ContentRestorePlaceTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class ContentRestorePlaceTestsOnSqlServer : ContentRestorePlaceTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
