using System.Collections.Concurrent;
using System.Security.Claims;
using Blazored.Modal.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Radzen;
using ZauberCMS.Components.Admin.ContentSection;
using ZauberCMS.Components.Admin.Shared;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Plugins;

namespace ZauberCMS.Components.ContextMenus;

/// <summary>
/// The tree context menus (<see cref="ITreeContextMenu"/>) a tree or an item's page offers, from one place: the
/// discovered items the user may use (Roadmap D67), chosen by section and tree, in their sort order, and running one.
/// <c>BaseTree</c> (the right-click and Menu-key menu) and <c>EntityActionsMenu</c> (the page's "Actions", D220)
/// both use it, so a plugin's item appears in both with nothing registered.
/// </summary>
internal static class TreeContextMenuSource
{
    // The items that could not be built or checked, logged once per server (they fail the same way on every page)
    private static readonly ConcurrentDictionary<Type, byte> Reported = new();

    /// <summary>
    /// Every discovered tree context menu the user may use: a type that carries <c>[Authorize]</c> only for users who
    /// pass it (D67). Each is built from <paramref name="services"/> as discovery builds it (constructor injection); one
    /// whose constructor or access check throws (a plugin's item needing a service the site did not register, a policy
    /// nobody added) is left out and logged, so it does not take the tree, or every page with an Actions menu, with it
    /// (ZA-374, D32).
    /// </summary>
    public static async Task<IReadOnlyList<ITreeContextMenu>> GetUsableAsync(ExtensionManager extensionManager,
        IServiceProvider services, ILogger logger, ClaimsPrincipal user, IAuthorizationService authorizationService,
        IAuthorizationPolicyProvider policyProvider)
    {
        var usable = new List<ITreeContextMenu>();
        foreach (var type in extensionManager.GetImplementations<ITreeContextMenu>(true).Values)
        {
            try
            {
                var menu = (ITreeContextMenu)ActivatorUtilities.CreateInstance(services, type);
                if (await AdminExtensionAccess.MayUseAsync(type, user, authorizationService, policyProvider))
                {
                    usable.Add(menu);
                }
            }
            catch (Exception ex)
            {
                if (Reported.TryAdd(type, 0))
                {
                    // Left out of the trees and the pages' Actions menus
                    logger.LogWarning(ex, "Tree context menu {ContextMenu} could not be built or checked, left out",
                        type.FullName);
                }
            }
        }

        return usable;
    }

    /// <summary>
    /// The items for one tree or page: those of <paramref name="section"/> (none when it is null, as a recycle bin
    /// has it), then those that list <paramref name="treeAlias"/>, each group by <see cref="ITreeContextMenu.SortOrder"/>
    /// and each item once. A page's menu (<paramref name="actionsMenu"/>) leaves out the items that opt out of it
    /// (<see cref="ITreeContextMenu.ShowInActionsMenu"/>, D221).
    /// </summary>
    public static IReadOnlyList<ITreeContextMenu> Select(IEnumerable<ITreeContextMenu> usable, string? section,
        string treeAlias, bool actionsMenu)
    {
        var candidates = usable.Where(m => !actionsMenu || m.ShowInActionsMenu).ToList();
        var forSection = section == null
            ? []
            : candidates.Where(m => m.Sections.Contains(section)).OrderBy(m => m.SortOrder).ToList();
        var forTree = candidates.Where(m => m.TreeAlias.Contains(treeAlias)).OrderBy(m => m.SortOrder);

        // An item for both the section and the tree was listed twice. In menu order: by part (Create, Organise,
        // General, Destructive; R2.6), a stable sort, so a part keeps the section's items, then the tree's
        return forSection.Concat(forTree.Where(m => !forSection.Contains(m))).OrderBy(m => m.Group).ToList();
    }

    /// <summary>
    /// The arguments a tree gives its context menus, for an item a page shows (<see cref="ITreeContextMenu"/> reads
    /// the item from <c>args.Value</c>), the menu to open at (<paramref name="clientX"/>, <paramref name="clientY"/>).
    /// Radzen builds them for its tree's nodes only, so their <c>Value</c> and <c>Text</c> have internal setters: set
    /// here, and a test fails if Radzen changes them (Roadmap D222).
    /// </summary>
    public static TreeItemContextMenuEventArgs ArgsFor(object item, string? text, double clientX, double clientY)
    {
        var args = new TreeItemContextMenuEventArgs { ClientX = clientX, ClientY = clientY };
        Set(args, nameof(TreeItemContextMenuEventArgs.Value), item);
        Set(args, nameof(TreeItemContextMenuEventArgs.Text), text ?? string.Empty);
        return args;
    }

    private static void Set(TreeItemContextMenuEventArgs args, string property, object value) =>
        Setters.GetOrAdd(property, name => typeof(TreeItemContextMenuEventArgs).GetProperty(name)?.SetMethod ??
                                           throw new InvalidOperationException(
                                               $"Radzen's TreeItemContextMenuEventArgs.{name} can no longer be set; the Actions menu needs it"))
            .Invoke(args, [value]);

    // A tree asks for every node it draws (its row actions, R2.6): the setters are looked up once
    private static readonly ConcurrentDictionary<string, System.Reflection.MethodInfo> Setters = new();

    /// <summary>
    /// The items of <paramref name="menus"/> that <paramref name="args"/>'s item has, in menu order, each with its
    /// index in <paramref name="menus"/> as its value; only the Create items when <paramref name="createOnly"/> (the
    /// "+" button, R2.6).
    /// </summary>
    public static List<ActionMenuItem> MenuItems(IReadOnlyList<ITreeContextMenu> menus,
        TreeItemContextMenuEventArgs args, bool createOnly = false)
    {
        var items = new List<ActionMenuItem>();
        for (var i = 0; i < menus.Count; i++)
        {
            var menu = menus[i];
            var group = menu.Group;
            if ((!createOnly || group == ContextMenuGroup.Create) && menu.CanShowContextMenu(args))
            {
                items.Add(new ActionMenuItem(menu.Text(args), menu.Icon(args), menu.IconColor(args), group, i));
            }
        }

        return ActionMenu.Ordered(items);
    }

    /// <summary>The menu for <paramref name="args"/>'s item: each of <paramref name="menus"/> whose
    /// <see cref="ITreeContextMenu.CanShowContextMenu"/> allows it, its <c>Value</c> its index in the list.</summary>
    public static List<ContextMenuItem> Items(IReadOnlyList<ITreeContextMenu> menus, TreeItemContextMenuEventArgs args)
    {
        var items = new List<ContextMenuItem>();
        for (var i = 0; i < menus.Count; i++)
        {
            var menu = menus[i];
            if (menu.CanShowContextMenu(args))
            {
                items.Add(new ContextMenuItem
                {
                    Text = menu.Text(args), Value = i, Icon = menu.Icon(args), IconColor = menu.IconColor(args)
                });
            }
        }

        return items;
    }

    /// <summary>
    /// Runs the item <paramref name="e"/> chose (its <c>Value</c> an index from <see cref="Items"/>). The menu is
    /// opened with a callback that cannot be awaited, so a failure is logged and shown here: otherwise it would be
    /// lost, with no log entry and nothing on screen (ZA-081). False when nothing ran or the action failed. With the
    /// circuit's <paramref name="services"/>, an item run on a page marks it as running there meanwhile
    /// (<see cref="ContentActionsInProgress"/>), so the page's open editor takes the change as the user's own (ZA-725).
    /// </summary>
    public static async Task<bool> RunAsync(IReadOnlyList<ITreeContextMenu> menus, TreeItemContextMenuEventArgs args,
        MenuItemEventArgs e, NavigationManager navigationManager, ContextMenuService contextMenuService,
        IModalService modalService, NotificationService notificationService, ILogger logger,
        IStringLocalizer<ZauberText> text, IServiceProvider? services = null)
    {
        if (e.Value is not int index || index < 0 || index >= menus.Count)
        {
            return false;
        }

        return await RunAsync(menus[index], args, e, navigationManager, contextMenuService, modalService,
            notificationService, logger, text, services);
    }

    /// <summary>Runs <paramref name="menu"/> for <paramref name="args"/>'s item (a node's "+" with one Create item runs
    /// it without a menu, R2.6), as <see cref="RunAsync(IReadOnlyList{ITreeContextMenu}, TreeItemContextMenuEventArgs, MenuItemEventArgs, NavigationManager, ContextMenuService, IModalService, NotificationService, ILogger, IStringLocalizer{ZauberText}, IServiceProvider)"/> does.</summary>
    public static async Task<bool> RunAsync(ITreeContextMenu menu, TreeItemContextMenuEventArgs args,
        MenuItemEventArgs e, NavigationManager navigationManager, ContextMenuService contextMenuService,
        IModalService modalService, NotificationService notificationService, ILogger logger,
        IStringLocalizer<ZauberText> text, IServiceProvider? services = null)
    {
        using var running = args.Value is Content content &&
                            services?.GetService<ContentActionsInProgress>() is { } inProgress
            ? inProgress.Start(content.Id)
            : null;
        try
        {
            await menu.ContextMenuAction(args, e, navigationManager, contextMenuService, modalService);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Context menu action {ContextMenu} failed", menu.GetType().FullName);
            contextMenuService.Close();
            notificationService.ShowErrorNotification(text["general_actionFailed"], text["trees_actionFailedDetail"]);
            return false;
        }
    }
}
