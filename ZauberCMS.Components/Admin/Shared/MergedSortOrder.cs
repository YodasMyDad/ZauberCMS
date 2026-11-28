namespace ZauberCMS.Components.Admin.Shared;

/// <summary>
/// The order of a group a content type shares with its compositions, and moves in it that write only the type's own
/// sort orders (Roadmap D300, D330): a tab's properties (<see cref="TabPropertyOrder"/>), and the type's tabs. Shown by
/// sort order; at an equal one the type's own first, then the compositions', each in the order of the group's list
/// (the type's own, then each composition's in the order the type lists its compositions). A composition's sort
/// orders are the composition's and are never written from the type. A move writes only the sort orders it has to,
/// as Umbraco's sorter does, and a move undone gives back what <c>memory</c> remembered (ZP-170, Roadmap D350).
/// </summary>
internal sealed class MergedSortOrder<T>(Func<T, int> sortOrder, Action<T, int> setSortOrder, Func<T, bool> isOwn,
    ISortOrderMemory<T>? memory = null)
    where T : class
{
    /// <summary>The <paramref name="group"/> (in its list's order) in the order shown.</summary>
    public List<T> Order(IEnumerable<T> group)
    {
        ArgumentNullException.ThrowIfNull(group);

        return Order(group, sortOrder);
    }

    /// <summary>
    /// Moves the type's own <paramref name="item"/> to place <paramref name="to"/> of the <paramref name="group"/> as
    /// shown (a place outside it is the first or the last), writing only the sort orders it has to: the item its
    /// previous neighbour's + 1 (0 when first), and each of the type's own after it that then ties with it or falls
    /// below it one more, until a gap (ZP-170, D350). A place between two of the compositions' that share a sort order
    /// cannot be had: the item goes on past both, in the direction of the move. Where the type's own come to share a
    /// sort order (no number is left below a composition's), their places in <paramref name="list"/> (the list they are
    /// in) are put in the order wanted. A move that puts the group back in the order it had before the moves gives the
    /// rows the moves wrote their sort orders, and the type's own their places in the list, back. False when nothing
    /// moved: the item is already there, or is a composition's.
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
        List<T> wanted;
        while (true)
        {
            wanted = [.. order];
            wanted.RemoveAt(from);
            wanted.Insert(to, item);
            if (FitsAt(wanted, to))
            {
                break;
            }

            to += step;
            if (to < 0 || to >= order.Count)
            {
                return false;
            }
        }

        if (!Undo(list, group, wanted))
        {
            Number(wanted, to);
            KeepTies(list, wanted);
        }

        return true;
    }

    private List<T> Order(IEnumerable<T> group, Func<T, int> number) =>
        group
            .Select((item, index) => (Item: item, Index: index))
            .OrderBy(x => number(x.Item))
            .ThenBy(x => isOwn(x.Item) ? 0 : 1)
            .ThenBy(x => x.Index)
            .Select(x => x.Item)
            .ToList();

    // An own item can be between two of the composition's only when there is a sort order above the first and not
    // above the second (an equal one puts it first): never between two that share one
    private bool FitsAt(List<T> order, int index)
    {
        var before = order.Take(index).LastOrDefault(x => !isOwn(x));
        var after = order.Skip(index + 1).FirstOrDefault(x => !isOwn(x));
        return before is null || after is null || sortOrder(before) < sortOrder(after);
    }

    // Umbraco's sorter (content-type-design-editor.element.ts): the moved item its previous neighbour's sort order + 1
    // (0 when it is first), then "adjust everyone right after, until there is a gap": each after it whose sort order
    // ties with the one before it or falls below it gets that one's + 1. A composition's is never written, so none of
    // the type's own passes the composition's next after it: they share its number at most (an equal one sorts first)
    // and the list orders them (KeepTies). Gaps elsewhere, a composition's own page's too, are kept
    private void Number(List<T> order, int index)
    {
        var limit = order.Skip(index + 1).FirstOrDefault(x => !isOwn(x)) is { } next ? sortOrder(next) : (int?)null;
        Write(order[index], index == 0 ? 0 : sortOrder(order[index - 1]) + 1, limit);
        for (var i = index + 1; i < order.Count && isOwn(order[i]); i++)
        {
            var previous = sortOrder(order[i - 1]);
            if (sortOrder(order[i]) > previous)
            {
                break;
            }

            Write(order[i], previous + 1, limit);
        }
    }

    private void Write(T item, int number, int? limit)
    {
        var value = limit is { } most ? Math.Min(number, most) : number;
        if (sortOrder(item) != value)
        {
            memory?.Moving(item, sortOrder(item), value);
            setSortOrder(item, value);
        }
    }

    // The type's own that share a sort order are shown in the order of their list: those that do now take their own
    // places in it in the order wanted, so nothing else in the list moves
    private void KeepTies(List<T> list, List<T> wanted)
    {
        foreach (var tie in wanted.Where(isOwn).GroupBy(sortOrder).Where(g => g.Skip(1).Any()))
        {
            Arrange(list, tie.ToList());
        }
    }

    // A move that puts the group back in the order it had before the moves gives the rows the moves wrote the numbers
    // they had then (as loaded or saved, or set by hand), and one that puts it back in the order it was loaded in gives
    // them the loaded ones (a number set by hand that moved its row is undone with it); a row no move wrote keeps its
    // number. So a move undone is no change to the page's "Discard changes?" (D260): Umbraco's numbering alone leaves
    // a row it passed one higher. With them the type's own take back their remembered order in the list (the places of
    // those that shared a number, KeepTies), when every one has a place and that gives the order too
    private bool Undo(List<T> list, IReadOnlyList<T> group, List<T> wanted)
    {
        if (memory is null)
        {
            return false;
        }

        var own = group.Where(isOwn).ToList();
        var places = own.Select(memory.PlaceOf).ToList();
        List<T>? remembered = null;
        if (places.All(p => p.HasValue))
        {
            // The group's list with its own in their remembered order, in the places they have in it now
            var inOrder = own.Select((x, i) => (Item: x, Place: places[i]!.Value)).OrderBy(x => x.Place)
                .Select(x => x.Item).ToList();
            var next = 0;
            remembered = group.Select(x => isOwn(x) ? inOrder[next++] : x).ToList();
        }

        foreach (var before in new Func<T, int?>[] { memory.BeforeMoves, memory.LoadedIfMoved })
        {
            var numbers = new Dictionary<T, int>(ReferenceEqualityComparer.Instance);
            foreach (var x in group)
            {
                numbers[x] = (isOwn(x) ? before(x) : null) ?? sortOrder(x);
            }

            var inPlace = remembered is not null &&
                          Order(remembered, x => numbers[x]).SequenceEqual(wanted, ReferenceEqualityComparer.Instance);
            if (!inPlace && !Order(group, x => numbers[x]).SequenceEqual(wanted, ReferenceEqualityComparer.Instance))
            {
                continue;
            }

            foreach (var x in own)
            {
                Write(x, numbers[x], null);
            }

            if (inPlace)
            {
                Arrange(list, remembered!.Where(isOwn).ToList());
            }

            return true;
        }

        return false;
    }

    // The items take the places they have in the list, in the order given; nothing else in it moves
    private static void Arrange(List<T> list, List<T> items)
    {
        var places = items.Select(x => list.FindIndex(y => ReferenceEquals(x, y))).Where(i => i >= 0).Order().ToList();
        if (places.Count != items.Count)
        {
            return;
        }

        for (var i = 0; i < places.Count; i++)
        {
            list[places[i]] = items[i];
        }
    }
}
