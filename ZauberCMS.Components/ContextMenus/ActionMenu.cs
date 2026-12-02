using Microsoft.AspNetCore.Components;
using Radzen;
using Radzen.Blazor;

namespace ZauberCMS.Components.ContextMenus;

/// <summary>One item of an <see cref="ActionMenu"/>: its text, icon, part and the value its click gives back.</summary>
internal sealed record ActionMenuItem(string Text, string Icon, string? IconColor, ContextMenuGroup Group, int Value);

/// <summary>
/// The menu of a tree node's "…" and "+", a nav group's and a section header's (guide §6.13, §7.2; Roadmap R2.6): a
/// title row with the item's name, then the items in their parts (<see cref="ContextMenuGroup"/>) with a separator
/// between parts, a destructive item in the danger colour (<c>zauber-menu-item--danger</c>). Radzen's own menu
/// (<see cref="RadzenMenu"/>, opened by <see cref="ContextMenuService"/>) draws it, so its keys stay Radzen's: the
/// arrows move, Enter runs, Escape closes. Radzen's item list (<see cref="ContextMenuItem"/>) has no title, separator
/// or class, so the menu is given as content.
/// </summary>
internal static class ActionMenu
{
    /// <summary>The items in menu order: by part, each part in the order given (their <c>SortOrder</c>).</summary>
    public static List<ActionMenuItem> Ordered(IEnumerable<ActionMenuItem> items) =>
        items.OrderBy(i => i.Group).ToList();

    /// <summary>
    /// The menu's content for <see cref="ContextMenuService.Open(Microsoft.AspNetCore.Components.Web.MouseEventArgs, RenderFragment{ContextMenuService})"/>:
    /// <paramref name="title"/> over the items (none when empty), the menu named <paramref name="label"/> for screen
    /// readers ("Actions for Home"), <paramref name="click"/> called with the chosen item's value;
    /// <paramref name="cssClass"/> added to the menu's box (a row's "…" menu, found by it to line its end up);
    /// <paramref name="info"/> a line under the title (a block panel's levels menu, UI redesign R4.4, bl-25).
    /// </summary>
    public static RenderFragment<ContextMenuService> Content(string? title, string label,
        IReadOnlyList<ActionMenuItem> items, Action<MenuItemEventArgs> click, string? cssClass = null,
        string? info = null) => service => builder =>
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", cssClass == null ? "zauber-action-menu" : "zauber-action-menu " + cssClass);
        if (!string.IsNullOrWhiteSpace(title))
        {
            // Seen only: the menu's own name says it to a screen reader
            builder.OpenElement(2, "div");
            builder.AddAttribute(3, "class", "zauber-menu-title");
            builder.AddAttribute(4, "aria-hidden", "true");
            builder.AddContent(5, title);
            builder.CloseElement();
        }

        if (!string.IsNullOrWhiteSpace(info))
        {
            // Seen only, as the title
            builder.OpenElement(6, "div");
            builder.AddAttribute(7, "class", "zauber-menu-info");
            builder.AddAttribute(8, "aria-hidden", "true");
            builder.AddContent(9, info);
            builder.CloseElement();
        }

        builder.OpenComponent<RadzenMenu>(10);
        builder.AddComponentParameter(11, nameof(RadzenMenu.Responsive), false);
        builder.AddComponentParameter(12, nameof(RadzenMenu.IsContextMenu), true);
        builder.AddComponentParameter(13, nameof(RadzenMenu.AriaLabel), label);
        builder.AddComponentParameter(14, nameof(RadzenMenu.Click), new EventCallback<MenuItemEventArgs>(null, click));
        builder.AddComponentParameter(15, nameof(RadzenMenu.Close), new EventCallback(null, (Action)service.Close));
        builder.AddComponentParameter(16, nameof(RadzenMenu.ChildContent), (RenderFragment)(menu =>
        {
            ContextMenuGroup? part = null;
            foreach (var item in items)
            {
                menu.OpenRegion(20);
                if (part != null && part != item.Group)
                {
                    menu.OpenElement(0, "li");
                    menu.AddAttribute(1, "class", "zauber-menu-sep");
                    menu.AddAttribute(2, "role", "separator");
                    menu.CloseElement();
                }

                menu.OpenComponent<RadzenMenuItem>(3);
                menu.AddComponentParameter(4, nameof(RadzenMenuItem.Text), item.Text);
                menu.AddComponentParameter(5, nameof(RadzenMenuItem.Icon), item.Icon);
                if (!string.IsNullOrEmpty(item.IconColor))
                {
                    menu.AddComponentParameter(6, nameof(RadzenMenuItem.IconColor), item.IconColor);
                }

                menu.AddComponentParameter(7, nameof(RadzenMenuItem.Value), item.Value);
                if (item.Group == ContextMenuGroup.Destructive)
                {
                    menu.AddAttribute(8, "class", "zauber-menu-item--danger");
                }

                menu.CloseComponent();
                menu.CloseRegion();
                part = item.Group;
            }
        }));
        builder.CloseComponent();
        builder.CloseElement();
    };
}
