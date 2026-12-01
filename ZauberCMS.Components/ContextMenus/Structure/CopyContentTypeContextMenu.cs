using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Extensions;

namespace ZauberCMS.Components.ContextMenus.Structure;

public class CopyContentTypeContextMenu(IStringLocalizer<ZauberText> text) : ITreeContextMenu
{
    public List<string> Sections { get; } = [];
    public List<string> TreeAlias { get; } = [Constants.Sections.Trees.StructureContentTypeTree, Constants.Sections.Trees.StructureElementTypeTree, Constants.Sections.Trees.StructureCompositionsTree];
    public string Text(TreeItemContextMenuEventArgs args) => text["contextMenus_copyMenu"];

    public string Icon(TreeItemContextMenuEventArgs args) => "content_copy";

    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;

    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args)
    {
        if (args.Value is ContentType contentType)
        {
            return !contentType.IsFolder;
        }

        return false;
    }

    public Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e, NavigationManager navigationManager,
        ContextMenuService contextMenuService, IModalService modalService)
    {
        if (args.Value is not ContentType branch)
        {
            return Task.CompletedTask;
        }

        contextMenuService.Close();
        navigationManager.NavigateTo(navigationManager.ToSiteUrl($"{Urls.AdminStructureCopyContentType}/{branch.Id}"));
        return Task.CompletedTask;
    }

    public int SortOrder => -99;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Organise;
}