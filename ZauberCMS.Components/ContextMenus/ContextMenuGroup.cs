namespace ZauberCMS.Components.ContextMenus;

/// <summary>
/// The part of a menu an item is in: a tree node's "…" menu and "+" (<see cref="ITreeContextMenu.Group"/>), a nav
/// group's or section header's (<see cref="ZauberCMS.Core.Sections.Interfaces.ISectionNavGroupAction.Group"/>). The
/// parts come in this order with a separator between them, and in a part the items go by their <c>SortOrder</c>
/// (Umbraco's entity-action order: Create first, then copy and move, the rest, and what removes last; guide §7.2,
/// RV-23). An item that names no part is <see cref="General"/>.
/// </summary>
public enum ContextMenuGroup
{
    /// <summary>
    /// Creates something in or under the item. First in the "…" menu, and what the "+" button runs: the item itself
    /// when it is the only one, else a menu of them. A node, header or caption with no item here has no "+".
    /// </summary>
    Create = 0,

    /// <summary>Copies, moves, sorts or exports the item.</summary>
    Organise = 1,

    /// <summary>Everything else: publishing, access, culture, checks, refresh, import. The default.</summary>
    General = 2,

    /// <summary>Removes the item (to the recycle bin or for good): last, after a separator, in the danger colour.</summary>
    Destructive = 3
}
