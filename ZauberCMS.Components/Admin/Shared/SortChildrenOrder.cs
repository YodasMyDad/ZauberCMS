using ZauberCMS.Core.Shared.Interfaces;

namespace ZauberCMS.Components.Admin.Shared;

/// <summary>
/// The order the Sort panel (<see cref="SortChilden{T}"/>) shows and saves (ZA-546, Roadmap D440): the items by sort
/// order (a tie in the order given: the menus give them in the tree's order), moved by a drag, by Up or by Down. A move
/// writes only the sort orders it has to, as the content type page's moves do and Umbraco's sorter does
/// (<see cref="MergedSortOrder{T}"/>, D350): the item its previous neighbour's + 1 (0 when it is first), then each
/// after it that ties with it or falls below it one more, until a gap. A move that puts the items back in the order
/// they were given gives them their sort orders back, so it is no change. The items themselves are written only by
/// <see cref="Apply"/>, on Save, which also numbers rows that still share a sort order: a Cancel leaves them as given.
/// </summary>
internal sealed class SortChildrenOrder<T> where T : IBaseItem
{
    private readonly List<Row> _rows;
    private readonly MergedSortOrder<Row> _sorter;

    public SortChildrenOrder(IEnumerable<T> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        _rows = items.Select((item, place) => new Row(item, place)).ToList();
        _sorter = new MergedSortOrder<Row>(r => r.SortOrder, (r, value) => r.SortOrder = value, _ => true,
            new Memory());
        // By sort order, whatever order they came in: a move reads the rows in this order
        Shown = ShownRows().Select(r => r.Item).ToList();
        _initial = Shown.Select(x => x.Id).ToList();
    }

    // The order first shown, to tell a change of order
    private readonly List<Guid> _initial;

    /// <summary>The items in the order shown.</summary>
    public IReadOnlyList<T> Shown { get; private set; }

    /// <summary>True when a move has changed a sort order, or the order shown is not the one first shown.</summary>
    public bool HasChanges =>
        _rows.Any(r => r.SortOrder != r.Item.SortOrder) || !Shown.Select(x => x.Id).SequenceEqual(_initial);

    /// <summary>The place of <paramref name="item"/> in the order shown; -1 when it is not there.</summary>
    public int IndexOf(T item)
    {
        for (var i = 0; i < Shown.Count; i++)
        {
            if (ReferenceEquals(Shown[i], item))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// Moves <paramref name="item"/> one place up (<paramref name="step"/> -1) or down (+1). False when nothing moved:
    /// it is first or last already, or not in the list.
    /// </summary>
    public bool Move(T item, int step)
    {
        var from = IndexOf(item);
        var to = from + step;
        return from >= 0 && to >= 0 && to < Shown.Count && MoveTo(from, to);
    }

    /// <summary>
    /// Moves the item at place <paramref name="from"/> of the order shown to place <paramref name="to"/> (a drag); a
    /// place outside the list is its first or last. False when nothing moved.
    /// </summary>
    public bool MoveTo(int from, int to)
    {
        if (from < 0 || from >= Shown.Count)
        {
            return false;
        }

        // The group in the list's order (a tie is shown in it), as the content type page gives its tab's properties
        if (!_sorter.MoveTo(_rows, _rows.ToList(), ShownRows()[from], to))
        {
            return false;
        }

        Shown = _sorter.Order(_rows).Select(r => r.Item).ToList();
        return true;
    }

    /// <summary>
    /// Puts every row in the order of <paramref name="key"/> (<paramref name="descending"/> for the other way), rows with
    /// the same key in the order shown, as Umbraco's Sort dialog sorts by a column (ZP-281, Roadmap D464). The sort
    /// orders the items were given are handed out again, low to high, in the new order (each one above the one before),
    /// so a row that keeps its place keeps its number; the order first shown gives every row back its own, so it is no
    /// change. Nothing is written to the items until <see cref="Apply"/>. False when the order is already that.
    /// </summary>
    public bool SortBy<TKey>(Func<T, TKey> key, IComparer<TKey> comparer, bool descending)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(comparer);

        // OrderBy is stable: a tie keeps the order shown
        var wanted = (descending ? Shown.OrderByDescending(key, comparer) : Shown.OrderBy(key, comparer)).ToList();
        if (wanted.Cast<object>().SequenceEqual(Shown.Cast<object>(), ReferenceEqualityComparer.Instance))
        {
            return false;
        }

        var rowOf = _rows.ToDictionary(r => (object)r.Item, ReferenceEqualityComparer.Instance);
        if (wanted.Select(x => x.Id).SequenceEqual(_initial))
        {
            foreach (var row in _rows)
            {
                row.SortOrder = row.Item.SortOrder;
                row.Moved = false;
            }
        }
        else
        {
            var numbers = _rows.Select(r => r.Item.SortOrder).Order().ToList();
            for (var i = 0; i < wanted.Count; i++)
            {
                var row = rowOf[wanted[i]];
                row.SortOrder = i == 0 ? numbers[0] : Math.Max(numbers[i], rowOf[wanted[i - 1]].SortOrder + 1);
                row.Moved = row.SortOrder != row.Item.SortOrder;
            }
        }

        Shown = _sorter.Order(_rows).Select(r => r.Item).ToList();
        return true;
    }

    /// <summary>
    /// Writes the new sort orders to the items, and returns the items whose sort order changed, in the order shown:
    /// the ones to save. Rows that still share a sort order (pages never sorted, a copy beside its original) are given
    /// the order shown first, each the one before's + 1 until a gap: what is stored is the sort order alone, and every
    /// list breaks a tie its own way (the tree by date created), so a tie left would show another order than this one.
    /// </summary>
    public List<T> Apply()
    {
        var rows = ShownRows();
        for (var i = 1; i < rows.Count; i++)
        {
            if (rows[i].SortOrder <= rows[i - 1].SortOrder)
            {
                rows[i].SortOrder = rows[i - 1].SortOrder + 1;
            }
        }

        var changed = new List<T>();
        foreach (var row in rows)
        {
            if (row.Item.SortOrder != row.SortOrder)
            {
                row.Item.SortOrder = row.SortOrder;
                changed.Add(row.Item);
            }
        }

        return changed;
    }

    private List<Row> ShownRows() => _sorter.Order(_rows);

    private sealed class Row(T item, int place)
    {
        public T Item { get; } = item;

        /// <summary>The sort order the panel gives the item; the item's own until Save.</summary>
        public int SortOrder { get; set; } = item.SortOrder;

        /// <summary>The item's place in the list as given.</summary>
        public int Place { get; } = place;

        /// <summary>A move has written this row's sort order.</summary>
        public bool Moved { get; set; }
    }

    // A move undone gives back the sort order the item was given with; nothing here is set by hand (D350)
    private sealed class Memory : ISortOrderMemory<Row>
    {
        public int? BeforeMoves(Row row) => row.Moved ? row.Item.SortOrder : null;

        public int? LoadedIfMoved(Row row) => BeforeMoves(row);

        public int? PlaceOf(Row row) => row.Place;

        public void Moving(Row row, int from, int to) => row.Moved = true;
    }
}
