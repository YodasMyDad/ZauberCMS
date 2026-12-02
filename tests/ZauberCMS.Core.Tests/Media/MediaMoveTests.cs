using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tests.Infrastructure;
using MediaItem = ZauberCMS.Core.Media.Models.Media;

namespace ZauberCMS.Core.Tests.Media;

/// <summary>
/// Where media can go and the folder view's pages (UI redesign R6.4, R6.1; Docs/ui-ux/ROADMAP.md): media goes only
/// into a folder, as Umbraco's media move offers folders only, so a file chosen as the parent is refused with
/// <c>media_parentNotFolder</c> (the move panel greys files out; the server refused only a move below itself); and a
/// folder's pages in each order hold every item once, ties broken by the id, so "Show more" never repeats or skips one.
/// On all three databases: each orders ties its own way.
/// </summary>
public class MediaMoveTests : IAsyncLifetime
{
    /// <summary>Overridden by the PostgreSQL and SQL Server copies of this class at the end of the file.</summary>
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private TestSite _site = null!;

    public async ValueTask InitializeAsync() => _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task File_as_parent_is_refused()
    {
        var folder = await SaveNewAsync("Photos", MediaType.Folder);
        var file = await SaveNewAsync("cover.png", MediaType.Image, folder.Id);
        var moved = await SaveNewAsync("logo.png", MediaType.Image);

        var result = await MoveAsync(moved.Id, file.Id);

        Assert.False(result.Success);
        Assert.Contains(result.Messages, m => m.Message == "Media can only go into a folder");
        Assert.Null((await StoredAsync(moved.Id)).ParentId);
    }

    [Fact]
    public async Task A_new_item_under_a_file_is_refused_and_one_into_a_folder_is_saved()
    {
        var folder = await SaveNewAsync("Photos", MediaType.Folder);
        var file = await SaveNewAsync("cover.png", MediaType.Image, folder.Id);

        var underFile = await WithServiceAsync(s => s.SaveMediaAsync(new SaveMediaParameters
        {
            MediaToSave = new MediaItem { Name = "Inside a file", MediaType = MediaType.Folder },
            ParentFolderId = file.Id
        }, Ct));
        var moveToFolder = await MoveAsync((await SaveNewAsync("logo.png", MediaType.Image)).Id, folder.Id);

        Assert.False(underFile.Success);
        Assert.Contains(underFile.Messages, m => m.Message == "Media can only go into a folder");
        Assert.True(moveToFolder.Success, TestSite.Describe(moveToFolder.Messages));
    }

    [Fact]
    public async Task An_item_stored_under_a_file_before_the_rule_is_saved_where_it_is()
    {
        var file = await SaveNewAsync("cover.png", MediaType.Image);
        var child = await SaveNewAsync("old.png", MediaType.Image);
        // Put there before the rule, as an older site may have it
        await _site.QueryDatabaseAsync(db => db.Medias.Where(x => x.Id == child.Id)
            .ExecuteUpdateAsync(x => x.SetProperty(m => m.ParentId, file.Id), Ct));

        var result = await WithServiceAsync(async s =>
        {
            var media = (await s.GetMediaAsync(new GetMediaParameters { Id = child.Id }, Ct))!;
            media.AltTag = "Changed";
            return await s.SaveMediaAsync(new SaveMediaParameters { MediaToSave = media, IsUpdate = true }, Ct);
        });

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        Assert.Equal("Changed", (await StoredAsync(child.Id)).AltTag);
    }

    [Theory]
    [InlineData(GetMediaOrderBy.DateUpdatedDescending)]
    [InlineData(GetMediaOrderBy.DateUpdated)]
    [InlineData(GetMediaOrderBy.DateCreatedDescending)]
    [InlineData(GetMediaOrderBy.Name)]
    [InlineData(GetMediaOrderBy.NameDescending)]
    public async Task Pages_of_a_folder_hold_each_item_once(GetMediaOrderBy order)
    {
        var folder = await SaveNewAsync("Photos", MediaType.Folder);
        var ids = new List<Guid>();
        for (var i = 0; i < 9; i++)
        {
            ids.Add((await SaveNewAsync("same.png", MediaType.Image, folder.Id)).Id);
        }

        // One date and one name for all: only the id tells them apart
        var at = new DateTime(2026, 11, 1, 9, 0, 0, DateTimeKind.Utc);
        await _site.QueryDatabaseAsync(db => db.Medias.Where(x => x.ParentId == folder.Id)
            .ExecuteUpdateAsync(x => x.SetProperty(m => m.DateUpdated, at).SetProperty(m => m.DateCreated, at), Ct));

        var seen = new List<Guid>();
        for (var page = 1; page <= 3; page++)
        {
            var items = await WithServiceAsync(s => s.QueryMediaAsync(new QueryMediaParameters
            {
                WhereClause = m => m.ParentId == folder.Id, OrderBy = order, PageIndex = page, AmountPerPage = 4
            }, Ct));
            seen.AddRange(items.Items.Select(x => x.Id));
        }

        Assert.Equal(ids.Order(), seen.Order());
    }

    private async Task<MediaItem> SaveNewAsync(string name, MediaType type, Guid? parentId = null)
    {
        var result = await WithServiceAsync(s => s.SaveMediaAsync(new SaveMediaParameters
        {
            MediaToSave = new MediaItem
            {
                Name = name, MediaType = type, ParentId = parentId,
                Url = type == MediaType.Folder ? null : $"media/{Guid.NewGuid()}/{name}"
            }
        }, Ct));
        Assert.True(result.Success, TestSite.Describe(result.Messages));
        return result.Entity!;
    }

    private Task<HandlerResult<MediaItem>> MoveAsync(Guid id, Guid? parentId) => WithServiceAsync(async s =>
    {
        var media = (await s.GetMediaAsync(new GetMediaParameters { Id = id }, Ct))!;
        media.ParentId = parentId;
        return await s.SaveMediaAsync(new SaveMediaParameters { MediaToSave = media, IsUpdate = true }, Ct);
    });

    private async Task<T> WithServiceAsync<T>(Func<IMediaService, Task<T>> call)
    {
        using var scope = _site.CreateScope();
        return await call(scope.ServiceProvider.GetRequiredService<IMediaService>());
    }

    private Task<MediaItem> StoredAsync(Guid id) =>
        _site.QueryDatabaseAsync(db => db.Medias.AsNoTracking().SingleAsync(x => x.Id == id, Ct));
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class MediaMoveTestsOnPostgreSql : MediaMoveTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class MediaMoveTestsOnSqlServer : MediaMoveTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
