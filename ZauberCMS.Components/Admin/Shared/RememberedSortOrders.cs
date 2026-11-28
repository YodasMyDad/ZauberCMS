using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Admin.Shared;

/// <summary>
/// The sort orders, and the places in their lists, of a content type's own properties and tabs as its page loaded or
/// last saved them (when its "Discard changes?" remembers what it edits, D260), and the rows the moves have written
/// since with the number each had before them. A move that puts a tab's properties, or the tabs, back in the order
/// they had before the moves gives those numbers back, and one that puts them back in the order they were loaded in
/// the loaded ones, so a move undone is no change (ZP-170, Roadmap D350): the moves write only the numbers they have
/// to, which alone leaves a row a move passed one higher. A number set by hand (Reorder's sort order box, the design
/// view's on a composition's page, Edit Tab) is the row's own: a move undone gives it back, and never takes one away
/// from a row no move wrote. Tabs are known by their id, as Edit Tab puts its panel's copy in the tab's place.
/// </summary>
internal sealed class RememberedSortOrders : ISortOrderMemory<PropertyType>, ISortOrderMemory<Tab>
{
    private readonly Dictionary<PropertyType, (string? Tab, int SortOrder, int Place)> _properties = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<Guid, (int SortOrder, int Place)> _tabs = [];
    private readonly Dictionary<PropertyType, (string? Tab, int Before, int Written)> _movedProperties = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<Guid, (int Before, int Written)> _movedTabs = [];

    /// <summary>
    /// Remembers <paramref name="contentType"/>'s own tabs and its own among <paramref name="properties"/> (the page's
    /// list, the compositions' too), forgetting the ones before: the page loaded or saved the type.
    /// </summary>
    public void Remember(ContentType contentType, IReadOnlyList<PropertyType> properties)
    {
        ArgumentNullException.ThrowIfNull(contentType);
        ArgumentNullException.ThrowIfNull(properties);

        _properties.Clear();
        _tabs.Clear();
        _movedProperties.Clear();
        _movedTabs.Clear();
        for (var i = 0; i < properties.Count; i++)
        {
            if (TabPropertyOrder.IsOwnProperty(contentType, properties[i]))
            {
                _properties.TryAdd(properties[i], (properties[i].TabAlias, properties[i].SortOrder, i));
            }
        }

        for (var i = 0; i < contentType.Tabs.Count; i++)
        {
            _tabs.TryAdd(contentType.Tabs[i].Id, (contentType.Tabs[i].SortOrder, i));
        }
    }

    /// <inheritdoc/>
    public int? BeforeMoves(PropertyType row) => MovedOnTab(row) is { } moved ? moved.Before : null;

    /// <inheritdoc/>
    public int? LoadedIfMoved(PropertyType row) =>
        MovedOnTab(row) is not null && _properties.TryGetValue(row, out var loaded) &&
        string.Equals(loaded.Tab, row.TabAlias, StringComparison.Ordinal)
            ? loaded.SortOrder
            : null;

    /// <inheritdoc/>
    public int? PlaceOf(PropertyType row) => _properties.TryGetValue(row, out var loaded) ? loaded.Place : null;

    /// <inheritdoc/>
    public void Moving(PropertyType row, int from, int to)
    {
        // The number before the moves: the one it has, unless the last move wrote it (a number set by hand, or a
        // move to another tab, since then starts again from the one it has)
        var before = MovedOnTab(row) is { } moved && moved.Written == from ? moved.Before : from;
        _movedProperties[row] = (row.TabAlias, before, to);
    }

    /// <inheritdoc/>
    public int? BeforeMoves(Tab row) =>
        _movedTabs.TryGetValue(row.Id, out var moved) && moved.Written == row.SortOrder ? moved.Before : null;

    /// <inheritdoc/>
    public int? LoadedIfMoved(Tab row) =>
        BeforeMoves(row) is not null && _tabs.TryGetValue(row.Id, out var loaded) ? loaded.SortOrder : null;

    /// <inheritdoc/>
    public int? PlaceOf(Tab row) => _tabs.TryGetValue(row.Id, out var loaded) ? loaded.Place : null;

    /// <inheritdoc/>
    public void Moving(Tab row, int from, int to)
    {
        var before = _movedTabs.TryGetValue(row.Id, out var moved) && moved.Written == from ? moved.Before : from;
        _movedTabs[row.Id] = (before, to);
    }

    // A move wrote the row's number last, on the tab it is on now: not set by hand or moved to another tab since
    private (string? Tab, int Before, int Written)? MovedOnTab(PropertyType row) =>
        _movedProperties.TryGetValue(row, out var moved) && moved.Written == row.SortOrder &&
        string.Equals(moved.Tab, row.TabAlias, StringComparison.Ordinal)
            ? moved
            : null;
}
