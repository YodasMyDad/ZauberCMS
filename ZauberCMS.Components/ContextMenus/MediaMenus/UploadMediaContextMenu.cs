using Blazored.Modal;
using Blazored.Modal.Services;
using ZauberCMS.Components.Admin.MediaSection;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.Editors;
using ZauberCMS.Core;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Media.Models;

namespace ZauberCMS.Components.ContextMenus.MediaMenus;

public class UploadMediaContextMenu(IStringLocalizer<ZauberText> text) : ITreeContextMenu
{
    public List<string> Sections => [Constants.Sections.MediaSection];
    public List<string> TreeAlias { get; } = [];
    public string Text(TreeItemContextMenuEventArgs args) => text["contextMenus_uploadMediaMenu"];
    public string Icon(TreeItemContextMenuEventArgs args) => "upload_file";
    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;
    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args)
    {
        return args.Value is Media { MediaType: MediaType.Folder };
    }
    
    // The upload panel (R6.2, R6.4, mock-up media/g06-c): "In {folder}" under its title; files upload on drop, Close only
    public Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e, NavigationManager navigationManager,
        ContextMenuService contextMenuService, IModalService modalService)
    {
        contextMenuService.Close();
        MediaPanels.Upload(modalService, text, (Media)args.Value!, text["contextMenus_uploadMedia"]);
        return Task.CompletedTask;
    }
    
    public int SortOrder => -99;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Create;
}