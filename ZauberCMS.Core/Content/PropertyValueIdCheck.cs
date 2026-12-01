using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Data.Models;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Services;

namespace ZauberCMS.Core.Content;

/// <summary>
/// A one-off data step after the update to PB (ZA-683): a property value stored with no property id (code that set it
/// by its alias only) gets the id of the property with that alias on its item's type (its own first, then its
/// compositions', as a page save does), so a later rename or removal of the property (RB.2, RB.5, which go by id)
/// reaches it. A page saved since already did this for its own values.
/// <list type="bullet">
/// <item>Run by the daily clean-up (<c>DailyJob</c>, on the one server of a web farm that runs it, D61), never in the
/// start, as <see cref="Media.MediaSizeCheck"/> is (D290).</item>
/// <item>In batches of <see cref="BatchSize"/> values by id, each saved through <c>SaveChangesAndLog</c> with the
/// progress (the last id done) in the <c>GlobalData</c> row <see cref="FlagAlias"/>, so no save is long and a run stopped
/// part-way carries on at the next one (ZA-687). The row says when it is done; deleting it runs the step again.</item>
/// <item>A value whose alias the type does not have is left as it is.</item>
/// </list>
/// </summary>
internal sealed class PropertyValueIdCheck(IServiceScopeFactory scopeFactory, ILogger<PropertyValueIdCheck> logger)
{
    /// <summary>The <c>GlobalData.Alias</c> of the row with the step's progress (<see cref="Progress"/>).</summary>
    internal const string FlagAlias = "ZauberPropertyValueIdsFilled";

    /// <summary>Values read and saved at a time.</summary>
    internal const int BatchSize = 500;

    /// <summary>What the <see cref="FlagAlias"/> row holds, as JSON.</summary>
    internal sealed record Progress
    {
        /// <summary>The last value id done; the next batch starts after it.</summary>
        public Guid? ValuesUpTo { get; set; }

        /// <summary>Every stored value is done; the drafts are next (ZA-688).</summary>
        public bool ValuesDone { get; set; }

        /// <summary>The last draft id done.</summary>
        public Guid? DraftsUpTo { get; set; }

        public int DraftValuesFilled { get; set; }

        /// <summary>When the step finished; null while it is under way.</summary>
        public DateTime? CompletedOn { get; set; }

        public int Filled { get; set; }

        public int Left { get; set; }
    }

    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        var progress = await ReadProgressAsync(cancellationToken) ?? new Progress();
        if (progress.CompletedOn != null)
        {
            return;
        }

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (done, saved) = await RunBatchAsync(progress, cancellationToken);
            if (!saved)
            {
                return;
            }

            if (done)
            {
                break;
            }
        }

        if (progress.Filled > 0)
        {
            logger.LogInformation("Gave {Filled} stored value(s) with no property id the id of their property ({Left} left)",
                progress.Filled, progress.Left);
        }
    }

    /// <summary>
    /// One batch: the next <see cref="BatchSize"/> values with no property id after the cursor, filled and saved with
    /// the progress; with none left, the completion. Returns whether the step is done and whether the save went.
    /// </summary>
    private async Task<(bool Done, bool Saved)> RunBatchAsync(Progress progress, CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var services = scope.ServiceProvider;
        var dbContext = services.GetRequiredService<IZauberDbContext>();
        var next = progress with { };
        // ZA-699: a draft is written whole (its values are one JSON column), so a drafts batch reads and writes its
        // drafts in one repeatable-read transaction: an editor's save of one of them in between waits for the batch
        // (SQL Server, SQLite) or fails it (PostgreSQL; the next run carries on), and is never lost under the batch's
        // older copy. The values batch writes only the property id column, so it needs none.
        await using var transaction = progress.ValuesDone
            ? await dbContext.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, cancellationToken)
            : null;
        if (progress.ValuesDone)
        {
            await FillDraftsAsync(dbContext, next, cancellationToken);
        }
        else
        {
            await FillValuesAsync(dbContext, next, cancellationToken);
        }

        if (!await SaveAsync(dbContext, services, next, cancellationToken))
        {
            return (false, false);
        }

        if (transaction != null)
        {
            await transaction.CommitAsync(cancellationToken);
            // Again after the commit, as SaveAsync cleared before it
            services.GetRequiredService<ICacheService>().ClearCachedItemsWithPrefix(nameof(Models.Content));
        }

        progress.ValuesUpTo = next.ValuesUpTo;
        progress.ValuesDone = next.ValuesDone;
        progress.DraftsUpTo = next.DraftsUpTo;
        progress.CompletedOn = next.CompletedOn;
        progress.Filled = next.Filled;
        progress.DraftValuesFilled = next.DraftValuesFilled;
        progress.Left = next.Left;
        return (next.CompletedOn != null, true);
    }

    /// <summary>
    /// The drafts' values (ZA-688): a pending draft holds its values as JSON, and one saved before ZA-676 can hold a
    /// value with no property id, missed by renames and removals and published again with the page. Filled the same
    /// way, by alias on the draft's type, <see cref="BatchSize"/> drafts at a time by id.
    /// </summary>
    private static async Task FillDraftsAsync(IZauberDbContext dbContext, Progress next,
        CancellationToken cancellationToken)
    {
        var query = dbContext.UnpublishedContent.AsTracking();
        if (next.DraftsUpTo is { } after)
        {
            query = query.Where(x => x.Id > after);
        }

        var drafts = await query.OrderBy(x => x.Id).Take(BatchSize).ToListAsync(cancellationToken);
        if (drafts.Count == 0)
        {
            next.CompletedOn = DateTime.UtcNow;
            return;
        }

        var aliasesByType = new Dictionary<Guid, Dictionary<string, Guid>>();
        foreach (var draft in drafts)
        {
            foreach (var value in draft.JsonContent.PropertyData.Where(v => v.ContentTypePropertyId == Guid.Empty))
            {
                var typeId = draft.JsonContent.ContentTypeId;
                if (!aliasesByType.TryGetValue(typeId, out var aliases))
                {
                    aliases = await AliasesAsync(dbContext, typeId, cancellationToken);
                    aliasesByType[typeId] = aliases;
                }

                if (value.Alias.Length > 0 && aliases.TryGetValue(value.Alias, out var id))
                {
                    value.ContentTypePropertyId = id;
                    next.DraftValuesFilled++;
                }
                else
                {
                    next.Left++;
                }
            }
        }

        next.DraftsUpTo = drafts[^1].Id;
    }

    /// <summary>The next <see cref="BatchSize"/> stored values with no property id after the cursor, filled.</summary>
    private static async Task FillValuesAsync(IZauberDbContext dbContext, Progress next,
        CancellationToken cancellationToken)
    {
        var progress = next;
        var query = from value in dbContext.ContentPropertyValues.AsNoTracking()
            join content in dbContext.Contents on value.ContentId equals content.Id
            where value.ContentTypePropertyId == Guid.Empty
            select new { value.Id, value.Alias, content.ContentTypeId };
        if (progress.ValuesUpTo is { } after)
        {
            query = query.Where(x => x.Id > after);
        }

        var page = await query.OrderBy(x => x.Id).Take(BatchSize).ToListAsync(cancellationToken);
        if (page.Count > 0)
        {
            var ids = page.Select(x => x.Id).ToList();
            var tracked = await dbContext.ContentPropertyValues.AsTracking().Where(v => ids.Contains(v.Id))
                .ToDictionaryAsync(v => v.Id, cancellationToken);
            foreach (var byType in page.GroupBy(x => x.ContentTypeId))
            {
                var aliases = await AliasesAsync(dbContext, byType.Key, cancellationToken);
                foreach (var row in byType)
                {
                    if (tracked.TryGetValue(row.Id, out var value) && row.Alias.Length > 0 &&
                        aliases.TryGetValue(row.Alias, out var id))
                    {
                        value.ContentTypePropertyId = id;
                        next.Filled++;
                    }
                    else
                    {
                        next.Left++;
                    }
                }
            }

            next.ValuesUpTo = page[^1].Id;
        }
        else
        {
            next.ValuesDone = true;
        }
    }

    /// <summary>The type's properties by alias (ignoring case), its own first, then its compositions'.</summary>
    private static async Task<Dictionary<string, Guid>> AliasesAsync(IZauberDbContext dbContext, Guid contentTypeId,
        CancellationToken cancellationToken) =>
        (await ContentTypeCompositions.LoadPropertiesAsync(dbContext, contentTypeId, cancellationToken))
        .Where(p => !string.IsNullOrWhiteSpace(p.Alias))
        .GroupBy(p => p.Alias!, StringComparer.OrdinalIgnoreCase)
        .ToDictionary(g => g.Key, g => g.First().Id, StringComparer.OrdinalIgnoreCase);

    /// <summary>Saves the batch's changes with the progress row in one <c>SaveChangesAndLog</c>.</summary>
    private async Task<bool> SaveAsync(IZauberDbContext dbContext, IServiceProvider services, Progress progress,
        CancellationToken cancellationToken)
    {
        var flag = await dbContext.GlobalDatas.Where(x => x.Alias == FlagAlias).OrderBy(x => x.DateCreated)
            .FirstOrDefaultAsync(cancellationToken);
        if (flag == null)
        {
            flag = new GlobalData { Alias = FlagAlias };
            dbContext.GlobalDatas.Add(flag);
        }

        flag.Data = JsonSerializer.Serialize(progress);
        flag.DateUpdated = DateTime.UtcNow;
        var cacheService = services.GetRequiredService<ICacheService>();
        var saved = await dbContext.SaveChangesAndLog(flag, new HandlerResult<GlobalData>(), cacheService,
            services.GetRequiredService<ExtensionManager>(), cancellationToken);
        if (!saved.Success)
        {
            logger.LogWarning("Values with no property id were not given one; the next daily run carries on: {Messages}",
                string.Join("; ", saved.Messages.Select(m => m.Message)));
            return false;
        }

        cacheService.ClearCachedItemsWithPrefix(nameof(Models.Content));
        return true;
    }

    private async Task<Progress?> ReadProgressAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
        var rows = await dbContext.GlobalDatas.AsNoTracking().Where(x => x.Alias == FlagAlias)
            .OrderBy(x => x.DateCreated).Select(x => x.Data).ToListAsync(cancellationToken);
        var read = rows.Select(Parse).ToList();
        return read.FirstOrDefault(x => x?.CompletedOn != null) ?? read.FirstOrDefault();
    }

    private static Progress? Parse(string? data)
    {
        if (string.IsNullOrWhiteSpace(data))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<Progress>(data);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
