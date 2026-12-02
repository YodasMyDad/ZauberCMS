using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.Admin.MediaSection.Dialogs;
using ZauberCMS.Core;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Shared.Interfaces;

namespace ZauberCMS.Components.ContextMenus.MediaMenus;

/// <summary>
/// Move… on a media item's "…" (UI redesign R6.4; mock-ups media/g07-a, g07-b): the Move panel, titled "Move" with the
/// item under it, which moves the item itself when Move is pressed (<see cref="MoveMedia"/>).
/// </summary>
public class MoveMediaContextMenu(IStringLocalizer<ZauberText> text) : ITreeContextMenu
{
    public List<string> Sections => [Constants.Sections.MediaSection];
    public List<string> TreeAlias => [];
    public string Text(TreeItemContextMenuEventArgs args) => text["contextMenus_moveMenu"];
    public string Icon(TreeItemContextMenuEventArgs args) => "drive_file_move";
    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;
    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args) => args.Value is Media;

    public async Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e, NavigationManager navigationManager,
        ContextMenuService contextMenuService, IModalService modalService)
    {
        contextMenuService.Close();
        var media = (Media)args.Value!;
        var parameters = new Dictionary<string, object>
        {
            { nameof(MoveMedia.Item), media }
        };

        // The panel moves it and says so; the tree and the pages follow the change it raises
        await modalService.OpenSidePanel<MoveMedia>(text["general_move"], media.Name, "drive_file_move", parameters).Result;
    }

    public int SortOrder => -98;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Organise;
}
