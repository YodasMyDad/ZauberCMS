using System.Text.Json;
using ImageResize.Core.Codecs;
using ImageResize.Core.Configuration;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SkiaSharp;
using ZauberCMS.Core.Data.Models;
using ZauberCMS.Core.Jobs;
using ZauberCMS.Core.Media;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Providers;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tests.Infrastructure;
using MediaItem = ZauberCMS.Core.Media.Models.Media;

namespace ZauberCMS.Core.Tests.Media;

/// <summary>
/// ZA-405 (Roadmap D290): the images uploaded before D250 recorded the size they are stored at, so a photo stored on
/// its side has its width and height the wrong way round. The one-off check run by the daily job reads each JPEG,
/// PNG and WebP item through the storage provider and the resizer's codec, stores the size as shown, and marks itself
/// done; a missing or unreadable file is left and the rest are checked.
/// </summary>
public class MediaSizeCheckTests : IAsyncLifetime
{
    /// <summary>Overridden by the PostgreSQL and SQL Server copies of this class at the end of the file.</summary>
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private TestSite _site = null!;

    public async ValueTask InitializeAsync() => _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // 100 x 50 as stored, "turn 90 degrees clockwise": a browser shows it 50 x 100
    private static byte[] SidewaysPhoto => ImageOrientationTests.WithExifOrientation(Image(100, 50, SKEncodedImageFormat.Jpeg), 6);

    [Fact]
    public async Task ZA405_an_item_recorded_with_its_stored_size_reads_as_shown_after_the_check()
    {
        var sideways = await AddMediaAsync("phone.jpg", SidewaysPhoto, 100, 50);
        var recycled = await AddMediaAsync("binned.jpeg", SidewaysPhoto, 100, 50, deleted: true);
        var upright = await AddMediaAsync("logo.png", Image(80, 30, SKEncodedImageFormat.Png), 80, 30);
        var webp = await AddMediaAsync("photo.webp", Image(40, 60, SKEncodedImageFormat.Webp), 0, 0);
        // Not a kind the resizer's codec turns: left as it is, file or not
        var gif = await AddMediaAsync("anim.gif", null, 10, 20);
        var pdf = await AddMediaAsync("doc.pdf", null, 0, 0, MediaType.Document);

        await RunCheckAsync();

        Assert.Equal((50, 100), await SizeAsync(sideways));
        // Recycled items can be restored, so they are corrected too
        Assert.Equal((50, 100), await SizeAsync(recycled));
        Assert.Equal((80, 30), await SizeAsync(upright));
        Assert.Equal((40, 60), await SizeAsync(webp));
        Assert.Equal((10, 20), await SizeAsync(gif));
        Assert.Equal((0, 0), await SizeAsync(pdf));

        var progress = await ProgressAsync();
        Assert.NotNull(progress.CompletedOn);
        Assert.Equal((4, 3, 0, 0), (progress.Checked, progress.Corrected, progress.NotRead, progress.NotSaved));
    }

    [Fact]
    public async Task ZA405_the_flag_stops_a_second_run()
    {
        var sideways = await AddMediaAsync("phone.jpg", SidewaysPhoto, 100, 50);
        await RunCheckAsync();
        Assert.Equal((50, 100), await SizeAsync(sideways));

        // Set back by hand, and a new item recorded the old way: a done check reads neither
        await SetSizeAsync(sideways, 100, 50);
        var later = await AddMediaAsync("later.jpg", SidewaysPhoto, 100, 50);
        await RunCheckAsync();

        Assert.Equal((100, 50), await SizeAsync(sideways));
        Assert.Equal((100, 50), await SizeAsync(later));
        Assert.Equal(1, await _site.QueryDatabaseAsync(db =>
            db.GlobalDatas.CountAsync(x => x.Alias == MediaSizeCheck.FlagAlias, Ct)));

        // Deleting the row runs it again
        await _site.QueryDatabaseAsync(db =>
            db.GlobalDatas.Where(x => x.Alias == MediaSizeCheck.FlagAlias).ExecuteDeleteAsync(Ct));
        await RunCheckAsync();
        Assert.Equal((50, 100), await SizeAsync(sideways));
        Assert.Equal((50, 100), await SizeAsync(later));
    }

    [Fact]
    public async Task ZA405_a_missing_or_unreadable_file_does_not_stop_the_rest()
    {
        var missing = await AddMediaAsync("gone.jpg", null, 100, 50);
        var broken = await AddMediaAsync("broken.png", "not an image"u8.ToArray(), 100, 50);
        var sideways = await AddMediaAsync("phone.jpg", SidewaysPhoto, 100, 50);

        await RunCheckAsync();

        Assert.Equal((100, 50), await SizeAsync(missing));
        Assert.Equal((100, 50), await SizeAsync(broken));
        Assert.Equal((50, 100), await SizeAsync(sideways));
        var progress = await ProgressAsync();
        Assert.NotNull(progress.CompletedOn);
        Assert.Equal((3, 1, 2), (progress.Checked, progress.Corrected, progress.NotRead));
    }

    // More rows than one batch, in the database's own order of ids: every page is read
    [Fact]
    public async Task ZA405_a_library_larger_than_a_batch_is_checked_to_the_end()
    {
        var sideways = new List<MediaItem>();
        for (var i = 0; i < MediaSizeCheck.BatchSize + 5; i++)
        {
            if (i % 50 == 0)
            {
                sideways.Add(await AddMediaAsync($"phone{i}.jpg", SidewaysPhoto, 100, 50));
            }
            else
            {
                await AddMediaAsync($"doc{i}.pdf", null, 0, 0, MediaType.Document);
            }
        }

        await RunCheckAsync();

        foreach (var item in sideways)
        {
            Assert.Equal((50, 100), await SizeAsync(item));
        }

        // Each image read once: a cursor that read a row twice, or skipped one, counts another number
        var progress = await ProgressAsync();
        Assert.Equal((sideways.Count, sideways.Count), (progress.Checked, progress.Corrected));
    }

    [Fact]
    public async Task ZA405_a_run_stopped_part_way_carries_on_after_the_last_row_it_saved()
    {
        await AddMediaAsync("one.jpg", SidewaysPhoto, 100, 50);
        await AddMediaAsync("two.jpg", SidewaysPhoto, 100, 50);
        var ordered = await _site.QueryDatabaseAsync(db => db.Medias.OrderBy(x => x.Id).Select(x => x.Id).ToListAsync(Ct));
        // What a run that saved its first batch and was stopped by a shutdown left
        await _site.QueryDatabaseAsync(async db =>
        {
            db.GlobalDatas.Add(new GlobalData
            {
                Alias = MediaSizeCheck.FlagAlias,
                Data = JsonSerializer.Serialize(new MediaSizeCheck.Progress { CheckedUpTo = ordered[0], Checked = 1 })
            });
            return await db.SaveChangesAsync(Ct);
        });

        await RunCheckAsync();

        Assert.Equal((100L, 50L), await _site.QueryDatabaseAsync(db =>
            db.Medias.Where(x => x.Id == ordered[0]).Select(x => new ValueTuple<long, long>(x.Width, x.Height)).SingleAsync(Ct)));
        Assert.Equal((50L, 100L), await _site.QueryDatabaseAsync(db =>
            db.Medias.Where(x => x.Id == ordered[1]).Select(x => new ValueTuple<long, long>(x.Width, x.Height)).SingleAsync(Ct)));
        var progress = await ProgressAsync();
        Assert.Equal((2, 1), (progress.Checked, progress.Corrected));
    }

    [Fact]
    public async Task ZA405_the_sizes_go_through_the_save_hooks_and_a_refusal_leaves_them_but_finishes()
    {
        var sideways = await AddMediaAsync("phone.jpg", SidewaysPhoto, 100, 50);

        using (var recorder = SaveHookRecorder.Start())
        {
            recorder.Veto = (row, _) => row is MediaItem;
            await RunCheckAsync();
            // The hook saw the corrected row: in the batch, then on its own (one refused row stops a whole save)
            var seen = recorder.Before<MediaItem>(EntityState.Modified);
            Assert.Equal(2, seen.Count);
            Assert.All(seen, row => Assert.Equal((sideways.Id, 50L, 100L), (row.Id, row.Width, row.Height)));
        }

        Assert.Equal((100, 50), await SizeAsync(sideways));
        var progress = await ProgressAsync();
        Assert.NotNull(progress.CompletedOn);
        Assert.Equal((0, 1), (progress.Corrected, progress.NotSaved));
    }

    [Fact]
    public async Task ZA405_one_refused_row_does_not_cost_the_rest_of_its_batch()
    {
        var refused = await AddMediaAsync("refused.jpg", SidewaysPhoto, 100, 50);
        var kept = await AddMediaAsync("kept.jpg", SidewaysPhoto, 100, 50);

        using (var recorder = SaveHookRecorder.Start())
        {
            recorder.Veto = (row, _) => row is MediaItem media && media.Id == refused.Id;
            await RunCheckAsync();
        }

        Assert.Equal((100, 50), await SizeAsync(refused));
        Assert.Equal((50, 100), await SizeAsync(kept));
        var progress = await ProgressAsync();
        Assert.NotNull(progress.CompletedOn);
        Assert.Equal((1, 1), (progress.Corrected, progress.NotSaved));
    }

    // On the server that runs the clean-up (Zauber:Jobs:DailyCleanup, D61); a job turned off does not start at all
    // (BackgroundJobsTests)
    [Fact]
    public async Task ZA405_the_daily_job_runs_the_check()
    {
        var sideways = await AddMediaAsync("phone.jpg", SidewaysPhoto, 100, 50);
        var job = _site.Services.GetServices<IHostedService>().OfType<DailyJob>().Single();

        await job.RunAsync(Ct);

        Assert.Equal((50, 100), await SizeAsync(sideways));
        Assert.NotNull((await ProgressAsync()).CompletedOn);
    }

    [Fact]
    public async Task ZA405_the_disk_provider_opens_only_files_under_the_web_root()
    {
        var sideways = await AddMediaAsync("phone.jpg", SidewaysPhoto, 100, 50);
        using var scope = _site.CreateScope();
        var storage = scope.ServiceProvider.GetRequiredService<ProviderService>().GetRequiredStorageProvider();
        await File.WriteAllTextAsync(Path.Combine(_site.App.Environment.ContentRootPath, "secret.txt"), "x", Ct);

        await using (var file = await storage.OpenFileAsync(sideways.Url!, Ct))
        {
            Assert.NotNull(file);
            Assert.Equal(SidewaysPhoto.Length, file.Length);
        }

        Assert.Null(await storage.OpenFileAsync("media/none/gone.jpg", Ct));
        Assert.Null(await storage.OpenFileAsync("../secret.txt", Ct));
        Assert.Null(await storage.OpenFileAsync("/../secret.txt", Ct));
        Assert.Null(await storage.OpenFileAsync("", Ct));
    }

    private async Task RunCheckAsync() =>
        await ActivatorUtilities.CreateInstance<MediaSizeCheck>(_site.Services).RunAsync(Ct);

    private async Task<MediaSizeCheck.Progress> ProgressAsync()
    {
        var data = await _site.QueryDatabaseAsync(db => db.GlobalDatas
            .Where(x => x.Alias == MediaSizeCheck.FlagAlias).Select(x => x.Data).SingleAsync(Ct));
        return JsonSerializer.Deserialize<MediaSizeCheck.Progress>(data!)!;
    }

    private async Task<MediaItem> AddMediaAsync(string fileName, byte[]? content, long width, long height,
        MediaType type = MediaType.Image, bool deleted = false)
    {
        var url = $"media/{Guid.NewGuid()}/{fileName}";
        if (content != null)
        {
            var path = Path.Combine(_site.App.Environment.WebRootPath, url.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllBytesAsync(path, content, Ct);
        }

        // As stored before D250: written straight to the table, with the size the upload recorded then
        var media = new MediaItem
        {
            Name = fileName, Url = url, MediaType = type, Width = width, Height = height, Deleted = deleted
        };
        await _site.QueryDatabaseAsync(async db =>
        {
            db.Medias.Add(media);
            return await db.SaveChangesAsync(Ct);
        });
        return media;
    }

    private Task<(long Width, long Height)> SizeAsync(MediaItem media) =>
        _site.QueryDatabaseAsync(db => db.Medias.Where(x => x.Id == media.Id)
            .Select(x => new ValueTuple<long, long>(x.Width, x.Height)).SingleAsync(Ct));

    private Task SetSizeAsync(MediaItem media, long width, long height) =>
        _site.QueryDatabaseAsync(db => db.Medias.Where(x => x.Id == media.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Width, width).SetProperty(x => x.Height, height), Ct));

    internal static byte[] Image(int width, int height, SKEncodedImageFormat format)
    {
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(new SKColor(200, 30, 30));
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, 90);
        return data.ToArray();
    }
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class MediaSizeCheckTestsOnPostgreSql : MediaSizeCheckTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class MediaSizeCheckTestsOnSqlServer : MediaSizeCheckTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}

/// <summary>
/// ZA-405: the check with a storage provider of the test's own. One that cannot read its files back (it keeps
/// <see cref="IStorageProvider.OpenFileAsync"/>'s default), or none at all, makes the check wait; one that fails for
/// some files, or whose item gets a new file while it is read, leaves those items and checks the rest.
/// </summary>
public class MediaSizeCheckStorageTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static byte[] SidewaysPhoto =>
        ImageOrientationTests.WithExifOrientation(MediaSizeCheckTests.Image(100, 50, SKEncodedImageFormat.Jpeg), 6);

    [Fact]
    public async Task ZA405_a_provider_that_cannot_read_its_files_leaves_the_items_and_the_check_waits()
    {
        await using var site = await SiteWithAsync(typeof(WriteOnlyStorageProvider).FullName);
        var media = await AddMediaAsync(site, "phone.jpg", null);

        await RunCheckAsync(site);
        await RunCheckAsync(site);

        Assert.Equal((100L, 50L), await SizeAsync(site, media));
        var progress = await ProgressAsync(site);
        // Not done: a provider that gains OpenFileAsync later gets its images checked
        Assert.Null(progress.CompletedOn);
        Assert.Contains(typeof(WriteOnlyStorageProvider).FullName!, progress.Note);
        Assert.Equal((0, 0), (progress.Checked, progress.NotRead));
    }

    [Fact]
    public async Task ZA405_a_site_without_a_storage_provider_waits()
    {
        await using var site = await SiteWithAsync("");
        await AddMediaAsync(site, "phone.jpg", null);

        await RunCheckAsync(site);

        var progress = await ProgressAsync(site);
        Assert.Null(progress.CompletedOn);
        Assert.Contains("Zauber:Plugins:StorageProvider", progress.Note);
    }

    [Fact]
    public async Task ZA405_a_file_the_provider_fails_on_is_left_and_the_rest_are_checked()
    {
        await using var site = await SiteWithAsync(typeof(HookedStorageProvider).FullName);
        var good = await AddMediaAsync(site, "good.jpg", SidewaysPhoto);
        var failing = await AddMediaAsync(site, "failing.jpg", SidewaysPhoto);
        var unsupported = await AddMediaAsync(site, "unsupported.jpg", SidewaysPhoto);
        HookedStorageProvider.OnOpen.Value = url =>
            url == failing.Url ? throw new IOException("The store is unreachable")
            : url == unsupported.Url ? throw new NotSupportedException("Not this one")
            : Task.CompletedTask;
        try
        {
            await RunCheckAsync(site);
        }
        finally
        {
            HookedStorageProvider.OnOpen.Value = null;
        }

        Assert.Equal((100L, 50L), await SizeAsync(site, failing));
        // Another file was given back, so the NotSupportedException is that file's, not the provider's
        Assert.Equal((100L, 50L), await SizeAsync(site, unsupported));
        Assert.Equal((50L, 100L), await SizeAsync(site, good));
        var progress = await ProgressAsync(site);
        Assert.NotNull(progress.CompletedOn);
        Assert.Equal((3, 1, 2), (progress.Checked, progress.Corrected, progress.NotRead));
    }

    [Fact]
    public async Task ZA405_an_item_given_a_new_file_while_it_is_read_keeps_the_new_files_size()
    {
        await using var site = await SiteWithAsync(typeof(HookedStorageProvider).FullName);
        var replaced = await AddMediaAsync(site, "replaced.jpg", SidewaysPhoto);
        var renamed = await AddMediaAsync(site, "renamed.jpg", SidewaysPhoto);
        // While its file is read, an editor uploads a new file over one item (the same address and recorded size,
        // another file size) and renames the other
        HookedStorageProvider.OnOpen.Value = url => site.QueryDatabaseAsync(db => url == replaced.Url
            ? db.Medias.Where(x => x.Id == replaced.Id).ExecuteUpdateAsync(u => u.SetProperty(x => x.FileSize, 1234), Ct)
            : db.Medias.Where(x => x.Id == renamed.Id).ExecuteUpdateAsync(u => u.SetProperty(x => x.Name, "New name"), Ct));
        try
        {
            await RunCheckAsync(site);
        }
        finally
        {
            HookedStorageProvider.OnOpen.Value = null;
        }

        Assert.Equal((100L, 50L), await SizeAsync(site, replaced));
        Assert.Equal((50L, 100L), await SizeAsync(site, renamed));
        Assert.Equal(1, (await ProgressAsync(site)).Corrected);
    }

    private static Task<TestSite> SiteWithAsync(string? storageProvider) =>
        TestSite.CreateAsync(new Dictionary<string, string?> { ["Zauber:Plugins:StorageProvider"] = storageProvider });

    private static async Task RunCheckAsync(TestSite site) =>
        await ActivatorUtilities.CreateInstance<MediaSizeCheck>(site.Services).RunAsync(Ct);

    private static async Task<MediaItem> AddMediaAsync(TestSite site, string fileName, byte[]? content)
    {
        var url = $"media/{Guid.NewGuid()}/{fileName}";
        if (content != null)
        {
            var path = Path.Combine(site.App.Environment.WebRootPath, url.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllBytesAsync(path, content, Ct);
        }

        var media = new MediaItem
        {
            Name = fileName, Url = url, MediaType = MediaType.Image, Width = 100, Height = 50,
            FileSize = content?.Length ?? 0
        };
        await site.QueryDatabaseAsync(async db =>
        {
            db.Medias.Add(media);
            return await db.SaveChangesAsync(Ct);
        });
        return media;
    }

    private static Task<(long Width, long Height)> SizeAsync(TestSite site, MediaItem media) =>
        site.QueryDatabaseAsync(db => db.Medias.Where(x => x.Id == media.Id)
            .Select(x => new ValueTuple<long, long>(x.Width, x.Height)).SingleAsync(Ct));

    private static async Task<MediaSizeCheck.Progress> ProgressAsync(TestSite site)
    {
        var data = await site.QueryDatabaseAsync(db => db.GlobalDatas
            .Where(x => x.Alias == MediaSizeCheck.FlagAlias).Select(x => x.Data).SingleAsync(Ct));
        return JsonSerializer.Deserialize<MediaSizeCheck.Progress>(data!)!;
    }
}

/// <summary>
/// The disk provider with a hook before each file is opened, in the async flow of the test that sets it: chosen only
/// by the tests that configure it.
/// </summary>
public class HookedStorageProvider(IServiceProvider services) : IStorageProvider
{
    public static readonly AsyncLocal<Func<string, Task>?> OnOpen = new();

    private readonly DiskStorageProvider _disk = ActivatorUtilities.CreateInstance<DiskStorageProvider>(services);

    public Task<HandlerResult<MediaItem>> SaveFile(IBrowserFile browserFile, MediaItem? existingMedia = null,
        string? parentFolderName = null, bool overwrite = true) =>
        _disk.SaveFile(browserFile, existingMedia, parentFolderName, overwrite);

    public Task<bool> DeleteFile(string? url) => _disk.DeleteFile(url);

    public Task<HandlerResult<MediaItem>> CanUseFile(IBrowserFile browserFile, bool onlyImages = false) =>
        _disk.CanUseFile(browserFile, onlyImages);

    public async Task<Stream?> OpenFileAsync(string url, CancellationToken cancellationToken = default)
    {
        if (OnOpen.Value is { } hook)
        {
            await hook(url);
        }

        return await _disk.OpenFileAsync(url, cancellationToken);
    }
}

/// <summary>A storage provider written before <c>OpenFileAsync</c>: chosen only by the test that configures it.</summary>
public class WriteOnlyStorageProvider : IStorageProvider
{
    public Task<HandlerResult<MediaItem>> SaveFile(IBrowserFile browserFile, MediaItem? existingMedia = null,
        string? parentFolderName = null, bool overwrite = true) => throw new NotSupportedException();

    public Task<bool> DeleteFile(string? url) => Task.FromResult(false);

    public Task<HandlerResult<MediaItem>> CanUseFile(IBrowserFile browserFile, bool onlyImages = false) =>
        throw new NotSupportedException();
}

/// <summary>
/// ZA-440: the orientation-aware codec copied a stream that cannot seek (a remote store's, as the size check reads
/// files) into memory whole before ImageResize's <c>MaxSourceBytes</c> was checked; it stops at the limit now.
/// </summary>
public class OrientingImageCodecStreamTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ZA440_a_stream_that_cannot_seek_is_read_no_further_than_MaxSourceBytes()
    {
        var options = Options.Create(new ImageResizeOptions { MaxSourceBytes = 1000 });
        var codec = new OrientingImageCodec(new SkiaCodec(options, NullLogger<SkiaCodec>.Instance), options);
        var large = new NonSeekableStream(new byte[1_000_000]);

        await Assert.ThrowsAsync<InvalidOperationException>(() => codec.ProbeAsync(large, Ct));

        Assert.True(large.BytesRead < 200_000, $"Read {large.BytesRead} bytes of a file over the 1000-byte limit");
    }

    [Fact]
    public async Task ZA440_a_stream_that_cannot_seek_under_the_limit_is_probed()
    {
        var photo = ImageOrientationTests.WithExifOrientation(MediaSizeCheckTests.Image(100, 50, SKEncodedImageFormat.Jpeg), 6);
        var options = Options.Create(new ImageResizeOptions());
        var codec = new OrientingImageCodec(new SkiaCodec(options, NullLogger<SkiaCodec>.Instance), options);

        Assert.Equal((50, 100, "image/jpeg"), await codec.ProbeAsync(new NonSeekableStream(photo), Ct));
    }

    private sealed class NonSeekableStream(byte[] content) : Stream
    {
        private readonly MemoryStream _inner = new(content);

        public long BytesRead { get; private set; }

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            var read = _inner.Read(buffer, offset, count);
            BytesRead += read;
            return read;
        }

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _inner.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
