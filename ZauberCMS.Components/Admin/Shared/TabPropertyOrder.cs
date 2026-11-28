using Microsoft.Extensions.Localization;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Admin.Shared;

/// <summary>
/// The order of the properties on one tab of a content type, as the content type page and the content page show it
/// (ZA-429, Roadmap D300). A tab of the same name in the type and in one of its compositions is one tab (D275): its
/// properties are ordered together, as Umbraco orders a merged group's local and inherited properties. The type's own
/// sort orders place its properties between the composition's, whose sort orders are the composition's and are never
/// written from the type.
/// </summary>
internal static class TabPropertyOrder
{
    /// <summary>
    /// The properties of <paramref name="properties"/> on the tab <paramref name="tabAlias"/>, in the order shown: by
    /// sort order; at an equal sort order the type's own first (<paramref name="isOwn"/>), then the compositions';
    /// within each, in the order of <paramref name="properties"/> (the type's own list, then each composition's in
    /// the order the type lists its compositions).
    /// </summary>
    public static List<PropertyType> Order(IReadOnlyList<PropertyType> properties, string? tabAlias,
        Func<PropertyType, bool> isOwn)
    {
        ArgumentNullException.ThrowIfNull(properties);
        ArgumentNullException.ThrowIfNull(isOwn);

        return properties
            .Select((property, index) => (Property: property, Index: index))
            .Where(x => string.Equals(x.Property.TabAlias, tabAlias, StringComparison.Ordinal))
            .OrderBy(x => x.Property.SortOrder)
            .ThenBy(x => isOwn(x.Property) ? 0 : 1)
            .ThenBy(x => x.Index)
            .Select(x => x.Property)
            .ToList();
    }

    /// <summary>
    /// Moves one of the type's own properties a place up or down among all the properties on its tab, the
    /// compositions' too, by giving the type's own properties on the tab new sort orders (and their order in
    /// <paramref name="properties"/> where two have the same). A move past a composition's property that shares its
    /// sort order with the next one goes past both, as nothing can be put between them. False when nothing moved: the
    /// property is first (Up) or last (Down), or a composition's.
    /// </summary>
    public static bool Move(List<PropertyType> properties, PropertyType property, bool down, Func<PropertyType, bool> isOwn)
    {
        ArgumentNullException.ThrowIfNull(properties);
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(isOwn);

        if (!isOwn(property))
        {
            return false;
        }

        var order = Order(properties, property.TabAlias, isOwn);
        var from = order.FindIndex(p => ReferenceEquals(p, property));
        if (from < 0)
        {
            return false;
        }

        var step = down ? 1 : -1;
        var to = from;
        List<PropertyType> moved;
        do
        {
            to += step;
            if (to < 0 || to >= order.Count)
            {
                return false;
            }

            moved = [.. order];
            moved.RemoveAt(from);
            moved.Insert(to, property);
        }
        while (!FitsAt(moved, to, isOwn));

        Apply(properties, moved, isOwn);
        return true;
    }

    /// <summary>
    /// Gives the type's own properties on the tab <paramref name="tabAlias"/> sort orders that keep the order shown:
    /// 1, 2, 3… on a tab of the type's own, and between the composition's neighbours on a tab shared with one. The
    /// content type page does it when it opens a type and after a delete.
    /// </summary>
    public static void Renumber(List<PropertyType> properties, string? tabAlias, Func<PropertyType, bool> isOwn)
    {
        ArgumentNullException.ThrowIfNull(properties);
        ArgumentNullException.ThrowIfNull(isOwn);

        Apply(properties, Order(properties, tabAlias, isOwn), isOwn);
    }

    /// <summary>The sort order that puts a property after every one on the tab <paramref name="tabAlias"/>.</summary>
    public static int NextSortOrder(IEnumerable<PropertyType> properties, string? tabAlias)
    {
        ArgumentNullException.ThrowIfNull(properties);

        var onTab = properties.Where(p => string.Equals(p.TabAlias, tabAlias, StringComparison.Ordinal)).ToList();
        return onTab.Count == 0 ? 1 : onTab.Max(p => p.SortOrder) + 1;
    }

    /// <summary>
    /// The compositions <paramref name="selected"/> in the order <paramref name="contentType"/> lists them
    /// (<see cref="ContentType.CompositionIds"/>), which decides between two compositions' properties, and tabs, with
    /// one sort order: the query returns them by date.
    /// </summary>
    public static List<ContentType> InTypeOrder(IEnumerable<ContentType> selected, ContentType contentType)
    {
        ArgumentNullException.ThrowIfNull(selected);
        ArgumentNullException.ThrowIfNull(contentType);

        return selected.Where(c => contentType.CompositionIds.Contains(c.Id))
            .OrderBy(c => contentType.CompositionIds.IndexOf(c.Id))
            .ToList();
    }

    /// <summary>
    /// What the page's status region says after <paramref name="property"/> moved among
    /// <paramref name="tabProperties"/> (in the order shown): "Intro moved to position 2 of 5", with a no-break space
    /// added when it is the same as <paramref name="previous"/>, as the region is read when its text changes (D300).
    /// </summary>
    public static string MovedAnnouncement(IStringLocalizer<ZauberText> text, PropertyType property,
        IReadOnlyList<PropertyType> tabProperties, string previous)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(tabProperties);

        var name = string.IsNullOrWhiteSpace(property.Name) ? text["shared_unnamedProperty"].Value : property.Name.Trim();
        var position = tabProperties.Select((p, i) => (p, i)).FirstOrDefault(x => ReferenceEquals(x.p, property)).i + 1;
        var message = text["shared_propertyMoved", name, position, tabProperties.Count].Value;
        return message == previous ? message + "\u00A0" : message;
    }

    /// <summary>
    /// The query for <paramref name="contentType"/>'s compositions, every one of them: the content page asked for the
    /// 100 updated last and left out the properties of any other (ZA-450).
    /// </summary>
    public static QueryContentTypesParameters CompositionsOf(ContentType contentType)
    {
        ArgumentNullException.ThrowIfNull(contentType);

        return new QueryContentTypesParameters
        {
            Ids = contentType.CompositionIds, OnlyCompositions = true, AmountPerPage = int.MaxValue
        };
    }

    /// <summary>The query for every composition, for the content type page's list (it showed the first 100, ZA-450).</summary>
    public static QueryContentTypesParameters AllCompositions() =>
        new() { OnlyCompositions = true, AmountPerPage = int.MaxValue };

    // An own property can be between two of the composition's only when there is a sort order above the first and
    // not above the second (an equal one puts it first): never between two that share one
    private static bool FitsAt(List<PropertyType> order, int index, Func<PropertyType, bool> isOwn)
    {
        var before = order.Take(index).LastOrDefault(p => !isOwn(p));
        var after = order.Skip(index + 1).FirstOrDefault(p => !isOwn(p));
        return before is null || after is null || before.SortOrder < after.SortOrder;
    }

    // Sort orders for the type's own properties that give the order wanted, the composition's left as they are. A run
    // of own properties whose numbers already rise between its neighbours keeps them: a composition's own page that
    // only opened, or deleted a property, leaves the gaps the types' own properties sit in (ZA-455). Any other run
    // between the composition's sort orders a and b gets a+1, a+2… up to b (a tie with b comes first); before the
    // first composition property 1, 2… up to its sort order; after the last a+1, a+2…; on a tab of the type's own
    // 1, 2, 3…. Where the run has more properties than numbers, the last ones share b, and the type's own list holds
    // them in the order wanted (an equal sort order is decided by it)
    private static void Apply(List<PropertyType> properties, List<PropertyType> order, Func<PropertyType, bool> isOwn)
    {
        var run = new List<PropertyType>();
        int? previous = null;
        foreach (var property in order)
        {
            if (isOwn(property))
            {
                run.Add(property);
                continue;
            }

            Number(run, previous, property.SortOrder);
            run.Clear();
            previous = property.SortOrder;
        }

        Number(run, previous, null);

        // The type's own on this tab take the places they have in the list, in the order wanted
        var own = order.Where(isOwn).ToList();
        var places = properties
            .Select((property, index) => (Property: property, Index: index))
            .Where(x => own.Any(o => ReferenceEquals(o, x.Property)))
            .Select(x => x.Index)
            .ToList();
        for (var i = 0; i < places.Count && i < own.Count; i++)
        {
            properties[places[i]] = own[i];
        }
    }

    private static void Number(List<PropertyType> run, int? after, int? before)
    {
        if (Rises(run, after, before))
        {
            return;
        }

        for (var i = 0; i < run.Count; i++)
        {
            var sortOrder = (after ?? 0) + i + 1;
            run[i].SortOrder = before is { } limit ? Math.Min(sortOrder, limit) : sortOrder;
        }
    }

    // Each above the one before it (and above the composition's before the run), none above the composition's after it
    private static bool Rises(List<PropertyType> run, int? after, int? before)
    {
        for (var i = 0; i < run.Count; i++)
        {
            var floor = i == 0 ? after : run[i - 1].SortOrder;
            if ((floor is { } low && run[i].SortOrder <= low) || (before is { } high && run[i].SortOrder > high))
            {
                return false;
            }
        }

        return true;
    }
}
