namespace ZauberCMS.Components.Admin.Shared;

/// <summary>
/// The order of a group a content type shares with its compositions, and moves in it that write only the type's own
/// sort orders (Roadmap D300, D330): a tab's properties (<see cref="TabPropertyOrder"/>), and the type's tabs. Shown by
/// sort order; at an equal one the type's own first, then the compositions', each in the order of the group's list
/// (the type's own, then each composition's in the order the type lists its compositions). A composition's sort
/// orders are the composition's and are never written from the type.
/// </summary>
internal sealed class MergedSortOrder<T>(Func<T, int> sortOrder, Action<T, int> setSortOrder, Func<T, bool> isOwn)
    where T : class
{
    /// <summary>The <paramref name="group"/> (in its list's order) in the order shown.</summary>
    public List<T> Order(IEnumerable<T> group)
    {
        ArgumentNullException.ThrowIfNull(group);

        return group
            .Select((item, index) => (Item: item, Index: index))
            .OrderBy(x => sortOrder(x.Item))
            .ThenBy(x => isOwn(x.Item) ? 0 : 1)
            .ThenBy(x => x.Index)
            .Select(x => x.Item)
            .ToList();
    }

    /// <summary>
    /// Moves the type's own <paramref name="item"/> to place <paramref name="to"/> of the <paramref name="group"/> as
    /// shown (a place outside it is the first or the last), by giving the type's own items in the group new sort
    /// orders, and new places in <paramref name="list"/> (the list they are in) where two share one. A place between
    /// two of the compositions' that share a sort order cannot be had: the item goes on past both, in the direction of
    /// the move. False when nothing moved: the item is already there, or is a composition's.
    /// </summary>
    public bool MoveTo(List<T> list, IReadOnlyList<T> group, T item, int to)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(item);

        if (!isOwn(item))
        {
            return false;
        }

        var order = Order(group);
        var from = order.FindIndex(x => ReferenceEquals(x, item));
        if (from < 0)
        {
            return false;
        }

        to = Math.Clamp(to, 0, order.Count - 1);
        if (to == from)
        {
            return false;
        }

        var step = to > from ? 1 : -1;
        List<T> moved;
        while (true)
        {
            moved = [.. order];
            moved.RemoveAt(from);
            moved.Insert(to, item);
            if (FitsAt(moved, to))
            {
                break;
            }

            to += step;
            if (to < 0 || to >= order.Count)
            {
                return false;
            }
        }

        Apply(list, moved);
        return true;
    }

    /// <summary>
    /// Gives the type's own items of the <paramref name="group"/> sort orders that keep the order shown: 1, 2, 3… in a
    /// group of the type's own, and between the composition's neighbours in one shared with a composition.
    /// </summary>
    public void Renumber(List<T> list, IReadOnlyList<T> group)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(group);

        Apply(list, Order(group));
    }

    // An own item can be between two of the composition's only when there is a sort order above the first and not
    // above the second (an equal one puts it first): never between two that share one
    private bool FitsAt(List<T> order, int index)
    {
        var before = order.Take(index).LastOrDefault(x => !isOwn(x));
        var after = order.Skip(index + 1).FirstOrDefault(x => !isOwn(x));
        return before is null || after is null || sortOrder(before) < sortOrder(after);
    }

    // Sort orders for the type's own items that give the order wanted, the composition's left as they are. A run of
    // own items whose numbers already rise between its neighbours keeps them: a composition's own page that only
    // opened, or deleted a property, leaves the gaps the types' own properties sit in (ZA-455). Any other run between
    // the composition's sort orders a and b gets a+1, a+2… up to b (a tie with b comes first); before the first
    // composition item 1, 2… up to its sort order; after the last a+1, a+2…; in a group of the type's own 1, 2, 3….
    // Where the run has more items than numbers, the last ones share b, and the type's own list holds them in the
    // order wanted (an equal sort order is decided by it)
    private void Apply(List<T> list, List<T> order)
    {
        var run = new List<T>();
        int? previous = null;
        foreach (var item in order)
        {
            if (isOwn(item))
            {
                run.Add(item);
                continue;
            }

            Number(run, previous, sortOrder(item));
            run.Clear();
            previous = sortOrder(item);
        }

        Number(run, previous, null);

        // The type's own in this group take the places they have in the list, in the order wanted
        var own = order.Where(isOwn).ToList();
        var places = list
            .Select((item, index) => (Item: item, Index: index))
            .Where(x => own.Any(o => ReferenceEquals(o, x.Item)))
            .Select(x => x.Index)
            .ToList();
        for (var i = 0; i < places.Count && i < own.Count; i++)
        {
            list[places[i]] = own[i];
        }
    }

    private void Number(List<T> run, int? after, int? before)
    {
        if (Rises(run, after, before))
        {
            return;
        }

        for (var i = 0; i < run.Count; i++)
        {
            var number = (after ?? 0) + i + 1;
            setSortOrder(run[i], before is { } limit ? Math.Min(number, limit) : number);
        }
    }

    // Each above the one before it (and above the composition's before the run), none above the composition's after it
    private bool Rises(List<T> run, int? after, int? before)
    {
        for (var i = 0; i < run.Count; i++)
        {
            var floor = i == 0 ? after : sortOrder(run[i - 1]);
            var value = sortOrder(run[i]);
            if ((floor is { } low && value <= low) || (before is { } high && value > high))
            {
                return false;
            }
        }

        return true;
    }
}
