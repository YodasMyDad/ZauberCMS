using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.Admin.ContentSection.Dialogs;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;

namespace ZauberCMS.Components.ContextMenus.ContentMenus;

/// <summary>
/// Move… on a page (R3.16, RV-29; mock-ups <c>workspace/c10-b</c>, <c>c10-f</c>): the Move panel, which moves only when
/// Move is pressed and says so. Offered on every saved page, as Umbraco offers Move on every document; it was only on
/// published ones (RV-170).
/// </summary>
public class MoveContentContextMenu(IStringLocalizer<ZauberText> text) : ITreeContextMenu
{
    public List<string> Sections => [Constants.Sections.ContentSection];
    public List<string> TreeAlias => [];
    public string Text(TreeItemContextMenuEventArgs args) => text["contextMenus_moveMenu"];

    public string Icon(TreeItemContextMenuEventArgs args) => "drive_file_move";

    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;

    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args) => args.Value is Content { Deleted: false };

    public async Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e, NavigationManager navigationManager,
        ContextMenuService contextMenuService, IModalService modalService)
    {
        contextMenuService.Close();
        var content = (Content)args.Value!;
        var parameters = new Dictionary<string, object> { { nameof(MoveContent.Item), content } };

        // Titled by its verb, the page under it (c10-b); the panel moves and says so
        await modalService.OpenSidePanel<MoveContent>(text["general_move"], content.Name, "drive_file_move", parameters).Result;
    }

    public int SortOrder => -98;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Organise;
}
