using System.Text.RegularExpressions;
using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Radzen;
using ZauberCMS.Components.Admin.ContentSection;
using ZauberCMS.Components.ContextMenus;
using ZauberCMS.Components.Tests.Accessibility;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Sections.Interfaces;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// Roadmap R2.6, R2.8 (guide §6.3, §7.2; RV-23): the parts of a tree's and a nav group's menu, what marks a
/// Create item (the "+"), how the menu is drawn (a title row, separators between parts, the destructive item in red),
/// and the tree's unsaved-changes state; the browser checks are the E2E tree tests.
/// </summary>
public class TreeActionsMenuTests
{
    [Fact]
    public void R2_6_an_item_that_names_no_part_is_general_so_a_site_s_own_item_keeps_working()
    {
        ITreeContextMenu treeItem = new SiteMenu();
        ISectionNavGroupAction groupAction = new PlainGroupAction();
        Assert.Equal(ContextMenuGroup.General, treeItem.Group);
        Assert.Equal(ContextMenuGroup.General, groupAction.Group);
    }

    [Fact]
    public void R2_6_items_come_in_their_parts_each_by_sort_order_and_plus_lists_only_the_create_ones()
    {
        List<ITreeContextMenu> menus =
        [
            new PlainMenu("Delete", 1, ContextMenuGroup.Destructive),
            new PlainMenu("Refresh", 9),
            new PlainMenu("Move", 2, ContextMenuGroup.Organise),
            new PlainMenu("Create folder", 5, ContextMenuGroup.Create),
            new PlainMenu("Create", 3, ContextMenuGroup.Create),
            new PlainMenu("Copy", 1, ContextMenuGroup.Organise)
        ];
        var ordered = TreeContextMenuSource.Select(menus, "section", "tree", actionsMenu: false);
        Assert.Equal(["Create", "Create folder", "Copy", "Move", "Refresh", "Delete"],
            ordered.Cast<PlainMenu>().Select(m => m.Name));

        var args = TreeContextMenuSource.ArgsFor(new Content { Name = "Home" }, "Home", 0, 0);
        var all = TreeContextMenuSource.MenuItems(ordered, args);
        Assert.Equal(["Create", "Create folder", "Copy", "Move", "Refresh", "Delete"], all.Select(i => i.Text));
        // Each item's value is its place in the list the menu runs from
        Assert.Equal([0, 1, 2, 3, 4, 5], all.Select(i => i.Value));
        Assert.Equal(["Create", "Create folder"], TreeContextMenuSource.MenuItems(ordered, args, createOnly: true).Select(i => i.Text));
    }

    [Fact]
    public async Task R2_6_the_menu_has_the_item_s_name_a_separator_between_parts_and_the_destructive_item_in_red()
    {
        List<ActionMenuItem> items =
        [
            new("Create…", "add", null, ContextMenuGroup.Create, 0),
            new("Copy…", "content_copy", null, ContextMenuGroup.Organise, 1),
            new("Move…", "drive_file_move", null, ContextMenuGroup.Organise, 2),
            new("Refresh", "refresh", null, ContextMenuGroup.General, 3),
            new("Move to recycle bin", "delete", null, ContextMenuGroup.Destructive, 4)
        ];
        var html = await AdminRenderer.RenderAsync<SharedAccessibilityTests.FragmentHost>(_ => { },
            new Dictionary<string, object?>
            {
                [nameof(SharedAccessibilityTests.FragmentHost.Content)] =
                    ActionMenu.Content("Home", "Actions for Home", items, _ => { })(new ContextMenuService(new FakeNavigation()))
            });

        Assert.Contains("<div class=\"zauber-menu-title\" aria-hidden=\"true\">Home</div>", html, StringComparison.Ordinal);
        Assert.Contains("aria-label=\"Actions for Home\"", html, StringComparison.Ordinal);
        Assert.Equal(3, Regex.Count(html, "role=\"separator\""));
        // The separators fall between the parts: Create | Copy, Move | Refresh | Move to recycle bin
        var order = Regex.Matches(html, "role=\"separator\"|rz-navigation-item-text\">(?<text>[^<]+)<")
            .Select(m => m.Groups["text"].Success ? System.Net.WebUtility.HtmlDecode(m.Groups["text"].Value) : "|").ToList();
        Assert.Equal(["Create…", "|", "Copy…", "Move…", "|", "Refresh", "|", "Move to recycle bin"], order);
        Assert.Single(Regex.Matches(html, "zauber-menu-item--danger"));
        Assert.Matches("zauber-menu-item--danger[^>]*>.*Move to recycle bin", html.Replace("\n", ""));
    }

    [Fact]
    public void R2_8_the_unsaved_state_follows_the_editor_and_its_page()
    {
        var state = new UnsavedContentState();
        var raised = 0;
        state.Changed += () => raised++;
        var page = Guid.NewGuid();
        var other = Guid.NewGuid();

        state.Set(page, hasChanges: false);
        Assert.Equal(0, raised);
        state.Set(page, hasChanges: true);
        Assert.True(state.HasUnsavedChanges(page));
        state.Set(page, hasChanges: true);
        Assert.Equal(1, raised);
        // Another page's editor saying it has none leaves this one's dot
        state.Clear(other);
        Assert.True(state.HasUnsavedChanges(page));
        // Saved, or the editor gone: no dot
        state.Set(page, hasChanges: false);
        Assert.False(state.HasUnsavedChanges(page));
        Assert.Equal(2, raised);
    }

    [Fact]
    public async Task R2_8_the_page_with_unsaved_changes_has_the_amber_dot_said_in_words()
    {
        var page = new Content { Id = Guid.NewGuid(), Name = "Offers", Published = true };
        var html = await RenderContentNodeAsync(page, unsaved: true);
        Assert.Contains("<span class=\"zauber-tree-unsaved\"><span class=\"rz-sr-only\">[trees_unsavedChanges]</span></span>", html,
            StringComparison.Ordinal);
        Assert.DoesNotContain("zauber-tree-unsaved", await RenderContentNodeAsync(page, unsaved: false), StringComparison.Ordinal);
    }

    private static Task<string> RenderContentNodeAsync(Content page, bool unsaved) =>
        AdminRenderer.RenderAsync<SharedAccessibilityTests.FragmentHost>(_ => { }, new Dictionary<string, object?>
        {
            [nameof(SharedAccessibilityTests.FragmentHost.Content)] =
                ZauberCMS.Core.Extensions.TreeExtensions.CreateContentTreeTemplate<object>(new object(),
                    _ => Task.CompletedTask, MarkerText.Instance, _ => unsaved)(TreeItemOf(page))
        });

    private static Radzen.Blazor.RadzenTreeItem TreeItemOf(object value)
    {
#pragma warning disable BL0005 // Radzen sets it when it renders the tree; the test gives the template the same context
        return new Radzen.Blazor.RadzenTreeItem { Value = value };
#pragma warning restore BL0005
    }

    /// <summary>Text that shows which key was asked for.</summary>
    private sealed class MarkerText : Microsoft.Extensions.Localization.IStringLocalizer<ZauberCMS.Core.Localization.ZauberText>
    {
        public static readonly MarkerText Instance = new();

        public Microsoft.Extensions.Localization.LocalizedString this[string name] => new(name, $"[{name}]");

        public Microsoft.Extensions.Localization.LocalizedString this[string name, params object[] arguments] =>
            new(name, $"[{name}:{string.Join(",", arguments)}]");

        public IEnumerable<Microsoft.Extensions.Localization.LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }

    private sealed class FakeNavigation : NavigationManager
    {
        public FakeNavigation() => Initialize("http://localhost/", "http://localhost/admin");
    }

    // A site's own item, written before Group existed: it names no part
    private sealed class SiteMenu : ITreeContextMenu
    {
        public List<string> Sections => ["section"];
        public List<string> TreeAlias => [];
        public string Text(TreeItemContextMenuEventArgs args) => "Mine";
        public string Icon(TreeItemContextMenuEventArgs args) => "bolt";
        public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;
        public bool CanShowContextMenu(TreeItemContextMenuEventArgs args) => true;

        public Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e,
            NavigationManager navigationManager, ContextMenuService contextMenuService, IModalService modalService) =>
            Task.CompletedTask;

        public int SortOrder => 0;
    }

    private sealed class PlainMenu(string name, int sortOrder, ContextMenuGroup? group = null) : ITreeContextMenu
    {
        public string Name => name;
        public List<string> Sections => ["section"];
        public List<string> TreeAlias => [];
        public string Text(TreeItemContextMenuEventArgs args) => name;
        public string Icon(TreeItemContextMenuEventArgs args) => "bolt";
        public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;
        public bool CanShowContextMenu(TreeItemContextMenuEventArgs args) => true;

        public Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e,
            NavigationManager navigationManager, ContextMenuService contextMenuService, IModalService modalService) =>
            Task.CompletedTask;

        public int SortOrder => sortOrder;
        ContextMenuGroup ITreeContextMenu.Group => group ?? ContextMenuGroup.General;
    }

    private sealed class PlainGroupAction : ISectionNavGroupAction
    {
        public string Text => "Mine";
        public string Icon => "bolt";
        public string IconColor => string.Empty;
        public string SectionNavGroupAlias => "group";
        public int SortOrder => 0;

        public Task ContextMenuAction(MenuItemEventArgs e, NavigationManager navigationManager,
            ContextMenuService contextMenuService, IModalService modalService) => Task.CompletedTask;
    }
}
