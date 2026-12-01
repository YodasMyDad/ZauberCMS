using Microsoft.Extensions.Localization;
using ZauberCMS.Core.Content;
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
/// written from the type. The type's tabs are ordered by the same rule, and the order the type lists its compositions
/// in decides a tie between two of theirs; the content type page's Reorder mode moves all three (ZP-140, ZP-141,
/// Roadmap D330, D331). A move writes only the sort orders it has to, as Umbraco's sorter (ZP-170, Roadmap D350).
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

        return Properties(isOwn).Order(OnTab(properties, tabAlias));
    }

    /// <summary>
    /// Moves one of the type's own properties a place up or down among all the properties on its tab, the
    /// compositions' too, writing only the type's own sort orders it has to (ZP-170, Roadmap D350): the property its
    /// previous neighbour's + 1, the type's own after it one more while they tie with it or fall below it (and their
    /// order in <paramref name="properties"/> where two come to share one). A move past a composition's property that
    /// shares its sort order with the next one goes past both, as nothing can be put between them. A move that puts the
    /// tab back in the order of <paramref name="remembered"/> (the page's: as it loaded or last saved the type, or as
    /// typed in) gives back those sort orders, so a move undone is no change. False when nothing moved: the property is
    /// first (Up) or last (Down), or a composition's.
    /// </summary>
    public static bool Move(List<PropertyType> properties, PropertyType property, bool down, Func<PropertyType, bool> isOwn,
        RememberedSortOrders? remembered = null)
    {
        ArgumentNullException.ThrowIfNull(properties);
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(isOwn);

        var from = Order(properties, property.TabAlias, isOwn).FindIndex(p => ReferenceEquals(p, property));
        return from >= 0 && MoveTo(properties, property, from + (down ? 1 : -1), isOwn, remembered);
    }

    /// <summary>
    /// Moves one of the type's own properties to place <paramref name="index"/> on its tab as shown (a drag in the
    /// content type page's Reorder mode, ZP-140, Roadmap D330), as <see cref="Move"/> does: a place between two of a
    /// composition's that share a sort order cannot be had, so it goes on past both. False when nothing moved.
    /// </summary>
    public static bool MoveTo(List<PropertyType> properties, PropertyType property, int index, Func<PropertyType, bool> isOwn,
        RememberedSortOrders? remembered = null)
    {
        ArgumentNullException.ThrowIfNull(properties);
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(isOwn);

        return Properties(isOwn, remembered).MoveTo(properties, OnTab(properties, property.TabAlias), property, index);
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

        // The one rule (ContentTypeCompositions, COMP-8): only compositions, not the type itself, each once
        return ContentTypeCompositions.CompositionsOf(contentType, selected);
    }

    /// <summary>
    /// Puts every property a page of <paramref name="contentType"/> has into the type's own list (which the content
    /// and content type pages edit): its own, then its <paramref name="compositions"/>' (in the type's order), each
    /// once, by <see cref="ContentTypeCompositions.PropertiesOf"/>. A copy of a composition's property that an older
    /// save left in the type's own list gives way to the composition's (COMP-10). Each is marked
    /// <see cref="PropertyType.IsFromComposition"/> by where it is, not by the flag stored with it: a composition
    /// saved before the server set the flag would have its properties taken for the type's own (ZA-TBD).
    /// </summary>
    public static void TakeEffectiveProperties(ContentType contentType, IReadOnlyList<ContentType> compositions)
    {
        ArgumentNullException.ThrowIfNull(contentType);
        ArgumentNullException.ThrowIfNull(compositions);

        var effective = ContentTypeCompositions.PropertiesOf(contentType, compositions);
        var compositionPropertyIds = ContentTypeCompositions.CompositionsOf(contentType, compositions)
            .SelectMany(c => c.ContentProperties).Select(p => p.Id).ToHashSet();
        foreach (var property in effective)
        {
            property.IsFromComposition = compositionPropertyIds.Contains(property.Id);
        }

        contentType.ContentProperties.Clear();
        contentType.ContentProperties.AddRange(effective);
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

    /// <summary>
    /// Whether <paramref name="property"/> is <paramref name="contentType"/>'s own: on a composition's own page every
    /// property is, on another type's page the ones not from a composition.
    /// </summary>
    public static bool IsOwnProperty(ContentType contentType, PropertyType property)
    {
        ArgumentNullException.ThrowIfNull(contentType);
        ArgumentNullException.ThrowIfNull(property);

        return contentType.IsComposition || !property.IsFromComposition;
    }

    /// <summary>
    /// The tabs the content type page and the content page show for <paramref name="contentType"/> (its System tab
    /// too) and its <paramref name="compositions"/> (in the type's order, <see cref="InTypeOrder"/>): the type's own,
    /// and each composition's whose alias none before it has (marked <see cref="Tab.IsCompositionTab"/>: a tab the type
    /// shares with a composition is the type's). Ordered as a tab's properties are (D300, D330): by sort order; at an
    /// equal one the type's own first, then the compositions' in the type's order.
    /// </summary>
    public static List<Tab> MergedTabs(ContentType contentType, IEnumerable<ContentType> compositions)
    {
        ArgumentNullException.ThrowIfNull(contentType);
        ArgumentNullException.ThrowIfNull(compositions);

        return Tabs(contentType).Order(TabGroup(contentType, compositions));
    }

    /// <summary>
    /// The sort order that puts a new tab after every tab shown, the compositions' too (the System tab left out), as a
    /// new property goes at its tab's end and Umbraco gives a new tab the last one's + 1: the number of the type's own
    /// tabs + 1 put it between them (ZA-484).
    /// </summary>
    public static int NextTabSortOrder(ContentType contentType, IEnumerable<ContentType> compositions)
    {
        ArgumentNullException.ThrowIfNull(contentType);
        ArgumentNullException.ThrowIfNull(compositions);

        var tabs = MergedTabs(contentType, compositions).Where(t => !t.IsSystemTab).ToList();
        return tabs.Count == 0 ? 1 : tabs.Max(t => t.SortOrder) + 1;
    }

    /// <summary>Whether <paramref name="tab"/> is one of <paramref name="contentType"/>'s own (not a composition's).</summary>
    public static bool IsOwnTab(ContentType contentType, Tab tab)
    {
        ArgumentNullException.ThrowIfNull(contentType);
        ArgumentNullException.ThrowIfNull(tab);

        return contentType.Tabs.Any(t => ReferenceEquals(t, tab));
    }

    /// <summary>
    /// Moves one of the type's own tabs to place <paramref name="index"/> of the tabs shown (the System tab left out),
    /// giving only the type's own tabs new sort orders: a composition's are the composition's (Reorder, ZP-140, D330).
    /// The rule of <see cref="MoveTo"/> (D350), <paramref name="remembered"/> too; false when nothing moved.
    /// </summary>
    public static bool MoveTabTo(ContentType contentType, IEnumerable<ContentType> compositions, Tab tab, int index,
        RememberedSortOrders? remembered = null)
    {
        ArgumentNullException.ThrowIfNull(contentType);
        ArgumentNullException.ThrowIfNull(compositions);
        ArgumentNullException.ThrowIfNull(tab);

        if (tab.IsSystemTab)
        {
            return false;
        }

        var group = TabGroup(contentType, compositions).Where(t => !t.IsSystemTab).ToList();
        return Tabs(contentType, remembered).MoveTo(contentType.Tabs, group, tab, index);
    }

    /// <summary>
    /// The compositions chosen in the compositions box (<paramref name="chosen"/>, in the box's order) in the order the
    /// type listed them (<paramref name="current"/>), a newly chosen one after them: the box gives its list's order,
    /// which would have reset the order that decides ties (ZP-141, D331).
    /// </summary>
    public static List<Guid> KeepCompositionOrder(IReadOnlyList<Guid> current, IEnumerable<Guid> chosen)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(chosen);

        var chosenIds = chosen.Distinct().ToList();
        return current.Where(chosenIds.Contains).Distinct()
            .Concat(chosenIds.Where(id => !current.Contains(id)))
            .ToList();
    }

    /// <summary>
    /// Moves <paramref name="composition"/> to place <paramref name="index"/> of <paramref name="compositions"/> (the
    /// type's, in its order) and writes that order to <paramref name="contentType"/>'s
    /// <see cref="ContentType.CompositionIds"/>, which decides between two compositions' properties and tabs at one sort
    /// order (ZP-141, D331); the id of a composition that is gone keeps its place. False when nothing moved.
    /// </summary>
    public static bool MoveCompositionTo(ContentType contentType, List<ContentType> compositions, ContentType composition,
        int index)
    {
        ArgumentNullException.ThrowIfNull(contentType);
        ArgumentNullException.ThrowIfNull(compositions);
        ArgumentNullException.ThrowIfNull(composition);

        var from = compositions.FindIndex(c => ReferenceEquals(c, composition));
        if (from < 0)
        {
            return false;
        }

        index = Math.Clamp(index, 0, compositions.Count - 1);
        if (index == from)
        {
            return false;
        }

        compositions.RemoveAt(from);
        compositions.Insert(index, composition);

        // The ids of the compositions shown take their places in the type's list in the new order (one listed twice,
        // once); any other id stays where it is
        var shown = compositions.Select(c => c.Id).ToHashSet();
        var inOrder = new Queue<Guid>(compositions.Select(c => c.Id).Distinct());
        var placed = new HashSet<Guid>();
        var ids = new List<Guid>();
        foreach (var id in contentType.CompositionIds)
        {
            if (!shown.Contains(id))
            {
                ids.Add(id);
            }
            else if (placed.Add(id) && inOrder.Count > 0)
            {
                ids.Add(inOrder.Dequeue());
            }
        }

        contentType.CompositionIds = ids;
        return true;
    }

    /// <summary>
    /// Takes the compositions' properties into the page's list again, after the type's own, in the order of
    /// <paramref name="compositions"/>, as the page loads them: after the compositions were chosen again or put in
    /// another order (ZA-480, D331).
    /// </summary>
    public static void TakeCompositions(List<PropertyType> properties, IEnumerable<ContentType> compositions,
        Func<PropertyType, bool> isOwn)
    {
        ArgumentNullException.ThrowIfNull(properties);
        ArgumentNullException.ThrowIfNull(compositions);
        ArgumentNullException.ThrowIfNull(isOwn);

        properties.RemoveAll(p => !isOwn(p));
        foreach (var composition in compositions)
        {
            // The composition's, whatever flag was stored with them (ZA-TBD)
            foreach (var property in composition.ContentProperties)
            {
                property.IsFromComposition = true;
            }

            properties.AddRange(composition.ContentProperties);
        }
    }

    private static MergedSortOrder<PropertyType> Properties(Func<PropertyType, bool> isOwn, RememberedSortOrders? remembered = null) =>
        new(p => p.SortOrder, (p, sortOrder) => p.SortOrder = sortOrder, isOwn, remembered);

    private static List<PropertyType> OnTab(IEnumerable<PropertyType> properties, string? tabAlias) =>
        properties.Where(p => string.Equals(p.TabAlias, tabAlias, StringComparison.Ordinal)).ToList();

    private static MergedSortOrder<Tab> Tabs(ContentType contentType, RememberedSortOrders? remembered = null) =>
        new(t => t.SortOrder, (t, sortOrder) => t.SortOrder = sortOrder, t => IsOwnTab(contentType, t), remembered);

    // The type's own tabs in its list's order, then each composition's (in the type's order, each by its sort order)
    // whose alias none before it has, as both pages took them
    private static List<Tab> TabGroup(ContentType contentType, IEnumerable<ContentType> compositions)
    {
        var tabs = new List<Tab>(contentType.Tabs);
        foreach (var composition in compositions)
        {
            foreach (var tab in composition.Tabs.Where(t => !t.IsSystemTab).OrderBy(t => t.SortOrder))
            {
                if (tabs.All(t => !string.Equals(t.Alias, tab.Alias, StringComparison.Ordinal)))
                {
                    tab.IsCompositionTab = true;
                    tabs.Add(tab);
                }
            }
        }

        return tabs;
    }
}

