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
/// by its alias only) gets the id of the property with that alias on its item's type, so a later rename or removal of
/// the property (RB.2, RB.5, which go by id) reaches it. A page saved since already did this for its own values.
/// <list type="bullet">
/// <item>Run by the daily clean-up (<c>DailyJob</c>, on the one server of a web farm that runs it, D61), never in the
/// start, as <see cref="Media.MediaSizeCheck"/> is (D290).</item>
/// <item>Once per site: the <c>GlobalData</c> row <see cref="FlagAlias"/> records that it ran and what it did, saved
/// with the values in one <c>SaveChangesAndLog</c>; a failed save leaves no row, so the next run tries again.
/// Deleting the row runs it again.</item>
/// <item>A value whose alias the type does not have is left as it is.</item>
/// </list>
/// </summary>
internal sealed class PropertyValueIdCheck(IServiceScopeFactory scopeFactory, ILogger<PropertyValueIdCheck> logger)
{
    /// <summary>The <c>GlobalData.Alias</c> of the row that records the step ran.</summary>
    internal const string FlagAlias = "ZauberPropertyValueIdsFilled";

    /// <summary>What the <see cref="FlagAlias"/> row holds, as JSON.</summary>
    internal sealed record Outcome(DateTime CompletedOn, int Filled, int Left);

    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        using var scope = scopeFactory.CreateScope();
        var services = scope.ServiceProvider;
        var dbContext = services.GetRequiredService<IZauberDbContext>();
        if (await dbContext.GlobalDatas.AsNoTracking().AnyAsync(x => x.Alias == FlagAlias, cancellationToken))
        {
            return;
        }

        var rows = await (from value in dbContext.ContentPropertyValues.AsTracking()
                join content in dbContext.Contents on value.ContentId equals content.Id
                where value.ContentTypePropertyId == Guid.Empty
                select new { Value = value, content.ContentTypeId })
            .ToListAsync(cancellationToken);

        var filled = 0;
        foreach (var byType in rows.GroupBy(r => r.ContentTypeId))
        {
            var ids = (await ContentTypeCompositions.LoadPropertiesAsync(dbContext, byType.Key, cancellationToken))
                .Where(p => !string.IsNullOrWhiteSpace(p.Alias))
                .GroupBy(p => p.Alias!, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First().Id, StringComparer.OrdinalIgnoreCase);
            foreach (var row in byType)
            {
                if (row.Value.Alias.Length > 0 && ids.TryGetValue(row.Value.Alias, out var id))
                {
                    row.Value.ContentTypePropertyId = id;
                    filled++;
                }
            }
        }

        var flag = new GlobalData
        {
            Alias = FlagAlias,
            Data = JsonSerializer.Serialize(new Outcome(DateTime.UtcNow, filled, rows.Count - filled))
        };
        dbContext.GlobalDatas.Add(flag);
        var saved = await dbContext.SaveChangesAndLog(flag, new HandlerResult<GlobalData>(),
            services.GetRequiredService<ICacheService>(), services.GetRequiredService<ExtensionManager>(),
            cancellationToken);
        if (!saved.Success)
        {
            logger.LogWarning("Values with no property id were not given one; the next daily run tries again: {Messages}",
                string.Join("; ", saved.Messages.Select(m => m.Message)));
            return;
        }

        services.GetRequiredService<ICacheService>().ClearCachedItemsWithPrefix(nameof(Models.Content));
        if (filled > 0)
        {
            logger.LogInformation("Gave {Filled} stored value(s) with no property id the id of their property ({Left} left)",
                filled, rows.Count - filled);
        }
    }
}
