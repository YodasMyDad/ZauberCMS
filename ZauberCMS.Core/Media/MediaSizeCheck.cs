using System.Text.Json;
using ImageResize.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Data.Models;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Providers;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Services;

namespace ZauberCMS.Core.Media;

/// <summary>
/// The one-off check of the width and height of the images uploaded before they were read as shown (ZA-405, Roadmap
/// D290). Until D250 an upload recorded the size the file is stored at, so a photo stored on its side (EXIF
/// orientation 5 to 8) has its width and height the wrong way round: the rich-text image dialog writes them into the
/// <c>&lt;img&gt;</c>, and the media page shows them. Each JPEG, PNG and WebP item, recycled ones too (they can be
/// restored), is read through the storage provider and probed with the resizer's codec, which gives the size as
/// shown, and an item whose recorded size differs gets the probed one.
/// <list type="bullet">
/// <item>Run by the daily clean-up (<c>DailyJob</c>, so on the one server of a web farm that runs it, D61), in the
/// background, never in the start.</item>
/// <item>In batches by id, each saved through <c>SaveChangesAndLog</c> with the progress, so a run stopped by a
/// shutdown carries on where it was at the next run.</item>
/// <item>A missing or unreadable file is logged and left; the others are checked.</item>
/// <item>Once per site: the <c>GlobalData</c> row <see cref="FlagAlias"/> records the progress and, at the end, that
/// it is done. Deleting that row runs it again (every item it corrected reads the same the second time).</item>
/// <item>A site with no storage provider, or one that cannot read its files back, waits: the reason is logged once
/// and kept in the row, and each daily run tries again, so a provider that gains <c>OpenFileAsync</c> gets its
/// images checked.</item>
/// </list>
/// </summary>
internal sealed class MediaSizeCheck(
    IServiceScopeFactory scopeFactory,
    IImageResizerService imageResizerService,
    ILogger<MediaSizeCheck> logger)
{
    /// <summary>The <c>GlobalData.Alias</c> of the row with the check's progress (<see cref="Progress"/>).</summary>
    internal const string FlagAlias = "ZauberMediaSizesChecked";

    /// <summary>How many media rows are read, probed and saved at a time.</summary>
    internal const int BatchSize = 100;

    /// <summary>How long one file may take to open and probe; a slower one (a store that hangs) is not read.</summary>
    internal static readonly TimeSpan FileTimeout = TimeSpan.FromMinutes(2);

    // The kinds the resizer's codec turns by their EXIF orientation (D250)
    private static readonly HashSet<string> Kinds = new(StringComparer.OrdinalIgnoreCase)
        { ".jpg", ".jpeg", ".png", ".webp" };

    /// <summary>What the <see cref="FlagAlias"/> row holds, as JSON.</summary>
    internal sealed record Progress
    {
        /// <summary>The id of the last media row checked; the next run carries on after it.</summary>
        public Guid? CheckedUpTo { get; set; }

        /// <summary>When the check finished: it does not run again.</summary>
        public DateTime? CompletedOn { get; set; }

        public int Checked { get; set; }

        public int Corrected { get; set; }

        /// <summary>Items whose file was missing or could not be read: they keep their size.</summary>
        public int NotRead { get; set; }

        /// <summary>Items whose corrected size a save hook or the database refused: they keep their size.</summary>
        public int NotSaved { get; set; }

        /// <summary>Why the check is waiting (no storage provider, or one that cannot read its files back).</summary>
        public string? Note { get; set; }
    }

    private sealed record Item(Guid Id, string? Url, long Width, long Height, long FileSize);

    private sealed record Correction(Item Read, long Width, long Height);

    /// <summary>Runs the check, or carries it on, unless it is done.</summary>
    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        var progress = await ReadProgressAsync(cancellationToken);
        if (progress?.CompletedOn != null)
        {
            return;
        }

        progress ??= new Progress();
        using var storageScope = scopeFactory.CreateScope();
        var storage = storageScope.ServiceProvider.GetRequiredService<ProviderService>().StorageProvider;
        if (storage == null)
        {
            // Zauber:Plugins:StorageProvider is blank: the site stores no files (D83)
            await WaitAsync(progress, "No storage provider is set (Zauber:Plugins:StorageProvider)",
                cancellationToken);
            return;
        }

        logger.LogInformation("Checking the width and height recorded for each image uploaded before they were read " +
                              "as shown (ZA-405), after media item {CheckedUpTo}", progress.CheckedUpTo);
        var codec = imageResizerService.GetCodec();
        var opened = false;
        while (true)
        {
            var page = await ReadPageAsync(progress.CheckedUpTo, cancellationToken);
            if (page.Count == 0)
            {
                break;
            }

            var atStart = progress with { };
            var corrections = new List<Correction>();
            var unsupported = new List<(Item Item, NotSupportedException Error)>();
            foreach (var item in page)
            {
                if (!IsImage(item.Url))
                {
                    continue;
                }

                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeout.CancelAfter(FileTimeout);
                Stream? file;
                try
                {
                    file = await storage.OpenFileAsync(item.Url!, timeout.Token);
                }
                catch (NotSupportedException ex)
                {
                    // IStorageProvider.OpenFileAsync's default (or a wrapper round a provider that keeps it), unless
                    // the provider has given other files back: decided after the batch
                    unsupported.Add((item, ex));
                    continue;
                }
                catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                {
                    // A store's error or time-out: this item is left, the others are checked
                    progress.Checked++;
                    NotRead(progress, item, ex);
                    continue;
                }

                opened = true;
                progress.Checked++;
                if (file == null)
                {
                    progress.NotRead++;
                    logger.LogWarning("The file of media item {MediaId} ({Url}) is missing: its width and height " +
                                      "were not checked", item.Id, item.Url);
                    continue;
                }

                try
                {
                    await using (file)
                    {
                        var (width, height, _) = await codec.ProbeAsync(file, timeout.Token);
                        if (width > 0 && height > 0 && (width != item.Width || height != item.Height))
                        {
                            corrections.Add(new Correction(item, width, height));
                        }
                    }
                }
                catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                {
                    // Not an image the codec can read, over ImageResize's MaxSourceBytes, or too slow
                    NotRead(progress, item, ex);
                }
            }

            if (unsupported.Count > 0 && !opened)
            {
                // Not one file given back: this provider cannot read its files back, and nothing of the batch is kept
                await WaitAsync(atStart, $"{storage.GetType().FullName} cannot read its files back " +
                                          "(IStorageProvider.OpenFileAsync)", cancellationToken);
                return;
            }

            foreach (var (item, error) in unsupported)
            {
                progress.Checked++;
                NotRead(progress, item, error);
            }

            await SaveAsync(corrections, progress, page[^1].Id, cancellationToken);
            if (page.Count < BatchSize)
            {
                break;
            }
        }

        progress.CompletedOn = DateTime.UtcNow;
        progress.Note = null;
        await SaveAsync([], progress, progress.CheckedUpTo, cancellationToken);
        logger.LogInformation("Checked the width and height of {Checked} images (ZA-405): {Corrected} corrected, " +
                              "{NotRead} not read, {NotSaved} not saved", progress.Checked, progress.Corrected,
            progress.NotRead, progress.NotSaved);
    }

    // By the address's path: a remote store's address may carry a query (a signature) or a fragment
    private static bool IsImage(string? url)
    {
        if (url.IsNullOrWhiteSpace())
        {
            return false;
        }

        var end = url!.IndexOfAny(['?', '#']);
        return Kinds.Contains(Path.GetExtension(end < 0 ? url : url[..end]));
    }

    private void NotRead(Progress progress, Item item, Exception ex)
    {
        progress.NotRead++;
        logger.LogWarning(ex, "The file of media item {MediaId} ({Url}) could not be read: its width and height " +
                              "were not checked", item.Id, item.Url);
    }

    // Logged once per reason, kept in the row; the next daily run tries again
    private async Task WaitAsync(Progress progress, string reason, CancellationToken cancellationToken)
    {
        if (progress.Note == reason)
        {
            return;
        }

        logger.LogWarning("The check of the width and height of images uploaded before they were read as shown " +
                          "(ZA-405) is waiting: {Reason}. Their sizes are left as they are; it tries again every day",
            reason);
        progress.Note = reason;
        await SaveAsync([], progress, progress.CheckedUpTo, cancellationToken);
    }

    // Recycled items too (AGENTS.md rule 4): they can be restored with the size they were given
    private async Task<List<Item>> ReadPageAsync(Guid? after, CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
        var query = dbContext.Medias.AsNoTracking().Where(x => x.Url != null);
        if (after != null)
        {
            var last = after.Value;
            query = query.Where(x => x.Id > last);
        }

        return await query.OrderBy(x => x.Id).Take(BatchSize)
            .Select(x => new Item(x.Id, x.Url, x.Width, x.Height, x.FileSize))
            .ToListAsync(cancellationToken);
    }

    private async Task<Progress?> ReadProgressAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
        var rows = await dbContext.GlobalDatas.AsNoTracking().Where(x => x.Alias == FlagAlias)
            .OrderBy(x => x.DateCreated).Select(x => x.Data).ToListAsync(cancellationToken);
        var read = rows.Select(Parse).ToList();
        // Two servers that both started it (a farm with the clean-up on twice) may each have written a row: either
        // finishing counts. A row that cannot be read starts the check again (it reads the same the second time).
        return read.FirstOrDefault(x => x?.CompletedOn != null) ?? read.FirstOrDefault();
    }

    private static Progress? Parse(string? data)
    {
        if (data.IsNullOrWhiteSpace())
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<Progress>(data!);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // The batch's sizes and the progress up to cursor in one save. One refused row stops a whole save (D28), and the
    // database may fail: then each row is saved on its own with the cursor where it was (a run stopped here repeats
    // the batch), and the progress after them. Nothing saved at all stops the run: the next one carries on from the
    // last progress saved.
    private async Task SaveAsync(List<Correction> corrections, Progress progress, Guid? cursor,
        CancellationToken cancellationToken)
    {
        var corrected = await TrySaveAsync(corrections, progress, cursor, cancellationToken);
        if (corrected == null && corrections.Count > 0)
        {
            foreach (var correction in corrections)
            {
                // SaveChangesAndLog reports a cancelled save as a refused one
                cancellationToken.ThrowIfCancellationRequested();
                var one = await TrySaveAsync([correction], progress, progress.CheckedUpTo, cancellationToken);
                if (one == null)
                {
                    progress.NotSaved++;
                }
                else
                {
                    progress.Corrected += one.Value;
                }
            }

            corrected = await TrySaveAsync([], progress, cursor, cancellationToken);
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (corrected == null)
        {
            throw new InvalidOperationException("The progress of the media size check could not be saved");
        }

        progress.Corrected += corrected.Value;
        progress.CheckedUpTo = cursor;
    }

    /// <returns>How many items the save corrected, or <c>null</c> when it was refused.</returns>
    private async Task<int?> TrySaveAsync(List<Correction> corrections, Progress progress, Guid? cursor,
        CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var services = scope.ServiceProvider;
        var dbContext = services.GetRequiredService<IZauberDbContext>();

        var changed = new List<Models.Media>();
        if (corrections.Count > 0)
        {
            var byId = corrections.ToDictionary(x => x.Read.Id);
            var ids = byId.Keys.ToList();
            foreach (var row in await dbContext.Medias.Where(x => ids.Contains(x.Id)).ToListAsync(cancellationToken))
            {
                var read = byId[row.Id].Read;
                // Given a new file since it was read: the size saved with it is the new file's (D250)
                if (row.Url != read.Url || row.FileSize != read.FileSize || row.Width != read.Width ||
                    row.Height != read.Height)
                {
                    continue;
                }

                row.Width = byId[row.Id].Width;
                row.Height = byId[row.Id].Height;
                changed.Add(row);
            }
        }

        var flag = await dbContext.GlobalDatas.Where(x => x.Alias == FlagAlias).OrderBy(x => x.DateCreated)
            .FirstOrDefaultAsync(cancellationToken);
        if (flag == null)
        {
            flag = new GlobalData { Alias = FlagAlias };
            dbContext.GlobalDatas.Add(flag);
        }

        flag.Data = JsonSerializer.Serialize(progress with
        {
            CheckedUpTo = cursor, Corrected = progress.Corrected + changed.Count
        });
        flag.DateUpdated = DateTime.UtcNow;

        var cacheService = services.GetRequiredService<ICacheService>();
        var extensionManager = services.GetRequiredService<ExtensionManager>();
        // A batch with nothing to correct writes the progress only, and leaves the media cache alone
        var (saved, messages) = changed.Count > 0
            ? Outcome(await dbContext.SaveChangesAndLog(changed, null, new HandlerResult<Models.Media>(), cacheService,
                extensionManager, cancellationToken))
            : Outcome(await dbContext.SaveChangesAndLog(flag, new HandlerResult<GlobalData>(), cacheService,
                extensionManager, cancellationToken));
        if (saved)
        {
            return changed.Count;
        }

        logger.LogWarning("The media size check's save of {Count} corrected items was refused: {Messages}",
            changed.Count, string.Join("; ", messages.Select(m => m.Message)));
        return null;

        static (bool Saved, List<ResultMessage> Messages) Outcome<T>(HandlerResult<T> result) =>
            (result.Success, result.Messages);
    }
}
