using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Trees;

/// <summary>
/// What <see cref="TreeLevelPages"/> asks of a tree level's query (Roadmap D320, D340): the page of
/// <see cref="Take"/> items after the first <see cref="Skip"/>, or, with <see cref="TargetId"/>, where an item is.
/// </summary>
/// <param name="Skip">How many of the level's items come before the page.</param>
/// <param name="Take">How many items the page has: the query answers all of them that the level has, up to ten pages
/// (1,000) when the level is brought to an item.</param>
public readonly record struct TreeLevelRequest(int Skip, int Take)
{
    /// <summary>
    /// Where this item is in the level, in place of a page: the answer holds just the item, and its
    /// <see cref="TreeLevel{T}.Skip"/> is how many items come before it in the order the pages use, read from the
    /// level's own ordered query (Umbraco's tree "siblings" with no items before or after: <c>TargetId</c> with
    /// <c>Before = After = 0</c> on <c>ContentTreeLevelParameters</c> and <c>MediaTreeLevelParameters</c>, D320; a
    /// plugin's EF Core query with <see cref="ZauberCMS.Core.Shared.TreeLevelTarget.IndexOfAsync"/>, D411). An
    /// item that is not in the level (moved, deleted, of a type the tree leaves out) gives no items.
    /// <see cref="Skip"/> and <see cref="Take"/> are 0 and are not used.
    /// </summary>
    public Guid? TargetId { get; init; }
}

/// <summary>How a level's rows changed (<see cref="TreeLevelPages"/>), and so what the tree does next.</summary>
public enum TreeLevelChange
{
    /// <summary>Nothing was loaded: the item is in the rows already (or a load meanwhile brought it) or is not in the
    /// level, the row is no longer in the rows, or a navigation since made the item no longer the one shown.</summary>
    None,

    /// <summary>
    /// Items were added after the ones drawn ("Show more", the pages up to an item): Radzen draws them in order, so the
    /// tree only renders again.
    /// </summary>
    Added,

    /// <summary>
    /// Items were put before ones drawn ("Show previous") or the rows were replaced (a page around an item): Radzen
    /// keeps a level's items in the order it first drew them (for the arrow keys and "3 of 100"), so a level already
    /// drawn is drawn again with <c>BaseTree.RebuildAsync</c> (Roadmap D322).
    /// </summary>
    Reordered
}

/// <summary>
/// The rows of a tree level shown a page at a time (Roadmap D26), as the content and media trees have them, for a
/// plugin's own tree on <c>BaseTree</c> too (ZP-160, D340): a level's items with a "Show more" row
/// (<see cref="TreeLoadMore"/>) after them and a "Show previous" row (<see cref="TreeLoadMore.Previous"/>) before them
/// when they do not start at its first item; a row's page loaded in its place; and a level brought to an item past
/// its "Show more", so the tree can select the item it shows and scroll to it (ZA-417, D321). The tree keeps one list
/// of rows per level and draws that list (its top level as <c>Data</c>, a node's as <c>Children.Data</c> when it opens),
/// which these change in place, so a load that ends after another one on the level is drawn too; it gives a query
/// that answers a <see cref="TreeLevelRequest"/>. Docs/AdminUI.md "Tree data" has an example.
/// </summary>
public static class TreeLevelPages
{
    /// <summary>
    /// The most items a level loads to reach an item past what it shows, the pages up to the item's as "Show more"
    /// would (D321): ten pages; an item further on is shown with a page around it in place of the rows.
    /// </summary>
    internal const int MostLoadedToReach = TreeLoadMore.PageSize * 10;

    /// <summary>How many items come before the item a page around it is drawn for (the rest of the page after it).</summary>
    internal const int BeforeTarget = TreeLoadMore.PageSize / 2;

    /// <summary>A level's rows: its items with a "Show previous" row before them and a "Show more" row after them
    /// when the level has items there.</summary>
    /// <param name="level">A page of the level, as its query answered it.</param>
    /// <param name="parentId">The node whose children the level is; null for the top level.</param>
    public static List<object> Rows<T>(TreeLevel<T> level, Guid? parentId) where T : class
    {
        ArgumentNullException.ThrowIfNull(level);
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
    /// <param name="id">The item.</param>
    /// <param name="parentId">The item's parent; null for an item at the top level.</param>
    /// <param name="path">The item's ancestors, root first; it may end with the item itself.</param>
    public static IEnumerable<(Guid? ParentId, Guid Id)> LevelsTo(Guid id, Guid? parentId, IEnumerable<Guid> path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return Levels(id, parentId, path);
    }

    private static IEnumerable<(Guid? ParentId, Guid Id)> Levels(Guid id, Guid? parentId, IEnumerable<Guid> path)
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

    /// <summary>
    /// Loads the page <paramref name="row"/> stands for ("Show more" or "Show previous") in its place in
    /// <paramref name="rows"/>, with the row that continues it on the row's side.
    /// </summary>
    /// <param name="rows">The level's rows, changed in place.</param>
    /// <param name="row">The row chosen (by its button, or selected with the keyboard).</param>
    /// <param name="load">The level's query.</param>
    /// <returns><see cref="TreeLevelChange.Added"/> after "Show more", <see cref="TreeLevelChange.Reordered"/> after
    /// "Show previous", <see cref="TreeLevelChange.None"/> when the row is no longer in the rows (chosen again while it
    /// loaded). A tree that puts a new list in place of a level when it loads it again checks that
    /// <paramref name="rows"/> is still its level before drawing it.</returns>
    public static async Task<TreeLevelChange> LoadPageAsync<T>(List<object> rows, TreeLoadMore row,
        Func<TreeLevelRequest, Task<TreeLevel<T>>> load) where T : class
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(row);
        ArgumentNullException.ThrowIfNull(load);
        var start = row.Previous ? Math.Max(0, row.Skip - TreeLoadMore.PageSize) : row.Skip;
        var page = await load(new TreeLevelRequest(start, row.Previous ? row.Skip - start : TreeLoadMore.PageSize));
        return Splice(rows, row, page) ? (row.Previous ? TreeLevelChange.Reordered : TreeLevelChange.Added) : TreeLevelChange.None;
    }

    /// <summary>
    /// Brings the level to <paramref name="targetId"/> when it is not among the rows (ZA-417, D321): the pages after
    /// them up to the item's, or before them down to it, when that loads at most ten pages; else a page around the item
    /// (Umbraco's tree "siblings"; the first page for an item on it) in place of the rows, with "Show previous" and
    /// "Show more" round it. An item that is not in the level (moved, binned, of a type the tree leaves out) changes
    /// nothing, nor does one a load meanwhile brought into the rows; when a load meanwhile took the row it fills, the
    /// rows are looked at again (ZA-491). Nothing changes once <paramref name="isCurrent"/> says the item is no longer
    /// the one shown (a navigation since wins over a reveal still loading). The rows hold the item afterwards only when
    /// the query answered the whole of each page asked.
    /// </summary>
    /// <param name="rows">The level's rows, changed in place.</param>
    /// <param name="parentId">The node whose children the level is; null for the top level.</param>
    /// <param name="targetId">The item to bring the level to: the item shown, or the node in this level on the way to
    /// it (<see cref="LevelsTo"/>).</param>
    /// <param name="idOf">An item's id.</param>
    /// <param name="load">The level's query: a page, or where an item is (<see cref="TreeLevelRequest.TargetId"/>).</param>
    /// <param name="isCurrent">Whether the item is still the one the tree shows; checked after each query.</param>
    public static async Task<TreeLevelChange> RevealAsync<T>(List<object> rows, Guid? parentId, Guid targetId,
        Func<T, Guid> idOf, Func<TreeLevelRequest, Task<TreeLevel<T>>> load, Func<bool>? isCurrent = null)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(idOf);
        ArgumentNullException.ThrowIfNull(load);
        if (Holds(rows, targetId, idOf))
        {
            return TreeLevelChange.None;
        }

        // Where the item is in its level: the page of just the item says how many come before it. A load meanwhile (the
        // editor's "Show more") may have brought it into the rows: they are left as they are (ZA-491)
        var found = await load(new TreeLevelRequest(0, 0) { TargetId = targetId });
        if (!found.Items.Any(x => idOf(x) == targetId) || isCurrent?.Invoke() == false || Holds(rows, targetId, idOf))
        {
            return TreeLevelChange.None;
        }

        var index = found.Skip;
        // A load meanwhile may take the row this reveal fills (the editor's "Show more" on it): the rows are looked at
        // again, a few times, from the position read
        for (var look = 0; look < 3; look++)
        {
            var previous = rows.OfType<TreeLoadMore>().FirstOrDefault(r => r.Previous);
            var more = rows.OfType<TreeLoadMore>().FirstOrDefault(r => !r.Previous);
            TreeLoadMore? row = null;
            var request = default(TreeLevelRequest);
            if (more != null && index >= more.Skip)
            {
                // After the rows: the pages up to the item's, as "Show more" would load them
                var take = ((index - more.Skip) / TreeLoadMore.PageSize + 1) * TreeLoadMore.PageSize;
                if (take <= MostLoadedToReach)
                {
                    (row, request) = (more, new TreeLevelRequest(more.Skip, take));
                }
            }
            else if (previous != null && index < previous.Skip)
            {
                // Before them: the pages down to the item's, as "Show previous" would load them
                var count = ((previous.Skip - 1 - index) / TreeLoadMore.PageSize + 1) * TreeLoadMore.PageSize;
                if (count <= MostLoadedToReach)
                {
                    var start = Math.Max(0, previous.Skip - count);
                    (row, request) = (previous, new TreeLevelRequest(start, previous.Skip - start));
                }
            }

            if (row == null)
            {
                break;
            }

            var page = await load(request);
            if (isCurrent?.Invoke() == false || Holds(rows, targetId, idOf))
            {
                return TreeLevelChange.None;
            }

            if (Splice(rows, row, page))
            {
                return row.Previous ? TreeLevelChange.Reordered : TreeLevelChange.Added;
            }
        }

        // Too far from the rows (or they are older than the level): a page around the item in their place, from the
        // position just read (the level is not searched again); the first page for an item on it
        var around = await load(new TreeLevelRequest(index < TreeLoadMore.PageSize ? 0 : index - BeforeTarget,
            TreeLoadMore.PageSize));
        if (!around.Items.Any(x => idOf(x) == targetId) || isCurrent?.Invoke() == false || Holds(rows, targetId, idOf))
        {
            return TreeLevelChange.None;
        }

        rows.Clear();
        rows.AddRange(Rows(around, parentId));
        return TreeLevelChange.Reordered;
    }

    private static bool Holds<T>(List<object> rows, Guid targetId, Func<T, Guid> idOf) where T : class =>
        rows.OfType<T>().Any(x => idOf(x) == targetId);

    // The page in the row's place, with the row that continues it on the row's side; false when the row is no longer
    // in the rows (chosen again while it loaded, or loaded by another call meanwhile)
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
