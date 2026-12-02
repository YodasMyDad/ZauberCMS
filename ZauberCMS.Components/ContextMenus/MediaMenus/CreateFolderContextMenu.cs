using Blazored.Modal;
using Blazored.Modal.Services;
using ZauberCMS.Components.Admin.MediaSection;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.Admin.MediaSection.Dialogs;
using ZauberCMS.Core;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Media.Models;

namespace ZauberCMS.Components.ContextMenus.MediaMenus;

public class CreateFolderContextMenu(IStringLocalizer<ZauberText> text) : ITreeContextMenu
{
    public List<string> Sections => [Constants.Sections.MediaSection];
    public List<string> TreeAlias { get; } = [];
    public string Text(TreeItemContextMenuEventArgs args) => text["contextMenus_createFolderMenu"];
    public string Icon(TreeItemContextMenuEventArgs args) => "folder";
    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;
    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args)
    {
        return args.Value is Media { MediaType: MediaType.Folder };
    }

    // The Create folder panel (R6.4, mock-up media/g06-a): "In {folder}" under its title, one Name row
    public Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e, NavigationManager navigationManager,
        ContextMenuService contextMenuService, IModalService modalService)
    {
        contextMenuService.Close();
        MediaPanels.CreateFolder(modalService, text, (Media)args.Value!);
        return Task.CompletedTask;
    }

    public int SortOrder => -100;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Create;
}