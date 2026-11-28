using Microsoft.EntityFrameworkCore;

namespace ZauberCMS.Core.Shared;

/// <summary>
/// Where an item is in a tree level (Roadmap D320, Umbraco's tree "siblings"; public for a plugin's own tree query,
/// ZP-181, D411): the item's position is read from the level's own ordered query, so ties of its order and each
/// database's ordering (collation, names that are null, GUID order) are the pages' own. The content and media tree
/// levels answer <c>TargetId</c> with it, and a plugin's query answers <c>TreeLevelRequest.TargetId</c> the same way.
/// </summary>
public static class TreeLevelTarget
{
    /// <summary>
    /// The position of <paramref name="targetId"/> among <paramref name="orderedIds"/>, or -1 when it is not there.
    /// Only the ids are read, in order, up to the item: SQLite stops there, SQL Server's and PostgreSQL's readers read
    /// the rest of the result as they close.
    /// </summary>
    /// <param name="orderedIds">The level's EF Core query in the order its pages are read, with a last key that makes
    /// the order total (<c>.ThenBy(x => x.Id)</c>), and its filters, projected to the id:
    /// <c>products.OrderBy(p => p.Name).ThenBy(p => p.Id).Select(p => p.Id)</c>. Read with
    /// <c>AsAsyncEnumerable</c>, so a source EF Core does not run is refused (<see cref="InvalidOperationException"/>).</param>
    /// <param name="targetId">The item.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>How many items come before it in the level, which is the <c>Skip</c> of a page of just the item.</returns>
    public static async Task<int> IndexOfAsync(IQueryable<Guid> orderedIds, Guid targetId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(orderedIds);
        var index = 0;
        await foreach (var each in orderedIds.AsAsyncEnumerable().WithCancellation(cancellationToken))
        {
            if (each == targetId)
            {
                return index;
            }

            index++;
        }

        return -1;
    }

    /// <summary>The page from <paramref name="before"/> items before the item at <paramref name="index"/> (fewer at the
    /// start of the level) to <paramref name="after"/> after it; a negative count is none.</summary>
    internal static (int Skip, int Take) Around(int index, int before, int after)
    {
        var skip = Math.Max(0, index - Math.Max(0, before));
        var take = (int)Math.Min(int.MaxValue, (long)index - skip + 1 + Math.Max(0, after));
        return (skip, take);
    }
}
