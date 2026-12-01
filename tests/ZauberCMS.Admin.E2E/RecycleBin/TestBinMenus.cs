using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Radzen;
using ZauberCMS.Components.ContextMenus;
using ZauberCMS.Core;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Admin.E2E.RecycleBin;

/// <summary>
/// A plugin's tree context menus for the content recycle bin (Roadmap R3.22, RV-200): discovered from the test site's
/// entry assembly as a site's or plugin's would be, nothing registered. Shown only while <see cref="Enabled"/>, which
/// the plugin tests set (they run alone, in <c>TreeDataChangesCollection</c>), so no other test sees them.
/// </summary>
public static class TestBinMenus
{
    private static volatile bool _enabled;

    /// <summary>Whether the items show.</summary>
    public static bool Enabled
    {
        get => _enabled;
        set => _enabled = value;
    }

    /// <summary>The row item's text.</summary>
    public const string RowText = "Archive copy";

    /// <summary>The bin root item's text.</summary>
    public const string RootText = "Export the bin";
}

/// <summary>A plugin's item on a page in the content recycle bin: the bin's tree gave it a <see cref="TreeBranch"/>.</summary>
public sealed class TestBinRowMenu(NotificationService notifications) : ITreeContextMenu
{
    public List<string> Sections { get; } = [];
    public List<string> TreeAlias { get; } = [Constants.Sections.Trees.RecycleBinTree];
    public string Text(TreeItemContextMenuEventArgs args) => TestBinMenus.RowText;
    public string Icon(TreeItemContextMenuEventArgs args) => "archive";
    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;
    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args) => TestBinMenus.Enabled && args.Value is TreeBranch;
    public int SortOrder => 0;

    public Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e, NavigationManager navigationManager,
        ContextMenuService contextMenuService, IModalService modalService)
    {
        contextMenuService.Close();
        if (args.Value is TreeBranch branch)
        {
            notifications.ToastInfo($"{TestBinMenus.RowText}: {branch.Name}", branch.Id.ToString("D"));
        }

        return Task.CompletedTask;
    }
}

/// <summary>A plugin's item on the content recycle bin's top-level node (a <see cref="TreeStub"/> with the bin root's
/// id): the bin page's header shows it in an "Actions" menu.</summary>
public sealed class TestBinRootMenu(NotificationService notifications) : ITreeContextMenu
{
    public List<string> Sections { get; } = [];
    public List<string> TreeAlias { get; } = [Constants.Sections.Trees.RecycleBinTree];
    public string Text(TreeItemContextMenuEventArgs args) => TestBinMenus.RootText;
    public string Icon(TreeItemContextMenuEventArgs args) => "download";
    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;

    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args) =>
        TestBinMenus.Enabled && args.Value is TreeStub stub && stub.Id == Constants.Guids.RecycleBinRootId;

    public int SortOrder => 0;

    public Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e, NavigationManager navigationManager,
        ContextMenuService contextMenuService, IModalService modalService)
    {
        contextMenuService.Close();
        notifications.ToastInfo(TestBinMenus.RootText, (args.Value as TreeStub)?.Name);
        return Task.CompletedTask;
    }
}
