namespace ZauberCMS.Components.Admin.Shared;

/// <summary>
/// What a move undone gives back to the rows of a group <see cref="MergedSortOrder{T}"/> moves (ZP-170, Roadmap D350).
/// It is told of every sort order a move writes, so it knows which rows the moves wrote and the number each had before
/// them (a number set by hand since the last move, in any box, counts as the row's own).
/// </summary>
internal interface ISortOrderMemory<in T>
{
    /// <summary>
    /// The sort order <paramref name="row"/> had before the moves that wrote it; null when no move has written it, or
    /// it was set by hand since.
    /// </summary>
    int? BeforeMoves(T row);

    /// <summary>
    /// The sort order <paramref name="row"/> was loaded or last saved with, when a move has written it since (and it was
    /// not set by hand after); null otherwise.
    /// </summary>
    int? LoadedIfMoved(T row);

    /// <summary>The place <paramref name="row"/> had in its list when remembered; null for one added since.</summary>
    int? PlaceOf(T row);

    /// <summary>A move writes <paramref name="to"/> as the sort order of <paramref name="row"/>, which has <paramref name="from"/>.</summary>
    void Moving(T row, int from, int to);
}
