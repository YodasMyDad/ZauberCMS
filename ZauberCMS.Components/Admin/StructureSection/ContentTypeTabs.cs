using ZauberCMS.Components.Admin.Shared;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Admin.StructureSection;

/// <summary>
/// Which of a content type's own tabs each of its own properties is on when the type is saved (the content type
/// page's save, ZA-383, Roadmap D275).
/// </summary>
internal static class ContentTypeTabs
{
    /// <summary>
    /// Puts each of <paramref name="ownProperties"/> on a tab of <paramref name="contentType"/>'s own. A property on a
    /// tab that came with a composition (one of <paramref name="compositionTabs"/>, added there or moved there) belongs
    /// to this type on a tab of the same name of its own, made when the type has none, as Umbraco's document type
    /// editor makes a local group beside an inherited one; the page editor shows both as one tab. A property whose tab
    /// is gone (deleted, or its composition removed) goes to the first own tab, or to a new one named from its alias.
    /// Gives how many properties went to another tab, and from how many tabs, for the notification.
    /// </summary>
    public static (int Reassigned, int FromTabs) AssignTabs(ContentType contentType,
        IReadOnlyCollection<PropertyType> ownProperties, IEnumerable<Tab> compositionTabs)
    {
        ArgumentNullException.ThrowIfNull(contentType);
        ArgumentNullException.ThrowIfNull(ownProperties);
        ArgumentNullException.ThrowIfNull(compositionTabs);

        var validTabAliases = contentType.Tabs.Select(t => t.Alias).ToHashSet(StringComparer.Ordinal);

        // On a composition's tab: the type's own tab of that name, made once (ZA-383)
        var compositionTabsByAlias = compositionTabs
            .Where(t => !t.IsSystemTab)
            .GroupBy(t => t.Alias, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        foreach (var property in ownProperties.Where(p => !string.IsNullOrEmpty(p.TabAlias) &&
                                                          !validTabAliases.Contains(p.TabAlias) &&
                                                          compositionTabsByAlias.ContainsKey(p.TabAlias)).ToList())
        {
            var compositionTab = compositionTabsByAlias[property.TabAlias!];
            var ownTab = contentType.Tabs.FirstOrDefault(t => string.Equals(t.Alias, compositionTab.Alias, StringComparison.Ordinal));
            if (ownTab == null)
            {
                // Where the composition's tab is, so the page shows the tabs in the same order
                ownTab = new Tab { Name = compositionTab.Name, SortOrder = compositionTab.SortOrder };
                contentType.Tabs.Add(ownTab);
                validTabAliases.Add(ownTab.Alias);
            }

            property.TabId = ownTab.Id;
            property.TabAlias = ownTab.Alias;
        }

        // Check for orphaned properties - properties whose tabs no longer exist
        var orphanedProperties = ownProperties
            .Where(p => !string.IsNullOrEmpty(p.TabAlias) && !validTabAliases.Contains(p.TabAlias))
            .ToList();
        if (orphanedProperties.Count == 0)
        {
            return (0, 0);
        }

        // Group orphaned properties by their original tab alias
        var propertiesByTab = orphanedProperties.GroupBy(p => p.TabAlias!).ToList();
        var reassignedCount = 0;
        foreach (var tabGroup in propertiesByTab)
        {
            // Try to find an existing non-system tab to use
            var targetTab = contentType.Tabs.FirstOrDefault(t => !t.IsSystemTab);
            if (targetTab == null)
            {
                // Create a new tab based on the original tab alias
                // Convert alias back to a readable name (e.g., "my-tab" -> "My Tab")
                var tabName = string.Join(" ", tabGroup.Key.Split('-')
                    .Where(word => !string.IsNullOrWhiteSpace(word))
                    .Select(word => word.Length == 1
                        ? word.ToUpperInvariant()
                        : char.ToUpperInvariant(word[0]) + word[1..].ToLowerInvariant()));

                // Fallback if the conversion results in an empty string
                if (string.IsNullOrWhiteSpace(tabName))
                {
                    // Not localised: the tab is saved with the type and its alias is made from this name
                    tabName = "Content";
                }

                targetTab = new Tab
                {
                    Name = tabName,
                    SortOrder = contentType.Tabs.Count + 1,
                    IsSystemTab = false
                };
                contentType.Tabs.Add(targetTab);
            }

            // Reassign properties to the target tab
            foreach (var orphanedProperty in tabGroup)
            {
                orphanedProperty.TabId = targetTab.Id;
                orphanedProperty.TabAlias = targetTab.Alias;
                reassignedCount++;
            }
        }

        return (reassignedCount, propertiesByTab.Count);
    }

    /// <summary>
    /// After <see cref="AssignTabs"/>: a tab of the type's own made for a composition's tab (D275) is put where that tab
    /// was shown (<paramref name="shownBefore"/>, the System tab left out). It has the composition's tab's sort order,
    /// and at an equal one the type's own comes first, so it jumped ahead of another composition's tab of that number
    /// (ZA-481). Only the type's own tabs' sort orders are written (<see cref="TabPropertyOrder.MoveTabTo"/>).
    /// </summary>
    public static void KeepPlaces(ContentType contentType, IReadOnlyList<ContentType> compositions,
        IReadOnlyList<Tab> shownBefore, IReadOnlyCollection<Tab> ownBefore)
    {
        ArgumentNullException.ThrowIfNull(contentType);
        ArgumentNullException.ThrowIfNull(compositions);
        ArgumentNullException.ThrowIfNull(shownBefore);
        ArgumentNullException.ThrowIfNull(ownBefore);

        // The order shown before, of the tabs shown now (a composition taken off took its other tabs away)
        var shownNow = TabPropertyOrder.MergedTabs(contentType, compositions).Where(t => !t.IsSystemTab)
            .Select(t => t.Alias).ToHashSet(StringComparer.Ordinal);
        var order = shownBefore.Select(t => t.Alias).Where(shownNow.Contains).Distinct(StringComparer.Ordinal).ToList();
        foreach (var tab in contentType.Tabs.Where(t => !t.IsSystemTab && !ownBefore.Any(o => ReferenceEquals(o, t))).ToList())
        {
            var place = order.FindIndex(alias => string.Equals(alias, tab.Alias, StringComparison.Ordinal));
            if (place >= 0)
            {
                TabPropertyOrder.MoveTabTo(contentType, compositions, tab, place);
            }
        }
    }

    /// <summary>
    /// After compositions were taken off in the compositions box (<paramref name="before"/> → <paramref name="now"/>):
    /// the type's own properties on a tab only a removed one had keep that tab, as a tab of the type's own of that name
    /// and sort order, which their save would have made (D275). The page shows a removed composition's tabs no more
    /// (ZA-480), so they were hidden, and an unnamed one refused the save under a field no tab showed.
    /// </summary>
    public static void KeepTabsOfRemovedCompositions(ContentType contentType, IReadOnlyCollection<PropertyType> ownProperties,
        IReadOnlyList<ContentType> before, IReadOnlyList<ContentType> now)
    {
        ArgumentNullException.ThrowIfNull(contentType);
        ArgumentNullException.ThrowIfNull(ownProperties);
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(now);

        var shown = TabPropertyOrder.MergedTabs(contentType, now).Select(t => t.Alias).ToHashSet(StringComparer.Ordinal);
        var removedTabs = before.Where(c => now.All(n => n.Id != c.Id))
            .SelectMany(c => c.Tabs).Where(t => !t.IsSystemTab).ToList();
        var removedAliases = removedTabs.Select(t => t.Alias).ToHashSet(StringComparer.Ordinal);
        var stranded = ownProperties
            .Where(p => p.TabAlias is { } alias && !shown.Contains(alias) && removedAliases.Contains(alias))
            .ToList();
        if (stranded.Count == 0)
        {
            return;
        }

        // Where the removed composition's tab was shown, as at the save (ZA-481)
        var shownBefore = TabPropertyOrder.MergedTabs(contentType, before).Where(t => !t.IsSystemTab).ToList();
        var ownBefore = contentType.Tabs.ToList();
        AssignTabs(contentType, stranded, removedTabs);
        KeepPlaces(contentType, now, shownBefore, ownBefore);
    }

    /// <summary>
    /// The tab a property added on the content type page goes on: the one shown, or when that is the System tab, which
    /// shows no properties, the first of the others (ZA-452: the property went where nobody could see or name it, and
    /// its empty name refused every save). The page has checked there is one.
    /// </summary>
    public static (int Index, Tab Tab) TabForNewProperty(IReadOnlyDictionary<int, Tab> tabs, int selectedIndex)
    {
        ArgumentNullException.ThrowIfNull(tabs);

        if (tabs.TryGetValue(selectedIndex, out var selected) && !selected.IsSystemTab)
        {
            return (selectedIndex, selected);
        }

        var first = tabs.Where(x => !x.Value.IsSystemTab).OrderBy(x => x.Key).First();
        return (first.Key, first.Value);
    }

    /// <summary>
    /// Gives a copy of a content type ids of its own for its tabs (the System tab keeps its fixed one) and properties,
    /// each property staying on its tab. A copy kept the original's property ids, so a type with a composition and its
    /// copy had two properties of one id, and its page and its content pages failed to render (ZA-454). A copy has no
    /// content yet, so nothing refers to the old ids.
    /// </summary>
    public static void GiveNewIds(ContentType copy)
    {
        ArgumentNullException.ThrowIfNull(copy);

        var tabIds = new Dictionary<Guid, Guid>();
        foreach (var tab in copy.Tabs.Where(t => !t.IsSystemTab))
        {
            var id = Guid.NewGuid().NewSequentialGuid();
            tabIds[tab.Id] = id;
            tab.Id = id;
        }

        foreach (var property in copy.ContentProperties)
        {
            property.Id = Guid.NewGuid().NewSequentialGuid();
            if (property.TabId is { } tabId && tabIds.TryGetValue(tabId, out var newTabId))
            {
                property.TabId = newTabId;
            }
        }
    }

    /// <summary>
    /// Whether the type's compositions are others than when the page opened: one taken off and another added keeps the
    /// count, and the page went on showing the old one's tabs and properties (ZA-456).
    /// </summary>
    public static bool CompositionsChanged(IReadOnlyCollection<Guid> before, IReadOnlyCollection<Guid> now)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(now);

        return !before.ToHashSet().SetEquals(now);
    }
}
