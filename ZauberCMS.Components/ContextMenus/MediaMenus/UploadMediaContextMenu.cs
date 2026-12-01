using Blazored.Modal;
using Blazored.Modal.Services;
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
    
    private IModalReference? UpdateMediaModal { get; set; }
    
    public Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e, NavigationManager navigationManager,
        ContextMenuService contextMenuService, IModalService modalService)
    {
        var media = (Media)args.Value!;
        var uploadParams = new Dictionary<string, object>
        {
            { nameof(MultipleMediaUpload.ParentId), media.Id },
            // The panel is the upload: Cancel beside Save closes it (D465)
            { nameof(MultipleMediaUpload.ShowCancel), true },
            {
                nameof(MultipleMediaUpload.ValueChanged),
                EventCallback.Factory.Create<List<Media>>(this, OnUploadMedia)
            }
        };
        contextMenuService.Close();
        UpdateMediaModal = modalService?.OpenSidePanel<MultipleMediaUpload>(text["contextMenus_uploadMedia"], uploadParams);
        return Task.CompletedTask;
    }
    
    private void OnUploadMedia(List<Media> value)
    {
        UpdateMediaModal?.Close();
    }
    
    public int SortOrder => -99;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Create;
}