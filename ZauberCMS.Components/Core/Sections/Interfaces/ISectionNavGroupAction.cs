using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Radzen;
using ZauberCMS.Components.ContextMenus;

namespace ZauberCMS.Core.Sections.Interfaces;

/// <summary>
/// An action of a nav group (<see cref="ISectionNavGroup"/>, by <see cref="SectionNavGroupAlias"/>): in the "…" of the
/// group's caption, or of the section's header when the section has one group (Docs/AdminUI.md "Nav group actions").
/// </summary>
public interface ISectionNavGroupAction
{
    string Text { get; }
    string Icon { get; }
    string IconColor { get; }
    string SectionNavGroupAlias { get; }
    int SortOrder { get; }
    Task ContextMenuAction(MenuItemEventArgs e, NavigationManager navigationManager, ContextMenuService contextMenuService, IModalService modalService);

    /// <summary>
    /// The part of the "…" menu the action is in, a separator between parts (<see cref="ContextMenuGroup"/>). An action
    /// in <see cref="ContextMenuGroup.Create"/> is also what the "+" beside the "…" runs (or lists, with others).
    /// <see cref="ContextMenuGroup.General"/> unless it says otherwise (Roadmap R2.6, R2.15). Declare it on the class:
    /// <c>public ContextMenuGroup Group => ContextMenuGroup.Create;</c>.
    /// </summary>
    ContextMenuGroup Group => ContextMenuGroup.General;
}
