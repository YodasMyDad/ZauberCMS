using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Radzen;

namespace ZauberCMS.Components.ContextMenus;

public interface ITreeContextMenu
{
    List<string> Sections { get; }
    List<string> TreeAlias { get; }
    string Text(TreeItemContextMenuEventArgs args);
    string Icon(TreeItemContextMenuEventArgs args);
    string IconColor(TreeItemContextMenuEventArgs args);
    bool CanShowContextMenu(TreeItemContextMenuEventArgs args);
    Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e, NavigationManager navigationManager, ContextMenuService contextMenuService, IModalService modalService);
    int SortOrder { get; }

    /// <summary>
    /// Whether the item is also in the "Actions" menu of the page that shows the tree's item (the content and media
    /// pages, <c>EntityActionsMenu</c>), where <see cref="CanShowContextMenu"/> is asked with the stored item as
    /// <c>args.Value</c>, as the tree has it. True unless the item only makes sense in the tree (the built-in Refresh,
    /// which reloads the tree's nodes). Roadmap D221; Docs/AdminUI.md "The Actions menu on a page". Declare it on the
    /// class that lists <c>ITreeContextMenu</c> (C# maps a default member there): items that share a base class get
    /// <c>public virtual bool ShowInActionsMenu => true;</c> on the base, and override it.
    /// </summary>
    bool ShowInActionsMenu => true;

    /// <summary>
    /// The part of the node's menu the item is in, a separator between parts (<see cref="ContextMenuGroup"/>). An item
    /// in <see cref="ContextMenuGroup.Create"/> is also what the node's "+" runs (or lists, with others), so the "+"
    /// shows only on nodes where a Create item shows. <see cref="ContextMenuGroup.General"/> unless it says otherwise
    /// (Roadmap R2.6; Docs/AdminUI.md "Tree context menus"). Declare it on the class, as
    /// <see cref="ShowInActionsMenu"/>: <c>public ContextMenuGroup Group => ContextMenuGroup.Create;</c>.
    /// </summary>
    ContextMenuGroup Group => ContextMenuGroup.General;
}