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
/// Where media are and in what order (Phase 10ui-2i): a folder's levels in its sort order, then name, as Umbraco's
/// media tree (ZA-597, Roadmap D471); a folder never moved into itself and what is below a moved item given its new
/// path (ZA-620); an item restored to another place when its folder is still in the recycle bin (ZP-262, D470). On
/// all three databases: the order of names that tie and the position read are each database's.
/// </summary>
public class MediaOrderAndPlacesTests : IAsyncLifetime
{
    /// <summary>Overridden by the PostgreSQL and SQL Server copies of this class at the end of the file.</summary>
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private TestSite _site = null!;

    public async ValueTask InitializeAsync() => _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // ZA-597 ------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task ZA597_a_folder_s_level_is_in_sort_order_then_name_and_each_item_is_found_at_its_place()
    {
        var folder = await SaveNewAsync("Photos", MediaType.Folder);
        // Sorted ones first by their number, a tie by name; those never sorted (0) first, in name order
        var zebra = await SaveNewAsync("Zebra", MediaType.Image, folder.Id, sortOrder: 2);
        var apple = await SaveNewAsync("Apple", MediaType.Image, folder.Id, sortOrder: 3);
        var mango = await SaveNewAsync("Mango", MediaType.Image, folder.Id, sortOrder: 2);
        var unsortedB = await SaveNewAsync("Banana", MediaType.Image, folder.Id);
        var unsortedA = await SaveNewAsync("Avocado", MediaType.Image, folder.Id);
        // Saved with 0 into a sorted folder, they went last (below); put them back to 0 for the tie
        await SetSortOrderAsync(unsortedB.Id, 0);
        await SetSortOrderAsync(unsortedA.Id, 0);
        var expected = new[] { unsortedA.Id, unsortedB.Id, mango.Id, zebra.Id, apple.Id };

        var level = await LevelAsync(new MediaTreeLevelParameters { ParentId = folder.Id });
        var positions = new List<int>();
        foreach (var id in expected)
        {
            positions.Add((await LevelAsync(new MediaTreeLevelParameters { ParentId = folder.Id, TargetId = id })).Skip);
        }

        var listed = await WithServiceAsync(s => s.QueryMediaAsync(new QueryMediaParameters
        {
            WhereClause = m => m.ParentId == folder.Id, OrderBy = GetMediaOrderBy.SortOrder, AmountPerPage = 50
        }, Ct));

        Assert.Equal(expected, level.Items.Select(x => x.Id));
        Assert.Equal(Enumerable.Range(0, expected.Length), positions);
        // A site's own list of a folder in the admin's order
        Assert.Equal(expected, listed.Items.Select(x => x.Id));
    }

    [Fact]
    public async Task ZA597_a_new_item_goes_last_in_a_folder_someone_sorted_and_by_name_in_one_never_sorted()
    {
        var sorted = await SaveNewAsync("Sorted", MediaType.Folder);
        await SaveNewAsync("B", MediaType.Image, sorted.Id, sortOrder: 1);
        await SaveNewAsync("C", MediaType.Image, sorted.Id, sortOrder: 2);
        var unsorted = await SaveNewAsync("Unsorted", MediaType.Folder);
        await SaveNewAsync("C", MediaType.Image, unsorted.Id);

        var lastInSorted = await SaveNewAsync("A", MediaType.Image, sorted.Id);
        var firstInUnsorted = await SaveNewAsync("A", MediaType.Image, unsorted.Id);

        // Umbraco's new media are put after the others; a folder never sorted keeps its name order (all 0)
        Assert.Equal(3, lastInSorted.SortOrder);
        Assert.Equal(lastInSorted.Id, (await LevelAsync(new MediaTreeLevelParameters { ParentId = sorted.Id })).Items[^1].Id);
        Assert.Equal(0, firstInUnsorted.SortOrder);
        Assert.Equal(firstInUnsorted.Id, (await LevelAsync(new MediaTreeLevelParameters { ParentId = unsorted.Id })).Items[0].Id);
    }

    // ZA-620 ------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task ZA620_a_folder_cannot_be_moved_into_itself_or_a_folder_inside_it()
    {
        var top = await SaveNewAsync("Top", MediaType.Folder);
        var inside = await SaveNewAsync("Inside", MediaType.Folder, top.Id);
        var deeper = await SaveNewAsync("Deeper", MediaType.Folder, inside.Id);

        var intoItself = await MoveAsync(top.Id, top.Id);
        var intoDeeper = await MoveAsync(top.Id, deeper.Id);

        // It and everything in it went out of every tree: its parents looped
        Assert.False(intoItself.Success);
        Assert.False(intoDeeper.Success);
        Assert.Contains(intoDeeper.Messages, m => m.Message == "A folder can't be moved into itself or a folder inside it");
        Assert.Null((await StoredAsync(top.Id)).ParentId);
    }

    [Fact]
    public async Task ZA620_what_is_below_a_moved_folder_gets_its_new_path()
    {
        var from = await SaveNewAsync("From", MediaType.Folder);
        var to = await SaveNewAsync("To", MediaType.Folder);
        var moved = await SaveNewAsync("Moved", MediaType.Folder, from.Id);
        var inside = await SaveNewAsync("Inside", MediaType.Folder, moved.Id);
        var file = await SaveNewAsync("File", MediaType.Image, inside.Id);

        var result = await MoveAsync(moved.Id, to.Id);

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        // The trees open the levels on the way to an item from its path (D321); they were the old folder's
        Assert.Equal([to.Id, moved.Id], (await StoredAsync(moved.Id)).Path);
        Assert.Equal([to.Id, moved.Id, inside.Id], (await StoredAsync(inside.Id)).Path);
        Assert.Equal([to.Id, moved.Id, inside.Id, file.Id], (await StoredAsync(file.Id)).Path);
    }

    // ZP-262 ------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task ZP262_an_item_whose_folder_is_in_the_bin_is_restored_to_another_folder_with_what_went_with_it()
    {
        var old = await SaveNewAsync("Old", MediaType.Folder);
        var album = await SaveNewAsync("Album", MediaType.Folder, old.Id);
        var photo = await SaveNewAsync("Photo", MediaType.Image, album.Id);
        var target = await SaveNewAsync("Target", MediaType.Folder);
        Assert.True((await DeleteAsync(album.Id)).Success);
        await Task.Delay(20, Ct);
        Assert.True((await DeleteAsync(old.Id)).Success);

        var refused = await RestoreAsync(new RestoreMediaParameters { MediaId = album.Id });
        var result = await RestoreAsync(new RestoreMediaParameters
            { MediaId = album.Id, ChangeParent = true, ParentId = target.Id });

        // Back where it was is refused while its folder is binned; another place takes it, its photo with it
        Assert.False(refused.Success);
        Assert.True(result.Success, TestSite.Describe(result.Messages));
        var stored = await StoredAsync(album.Id);
        Assert.False(stored.Deleted);
        Assert.Equal(target.Id, stored.ParentId);
        Assert.Equal([target.Id, album.Id], stored.Path);
        var storedPhoto = await StoredAsync(photo.Id);
        Assert.False(storedPhoto.Deleted);
        Assert.Equal([target.Id, album.Id, photo.Id], storedPhoto.Path);
        Assert.True((await StoredAsync(old.Id)).Deleted);
        Assert.Contains(album.Id, (await LevelAsync(new MediaTreeLevelParameters { ParentId = target.Id })).Items.Select(x => x.Id));
    }

    [Fact]
    public async Task ZP262_an_item_is_restored_to_the_top_level()
    {
        var old = await SaveNewAsync("Old", MediaType.Folder);
        var photo = await SaveNewAsync("Photo", MediaType.Image, old.Id);
        Assert.True((await DeleteAsync(old.Id)).Success);

        var result = await RestoreAsync(new RestoreMediaParameters { MediaId = photo.Id, ChangeParent = true });

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        var stored = await StoredAsync(photo.Id);
        Assert.False(stored.Deleted);
        Assert.Null(stored.ParentId);
        Assert.Equal([photo.Id], stored.Path);
    }

    [Fact]
    public async Task ZP262_another_place_must_be_a_live_folder_and_not_the_item_or_a_folder_below_it()
    {
        var old = await SaveNewAsync("Old", MediaType.Folder);
        var album = await SaveNewAsync("Album", MediaType.Folder, old.Id);
        var below = await SaveNewAsync("Below", MediaType.Folder, album.Id);
        var binnedFolder = await SaveNewAsync("Binned", MediaType.Folder);
        var image = await SaveNewAsync("Image", MediaType.Image);
        Assert.True((await DeleteAsync(binnedFolder.Id)).Success);
        Assert.True((await DeleteAsync(old.Id)).Success);

        foreach (var place in new Guid?[] { binnedFolder.Id, image.Id, album.Id, below.Id, Guid.NewGuid() })
        {
            var result = await RestoreAsync(new RestoreMediaParameters { MediaId = album.Id, ChangeParent = true, ParentId = place });

            Assert.False(result.Success);
            Assert.Contains(result.Messages, m => m.Message == "Choose a folder that is not in the recycle bin to restore it to");
        }

        Assert.True((await StoredAsync(album.Id)).Deleted);
    }

    private async Task<MediaItem> SaveNewAsync(string name, MediaType type, Guid? parentId = null, int sortOrder = 0)
    {
        var result = await WithServiceAsync(s => s.SaveMediaAsync(new SaveMediaParameters
        {
            MediaToSave = new MediaItem
            {
                Name = name, MediaType = type, ParentId = parentId, SortOrder = sortOrder,
                Url = type == MediaType.Folder ? null : $"media/{Guid.NewGuid()}/{name}.png"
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

    private Task<HandlerResult<MediaItem>> DeleteAsync(Guid id) =>
        WithServiceAsync(s => s.DeleteMediaAsync(new DeleteMediaParameters { MediaId = id, MoveToRecycleBin = true }, Ct));

    private Task<HandlerResult<MediaItem>> RestoreAsync(RestoreMediaParameters parameters) =>
        WithServiceAsync(s => s.RestoreMediaAsync(parameters, Ct));

    private Task<TreeLevel<MediaItem>> LevelAsync(MediaTreeLevelParameters parameters) =>
        WithServiceAsync(s => s.GetMediaTreeLevelAsync(parameters, Ct));

    private Task<int> SetSortOrderAsync(Guid id, int sortOrder) =>
        _site.QueryDatabaseAsync(db => db.Medias.Where(x => x.Id == id)
            .ExecuteUpdateAsync(x => x.SetProperty(m => m.SortOrder, sortOrder), Ct));

    private async Task<T> WithServiceAsync<T>(Func<IMediaService, Task<T>> call)
    {
        using var scope = _site.CreateScope();
        return await call(scope.ServiceProvider.GetRequiredService<IMediaService>());
    }

    private Task<MediaItem> StoredAsync(Guid id) =>
        _site.QueryDatabaseAsync(db => db.Medias.AsNoTracking().SingleAsync(x => x.Id == id, Ct));
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class MediaOrderAndPlacesTestsOnPostgreSql : MediaOrderAndPlacesTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class MediaOrderAndPlacesTestsOnSqlServer : MediaOrderAndPlacesTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
