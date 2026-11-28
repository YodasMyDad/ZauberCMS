using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Trees;

/// <summary>What a tree asks of its level's query: a page from <c>Skip</c>, or the page around an item
/// (<c>TargetId</c>, <c>Before</c>, <c>After</c>, Roadmap D320).</summary>
internal readonly record struct TreeLevelRequest(int Skip, int Take, Guid? TargetId = null, int Before = 0, int After = 0);

/// <summary>How a level's rows changed.</summary>
internal enum TreeLevelChange
{
    /// <summary>Nothing was loaded (the item is shown already, or is not in the level).</summary>
    None,

    /// <summary>Items were added after the ones drawn ("Show more"): Radzen draws them in order.</summary>
    Added,

    /// <summary>
    /// Items were put before ones drawn ("Show previous") or the rows were replaced (a page around an item): Radzen
    /// keeps its items in the order it first drew them (for the arrow keys and "3 of 100"), so a level already drawn
    /// is drawn again (<c>BaseTree.RebuildAsync</c>).
    /// </summary>
    Reordered
}

/// <summary>
/// The rows of a tree level shown a page at a time (Roadmap D26): its items, a "Show more" row after them, and a
/// "Show previous" row before them when they do not start at the level's first item; and a level brought to an item
/// past its "Show more" (ZA-417, Roadmap D320, D321), which <c>ContentTree</c> and <c>MediaTree</c> do for the item
/// they show.
/// </summary>
internal static class TreeLevelPages
{
    /// <summary>
    /// The most items a level loads to reach an item past what it shows, the pages up to the item's as "Show more"
    /// would (D321); an item further on is shown with a page around it in place of the rows.
    /// </summary>
    public const int MostLoadedToReach = TreeLoadMore.PageSize * 10;

    /// <summary>How many items come before the item a page around it is drawn for (the rest of the page after it).</summary>
    public const int BeforeTarget = TreeLoadMore.PageSize / 2;

    /// <summary>A level's rows: its items with a "Show previous" row before them and a "Show more" row after them
    /// when the level has items there.</summary>
    public static List<object> Rows<T>(TreeLevel<T> level, Guid? parentId) where T : class
    {
        var rows = new List<object>(level.Items.Count + 2);
        if (TreeLoadMore.Before(level, parentId) is { } previous)
        {
            rows.Add(previous);
        }

        rows.AddRange(level.Items);
        if (TreeLoadMore.After(level, parentId) is { } more)
        {
            rows.Add(more);
        }

        return rows;
    }

    /// <summary>
    /// The levels from the top down to an item, each with the node on the way to it: its ancestors (its
    /// <paramref name="path"/>, root first, as <c>Content.Path</c> and <c>Media.Path</c> hold them) and then the item
    /// in its parent's level. A tree brings each level it has loaded to its node, so an ancestor past its own
    /// level's "Show more" is drawn and opened too (ZA-417).
    /// </summary>
    public static IEnumerable<(Guid? ParentId, Guid Id)> LevelsTo(Guid id, Guid? parentId, IEnumerable<Guid> path)
    {
        Guid? parent = null;
        foreach (var ancestor in path)
        {
            if (ancestor == id)
            {
                break;
            }

            yield return (parent, ancestor);
            parent = ancestor;
        }

        yield return (parentId, id);
    }

    /// <summary>Loads the page <paramref name="row"/> stands for ("Show more" or "Show previous") in its place.</summary>
    public static async Task<TreeLevelChange> LoadPageAsync<T>(List<object> rows, TreeLoadMore row,
        Func<TreeLevelRequest, Task<TreeLevel<T>>> load) where T : class
    {
        var start = row.Previous ? Math.Max(0, row.Skip - TreeLoadMore.PageSize) : row.Skip;
        var page = await load(new TreeLevelRequest(start, row.Previous ? row.Skip - start : TreeLoadMore.PageSize));
        return Splice(rows, row, page) ? (row.Previous ? TreeLevelChange.Reordered : TreeLevelChange.Added) : TreeLevelChange.None;
    }

    /// <summary>
    /// Brings the level to <paramref name="targetId"/> when it is not among the rows (ZA-417): the pages after them up
    /// to the item's, or before them down to it, when that loads at most <see cref="MostLoadedToReach"/> items; else
    /// a page around the item (Umbraco's tree "siblings"; the first page for an item on it) in place of the rows, with
    /// "Show previous" and "Show more" round it. An item that is not in the level (moved, binned, of a type the tree
    /// leaves out) changes nothing, and nothing changes once <paramref name="isCurrent"/> says the item is no longer
    /// the one shown (a navigation since wins over a reveal still loading).
    /// </summary>
    public static async Task<TreeLevelChange> RevealAsync<T>(List<object> rows, Guid? parentId, Guid targetId,
        Func<T, Guid> idOf, Func<TreeLevelRequest, Task<TreeLevel<T>>> load, Func<bool>? isCurrent = null)
        where T : class
    {
        if (rows.OfType<T>().Any(x => idOf(x) == targetId))
        {
            return TreeLevelChange.None;
        }

        // Where the item is in its level: the page of just the item says how many come before it
        var found = await load(new TreeLevelRequest(0, 0, targetId));
        if (!found.Items.Any(x => idOf(x) == targetId) || isCurrent?.Invoke() == false)
        {
            return TreeLevelChange.None;
        }

        var index = found.Skip;
        var previous = rows.OfType<TreeLoadMore>().FirstOrDefault(r => r.Previous);
        var more = rows.OfType<TreeLoadMore>().FirstOrDefault(r => !r.Previous);
        if (more != null && index >= more.Skip)
        {
            // After the rows: the pages up to the item's, as "Show more" would load them
            var take = ((index - more.Skip) / TreeLoadMore.PageSize + 1) * TreeLoadMore.PageSize;
            if (take <= MostLoadedToReach)
            {
                var page = await load(new TreeLevelRequest(more.Skip, take));
                return isCurrent?.Invoke() != false && Splice(rows, more, page)
                    ? TreeLevelChange.Added
                    : TreeLevelChange.None;
            }
        }
        else if (previous != null && index < previous.Skip)
        {
            // Before them: the pages down to the item's, as "Show previous" would load them
            var count = ((previous.Skip - 1 - index) / TreeLoadMore.PageSize + 1) * TreeLoadMore.PageSize;
            if (count <= MostLoadedToReach)
            {
                var start = Math.Max(0, previous.Skip - count);
                var page = await load(new TreeLevelRequest(start, previous.Skip - start));
                return isCurrent?.Invoke() != false && Splice(rows, previous, page)
                    ? TreeLevelChange.Reordered
                    : TreeLevelChange.None;
            }
        }

        // Too far from the rows (or they are older than the level): a page around the item in their place, from the
        // position just read (the level is not searched again); the first page for an item on it
        var around = await load(new TreeLevelRequest(index < TreeLoadMore.PageSize ? 0 : index - BeforeTarget,
            TreeLoadMore.PageSize));
        if (!around.Items.Any(x => idOf(x) == targetId) || isCurrent?.Invoke() == false)
        {
            return TreeLevelChange.None;
        }

        rows.Clear();
        rows.AddRange(Rows(around, parentId));
        return TreeLevelChange.Reordered;
    }

    // The page in the row's place, with the row that continues it on the row's side; false when the row is gone
    // (chosen again while it loaded, or the level was reloaded meanwhile)
    private static bool Splice<T>(List<object> rows, TreeLoadMore row, TreeLevel<T> page) where T : class
    {
        var at = rows.IndexOf(row);
        if (at < 0)
        {
            return false;
        }

        var replacement = new List<object>(page.Items.Count + 1);
        if (row.Previous && TreeLoadMore.Before(page, row.ParentId) is { } previous)
        {
            replacement.Add(previous);
        }

        replacement.AddRange(page.Items);
        if (!row.Previous && TreeLoadMore.After(page, row.ParentId) is { } more)
        {
            replacement.Add(more);
        }

        rows.RemoveAt(at);
        rows.InsertRange(at, replacement);
        return true;
    }
}
