using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Membership;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Parameters;
using ZauberCMS.Core.Tags.Interfaces;
using ZauberCMS.Core.Tags.Models;
using ZauberCMS.Core.Tags.Parameters;
using ZauberCMS.Core.Tests.Infrastructure;
using AuditItem = ZauberCMS.Core.Audit.Models.Audit;
using MediaItem = ZauberCMS.Core.Media.Models.Media;

namespace ZauberCMS.Core.Tests.Shared;

/// <summary>
/// AGENTS.md rule 5: a change's audit row is staged on the change's context and written by its one save, so a change a
/// save hook stops, or one that fails, leaves no row, and a hook that refuses the row stops the change. ZA-880 (a media
/// save wrote its row first, in a save of its own), ZA-881 (the same in the tag service), and the media bin, restore,
/// purge and emptied bin and the user delete, which wrote theirs after the change in a save of their own (ZA-801).
/// Runs on SQLite here and on PostgreSQL and SQL Server in the classes at the end.
/// </summary>
public class ChangeAuditTests : IAsyncLifetime
{
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private TestSite _site = null!;

    public async ValueTask InitializeAsync() => _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task ZA880_a_vetoed_media_save_writes_no_audit_row()
    {
        var folder = (await SaveMediaAsync(new MediaItem { Name = "Folder", MediaType = MediaType.Folder })).Entity!;
        var renamed = await StoredMediaAsync(folder.Id);
        renamed.Name = "Renamed";
        var auditsBefore = await AuditCountAsync();

        using (var recorder = SaveHookRecorder.Start())
        {
            recorder.Veto = (row, _) => row is MediaItem;
            Assert.False((await SaveMediaAsync(new MediaItem { Name = "Vetoed", MediaType = MediaType.Folder })).Success);
            Assert.False((await SaveMediaAsync(renamed, isUpdate: true)).Success);
        }

        Assert.Equal(auditsBefore, await AuditCountAsync());
        Assert.Equal(["Folder"], await _site.QueryDatabaseAsync(db => db.Medias.Select(x => x.Name).ToListAsync(Ct)));

        // Not vetoed, the save writes its row with the change
        var saved = await SaveMediaAsync(renamed, isUpdate: true);
        Assert.True(saved.Success, TestSite.Describe(saved.Messages));
        Assert.Equal(auditsBefore + 1, await AuditCountAsync());
        Assert.True(await HasAuditAsync("test-admin Updated Renamed"));
    }

    [Fact]
    public async Task A_hook_that_refuses_the_audit_row_stops_the_media_change_it_belongs_to()
    {
        var folder = (await SaveMediaAsync(new MediaItem { Name = "Folder", MediaType = MediaType.Folder })).Entity!;
        using var recorder = SaveHookRecorder.Start();
        recorder.Veto = (row, _) => row is AuditItem;

        Assert.False((await SaveMediaAsync(new MediaItem { Name = "Vetoed", MediaType = MediaType.Folder })).Success);
        Assert.False((await DeleteMediaAsync(folder.Id, toRecycleBin: true)).Success);
        Assert.False((await StoredMediaAsync(folder.Id)).Deleted);

        recorder.Veto = null;
        Assert.True((await DeleteMediaAsync(folder.Id, toRecycleBin: true)).Success);
        Assert.True(await HasAuditAsync("test-admin Recycle Binned Folder"));

        recorder.Veto = (row, _) => row is AuditItem;
        Assert.False((await With<IMediaService, bool>(async s => (await s.RestoreMediaAsync(
            new RestoreMediaParameters { MediaId = folder.Id }, Ct)).Success)));
        Assert.True((await StoredMediaAsync(folder.Id)).Deleted);
        Assert.False((await DeleteMediaAsync(folder.Id, toRecycleBin: false)).Success);
        Assert.False((await EmptyRecycleBinAsync()).Success);
        Assert.True(await _site.QueryDatabaseAsync(db => db.Medias.AnyAsync(x => x.Id == folder.Id, Ct)));

        recorder.Veto = null;
        var emptied = await EmptyRecycleBinAsync();
        Assert.True(emptied.Success, TestSite.Describe(emptied.Messages));
        Assert.False(await _site.QueryDatabaseAsync(db => db.Medias.AnyAsync(x => x.Id == folder.Id, Ct)));
        Assert.True(await HasAuditAsync("test-admin Deleted 1 media item(s) from the recycle bin"));
    }

    [Fact]
    public async Task ZA881_a_vetoed_tag_save_or_delete_writes_no_audit_row()
    {
        var news = (await With<ITagService, Tag>(async s =>
            (await s.SaveTagAsync(new SaveTagParameters { TagName = "News" }, Ct)).Entity!));
        var page = await _site.CreateContentAsync(await _site.CreateContentTypeAsync("page"), "Page");
        Assert.True(await With<ITagService, bool>(async s => (await s.SaveTagItemAsync(
            new SaveTagItemParameters { ItemId = page.Id, TagIds = [news.Id] }, Ct)).Success));
        var auditsBefore = await AuditCountAsync();

        using (var recorder = SaveHookRecorder.Start())
        {
            recorder.Veto = (row, _) => row is Tag or TagItem;
            Assert.False(await With<ITagService, bool>(async s =>
                (await s.SaveTagAsync(new SaveTagParameters { TagName = "Sport" }, Ct)).Success));
            Assert.False(await DeleteTagItemsAsync(page.Id));
            Assert.False(await DeleteTagAsync(news.Id));
        }

        Assert.Equal(auditsBefore, await AuditCountAsync());
        Assert.Equal(["News"], await _site.QueryDatabaseAsync(db => db.Tags.Select(x => x.TagName).ToListAsync(Ct)));
        Assert.True(await _site.QueryDatabaseAsync(db => db.TagItems.AnyAsync(x => x.ItemId == page.Id, Ct)));

        // Not vetoed, each writes its row with the change
        Assert.True(await DeleteTagItemsAsync(page.Id));
        Assert.True(await DeleteTagAsync(news.Id));
        Assert.Equal(auditsBefore + 2, await AuditCountAsync());
        Assert.True(await HasAuditAsync($"test-admin Deleted TagItem ({news.Id})"));
        Assert.True(await HasAuditAsync("test-admin Deleted Tag (News)"));
    }

    [Fact]
    public async Task A_hook_that_refuses_the_audit_row_stops_the_user_delete_it_belongs_to()
    {
        var leaver = await _site.CreateUserAsync("leaver");
        var auditsBefore = await AuditCountAsync();

        using (var recorder = SaveHookRecorder.Start())
        {
            recorder.Veto = (row, _) => row is AuditItem;
            Assert.False((await DeleteUserAsync(leaver.Id)).Success);
        }

        Assert.Equal(auditsBefore, await AuditCountAsync());
        Assert.Equal("leaver", await _site.QueryDatabaseAsync(db =>
            db.Users.Where(x => x.Id == leaver.Id).Select(x => x.UserName).SingleAsync(Ct)));

        var deleted = await DeleteUserAsync(leaver.Id);
        Assert.True(deleted.Success, TestSite.Describe(deleted.Messages));
        Assert.Equal(auditsBefore + 1, await AuditCountAsync());
        // Under the erased name, as before
        Assert.True(await HasAuditAsync($"test-admin Deleted {UserAnonymiser.DeletedUserName(leaver.Id)}"));
    }

    private Task<int> AuditCountAsync() => _site.QueryDatabaseAsync(db => db.Audits.CountAsync(Ct));

    private Task<bool> HasAuditAsync(string description) =>
        _site.QueryDatabaseAsync(db => db.Audits.AnyAsync(a => a.Description == description, Ct));

    private Task<MediaItem> StoredMediaAsync(Guid id) =>
        _site.QueryDatabaseAsync(db => db.Medias.AsNoTracking().SingleAsync(x => x.Id == id, Ct));

    private async Task<T> With<TService, T>(Func<TService, Task<T>> call) where TService : notnull
    {
        using var scope = _site.CreateScope();
        return await call(scope.ServiceProvider.GetRequiredService<TService>());
    }

    private Task<ZauberCMS.Core.Shared.Models.HandlerResult<MediaItem>> SaveMediaAsync(MediaItem media,
        bool isUpdate = false) => With<IMediaService, ZauberCMS.Core.Shared.Models.HandlerResult<MediaItem>>(s =>
        s.SaveMediaAsync(new SaveMediaParameters { MediaToSave = media, IsUpdate = isUpdate }, Ct));

    private Task<ZauberCMS.Core.Shared.Models.HandlerResult<MediaItem>> DeleteMediaAsync(Guid id, bool toRecycleBin) =>
        With<IMediaService, ZauberCMS.Core.Shared.Models.HandlerResult<MediaItem>>(s => s.DeleteMediaAsync(
            new DeleteMediaParameters { MediaId = id, MoveToRecycleBin = toRecycleBin, DeleteFile = false }, Ct));

    private Task<ZauberCMS.Core.Shared.Models.HandlerResult<int?>> EmptyRecycleBinAsync() =>
        With<IMediaService, ZauberCMS.Core.Shared.Models.HandlerResult<int?>>(s =>
            s.EmptyMediaRecycleBinAsync(new EmptyMediaRecycleBinParameters { DeleteFiles = false }, Ct));

    private Task<bool> DeleteTagAsync(Guid id) => With<ITagService, bool>(async s =>
        (await s.DeleteTagAsync(new DeleteTagParameters { Id = id }, Ct)).Success);

    private Task<bool> DeleteTagItemsAsync(Guid itemId) => With<ITagService, bool>(async s =>
        (await s.DeleteTagItemAsync(new DeleteTagItemParameters { ItemId = itemId }, Ct)).Success);

    private Task<ZauberCMS.Core.Shared.Models.HandlerResult<ZauberCMS.Core.Membership.Models.User>> DeleteUserAsync(
        Guid id) => With<IMembershipService, ZauberCMS.Core.Shared.Models.HandlerResult<ZauberCMS.Core.Membership.Models.User>>(
        s => s.DeleteUserAsync(new DeleteUserParameters { Id = id }, Ct));
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class ChangeAuditTestsOnPostgreSql : ChangeAuditTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class ChangeAuditTestsOnSqlServer : ChangeAuditTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
