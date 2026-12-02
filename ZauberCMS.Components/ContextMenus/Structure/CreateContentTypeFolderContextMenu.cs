using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.Admin.StructureSection;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;

namespace ZauberCMS.Components.ContextMenus.Structure;

public class CreateContentTypeFolderContextMenu(IStringLocalizer<ZauberText> text) : ITreeContextMenu
{
    public List<string> Sections { get; } = [];
    public List<string> TreeAlias { get; } = [Constants.Sections.Trees.StructureContentTypeTree, Constants.Sections.Trees.StructureElementTypeTree, Constants.Sections.Trees.StructureCompositionsTree];
    public string Text(TreeItemContextMenuEventArgs args) => text["contextMenus_createFolderMenu"];

    public string Icon(TreeItemContextMenuEventArgs args) => "folder";

    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;

    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args)
    {
        if (args.Value is ContentType contentType)
        {
            return contentType.IsFolder;
        }
        return false;
    }


    public Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e, NavigationManager navigationManager,
        ContextMenuService contextMenuService, IModalService modalService)
    {
        if (args.Value is not ContentType contentType)
        {
            return Task.CompletedTask;
        }

        // The Create folder panel in this folder (R5.7, mock-up types/t30-d), where the folder page opened
        contextMenuService.Close();
        StructurePanels.CreateFolder(modalService, text, contentType);
        return Task.CompletedTask;
    }

    public int SortOrder => -99;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Create;
}