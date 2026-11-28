using Microsoft.EntityFrameworkCore;

namespace ZauberCMS.Core.Shared;

/// <summary>
/// The page of a tree level around an item (Roadmap D320, Umbraco's tree "siblings"): the item's position is found in
/// the level's own query, so ties of its order and each database's ordering are the page's.
/// </summary>
internal static class TreeLevelTarget
{
    /// <summary>
    /// The position of <paramref name="id"/> among <paramref name="orderedIds"/> (the level's ids in the order its pages
    /// are read), or -1 when it is not there. Only the ids are read, up to the item.
    /// </summary>
    public static async Task<int> IndexOfAsync(IQueryable<Guid> orderedIds, Guid id, CancellationToken cancellationToken)
    {
        var index = 0;
        await foreach (var each in orderedIds.AsAsyncEnumerable().WithCancellation(cancellationToken))
        {
            if (each == id)
            {
                return index;
            }

            index++;
        }

        return -1;
    }

    /// <summary>The page from <paramref name="before"/> items before the item at <paramref name="index"/> (fewer at the
    /// start of the level) to <paramref name="after"/> after it; a negative count is none.</summary>
    public static (int Skip, int Take) Around(int index, int before, int after)
    {
        var skip = Math.Max(0, index - Math.Max(0, before));
        var take = (int)Math.Min(int.MaxValue, (long)index - skip + 1 + Math.Max(0, after));
        return (skip, take);
    }
}
