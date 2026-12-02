using System.Security.Claims;
using ImageResize.Core.Interfaces;
using ImageResize.Models;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SkiaSharp;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Middleware;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Settings;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tests.Infrastructure;
using ZauberCMS.Core.Tests.Shared;
using MediaItem = ZauberCMS.Core.Media.Models.Media;

namespace ZauberCMS.Core.Tests.Media;

/// <summary>
/// ZA-1260: a media item whose file is replaced (the item page's Remove file, then a new file and Save; a plugin; an
/// import) kept the old file on disk. It was still served at its old address, outside the restricted list (which knows
/// a file only through its row), and no delete ever removed it. Now the old file and its resized copies go with the
/// change, as Umbraco removes a replaced file; a save that fails removes the file it wrote and gives the item handed in
/// its file back; a file another item points at, or one written over at the same address, stays.
/// </summary>
public class MediaReplaceFileTests : IAsyncLifetime
{
    /// <summary>Overridden by the PostgreSQL and SQL Server copies of this class at the end of the file.</summary>
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private TestSite _site = null!;

    // The disk provider, except that a delete of a file under "locked/" fails, as a file held open does on Windows
    public async ValueTask InitializeAsync() => _site = await TestSite.CreateAsync(
        new Dictionary<string, string?> { ["Zauber:Plugins:StorageProvider"] = typeof(LockedFileStorageProvider).FullName },
        databaseProvider: DatabaseProvider);

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ZA1260_A_replaced_file_goes_with_its_resized_copies_and_only_the_new_one_is_restricted()
    {
        var item = await CreateAsync(new PngFile("contract.png"), requiresAuthentication: true);
        var oldUrl = item.Url!;
        var copy = await ResizeAsync(oldUrl);

        // As the item page saves it: Remove image blanks the address, then the new file is chosen
        item.Url = string.Empty;
        var result = await SaveAsync(new SaveMediaParameters { MediaToSave = item, IsUpdate = true, FileToSave = new PngFile("contract-v2.png") });

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        var stored = await StoredAsync(item.Id);
        Assert.EndsWith("/contract-v2.png", stored.Url);
        Assert.True(File.Exists(PhysicalPath(stored.Url!)));
        Assert.False(File.Exists(PhysicalPath(oldUrl)), "the replaced file is still on disk, served at its old address");
        Assert.False(File.Exists(copy), "the replaced image's resized copy is still on disk");

        // The restricted list has the new file, and an anonymous request for it is refused
        var restricted = await WithServiceAsync(s => s.GetRestrictedMediaAccessAsync(new GetRestrictedMediaUrlsParameters(), Ct));
        Assert.Contains(restricted.Keys, key => key.EndsWith("contract-v2.png", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(restricted.Keys, key => key.EndsWith("/contract.png", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(StatusCodes.Status401Unauthorized, await AnonymousStatusAsync("/" + stored.Url));
    }

    [Fact]
    public async Task ZA1260_A_save_refused_after_the_new_file_is_written_keeps_the_old_file_and_leaves_no_new_one()
    {
        var item = await CreateAsync(new PngFile("photo.png"));
        var oldUrl = item.Url!;
        item.Url = string.Empty;
        // Longer than its column: refused by the save itself, after the file is written (D281)
        item.AltTag = new string('a', 1001);

        var result = await SaveAsync(new SaveMediaParameters { MediaToSave = item, IsUpdate = true, FileToSave = new PngFile("photo-v2.png") });

        Assert.False(result.Success);
        Assert.Equal(oldUrl, (await StoredAsync(item.Id)).Url);
        Assert.True(File.Exists(PhysicalPath(oldUrl)));
        Assert.False(File.Exists(PhysicalPath($"media/{item.Id}/photo-v2.png")), "the refused save's file is on disk with no row");
        // The item handed in has its file back, as it was handed in: a form shows the file it has, not one not stored
        Assert.Equal(string.Empty, item.Url);
        Assert.Equal(MediaType.Image, item.MediaType);
    }

    [Fact]
    public async Task ZA1260_A_new_item_whose_save_is_refused_leaves_no_file()
    {
        var item = new MediaItem { Name = new string('n', 1001), MediaType = MediaType.Image };

        var result = await SaveAsync(new SaveMediaParameters { MediaToSave = item, FileToSave = new PngFile("orphan.png") });

        Assert.False(result.Success);
        Assert.False(File.Exists(PhysicalPath($"media/{item.Id}/orphan.png")), "the refused item's file is on disk with no row");
        Assert.Null(item.Url);
        Assert.Equal(0, await _site.QueryDatabaseAsync(db => db.Medias.CountAsync(x => x.Id == item.Id, Ct)));
    }

    // A later step of the save failing after the row was stored (a save hook, no transaction): the row points at the
    // new file, so it stays, and the item keeps its new file's fields (lane p6f's review)
    [Fact]
    public async Task ZA1260_A_file_a_stored_row_points_at_stays_when_a_later_step_of_the_save_fails()
    {
        var item = new MediaItem { Name = "Kept", MediaType = MediaType.Image };
        HandlerResult<MediaItem> result;
        using (var recorder = SaveHookRecorder.Start())
        {
            recorder.ThrowAfterSaveFor = typeof(MediaItem);
            result = await SaveAsync(new SaveMediaParameters { MediaToSave = item, FileToSave = new PngFile("kept.png") });
        }

        Assert.False(result.Success);
        var stored = await StoredAsync(item.Id);
        Assert.Equal(stored.Url, item.Url);
        Assert.True(File.Exists(PhysicalPath(stored.Url!)), "a stored row points at a file the failed save removed");
    }

    [Fact]
    public async Task ZA1260_A_file_saved_under_the_same_name_is_the_new_file()
    {
        var item = await CreateAsync(new PngFile("logo.png", size: 4));
        var url = item.Url!;

        var result = await SaveAsync(new SaveMediaParameters { MediaToSave = item, IsUpdate = true, FileToSave = new PngFile("logo.png", size: 8) });

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        var stored = await StoredAsync(item.Id);
        Assert.Equal(url, stored.Url);
        Assert.True(File.Exists(PhysicalPath(url)));
        Assert.Equal(8, stored.Width);
    }

    [Fact]
    public async Task ZA1260_An_old_file_another_item_points_at_is_kept()
    {
        var item = await CreateAsync(new PngFile("shared.png"));
        var oldUrl = item.Url!;
        await _site.QueryDatabaseAsync(async db =>
        {
            db.Medias.Add(new MediaItem { Name = "Same file", MediaType = MediaType.Image, Url = oldUrl, Deleted = true });
            return await db.SaveChangesAsync(Ct);
        });

        var result = await SaveAsync(new SaveMediaParameters { MediaToSave = item, IsUpdate = true, FileToSave = new PngFile("other.png") });

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        Assert.True(File.Exists(PhysicalPath(oldUrl)), "a file another item (one in the recycle bin) points at was removed");
    }

    [Fact]
    public async Task ZA1260_An_old_file_that_cannot_be_removed_refuses_the_save_and_leaves_no_new_file()
    {
        var item = new MediaItem { Name = "Locked", MediaType = MediaType.Image, Url = $"{LockedFileStorageProvider.LockedFolder}/{Guid.NewGuid()}/locked.png" };
        await _site.QueryDatabaseAsync(async db =>
        {
            db.Medias.Add(item);
            return await db.SaveChangesAsync(Ct);
        });
        var lockedUrl = item.Url;

        var result = await SaveAsync(new SaveMediaParameters { MediaToSave = item, IsUpdate = true, FileToSave = new PngFile("unlocked.png") });

        Assert.False(result.Success);
        Assert.Contains(result.Messages, m => m.Message.Contains(lockedUrl, StringComparison.Ordinal));
        Assert.Equal(lockedUrl, (await StoredAsync(item.Id)).Url);
        Assert.False(File.Exists(PhysicalPath($"media/{item.Id}/unlocked.png")), "the rolled back save's file is on disk with no row");
    }

    private async Task<MediaItem> CreateAsync(IBrowserFile file, bool requiresAuthentication = false)
    {
        var result = await SaveAsync(new SaveMediaParameters
        {
            MediaToSave = new MediaItem { Name = file.Name, MediaType = MediaType.Image, RequiresAuthentication = requiresAuthentication },
            FileToSave = file
        });
        Assert.True(result.Success, TestSite.Describe(result.Messages));
        Assert.True(File.Exists(PhysicalPath(result.Entity!.Url!)));
        // As a page loads it: a copy of the stored row
        return await StoredAsync(result.Entity.Id);
    }

    private Task<HandlerResult<MediaItem>> SaveAsync(SaveMediaParameters parameters) =>
        WithServiceAsync(s => s.SaveMediaAsync(parameters, Ct));

    private async Task<T> WithServiceAsync<T>(Func<IMediaService, Task<T>> call)
    {
        using var scope = _site.CreateScope();
        return await call(scope.ServiceProvider.GetRequiredService<IMediaService>());
    }

    private Task<MediaItem> StoredAsync(Guid id) =>
        _site.QueryDatabaseAsync(db => db.Medias.AsNoTracking().SingleAsync(x => x.Id == id, Ct));

    private string PhysicalPath(string url) =>
        Path.Combine(_site.App.Environment.WebRootPath, url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

    private async Task<string> ResizeAsync(string url)
    {
        var resizer = _site.Services.GetRequiredService<IImageResizerService>();
        var resized = await resizer.EnsureResizedAsync(url, new ResizeOptions(4, null, null), Ct);
        Assert.True(File.Exists(resized.CachedPath));
        return resized.CachedPath;
    }

    private async Task<int> AnonymousStatusAsync(string path)
    {
        var middleware = new RestrictedMediaMiddleware(_ => Task.CompletedTask, _site.Services,
            _site.Services.GetRequiredService<IOptions<ZauberSettings>>());
        var context = new DefaultHttpContext
        {
            RequestServices = _site.Services,
            User = new ClaimsPrincipal(new ClaimsIdentity())
        };
        context.Request.Path = path;
        context.Response.Body = new MemoryStream();
        await middleware.InvokeAsync(context);
        return context.Response.StatusCode;
    }

    private sealed class PngFile(string name, int size = 8) : IBrowserFile
    {
        private readonly byte[] _content = Png(size);

        public string Name => name;
        public DateTimeOffset LastModified => DateTimeOffset.UtcNow;
        public long Size => _content.Length;
        public string ContentType => "image/png";

        public Stream OpenReadStream(long maxAllowedSize = 512000, CancellationToken cancellationToken = default) =>
            new MemoryStream(_content);

        private static byte[] Png(int size)
        {
            using var bitmap = new SKBitmap(size, size);
            bitmap.Erase(SKColors.CornflowerBlue);
            using var image = SKImage.FromBitmap(bitmap);
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            return data.ToArray();
        }
    }
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class MediaReplaceFileTestsOnPostgreSql : MediaReplaceFileTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class MediaReplaceFileTestsOnSqlServer : MediaReplaceFileTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
