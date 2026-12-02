using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.Admin.StructureSection.Dialogs;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Sections.Interfaces;
using ZauberCMS.Core.Shared;

namespace ZauberCMS.Components.ContextMenus.Structure;

/// <summary>
/// Moves a type or folder to the top level or a folder of its own tree (UI redesign R5.16, mock-up <c>types/t31-a</c>;
/// RV-39): the Move panel lists folders only and moves when Move is pressed, saying so. Only for a user who may open
/// Structure, asked as it opens and again at the move (ZA-1281).
/// </summary>
public class MoveContentTypeContextMenu(IStringLocalizer<ZauberText> text, IBackOfficeAccessService backOfficeAccess,
    AuthenticationStateProvider authenticationStateProvider, NotificationService notificationService) : ITreeContextMenu
{
    public List<string> Sections { get; } = [];

    public List<string> TreeAlias { get; } =
        [Constants.Sections.Trees.StructureContentTypeTree, Constants.Sections.Trees.StructureElementTypeTree, Constants.Sections.Trees.StructureCompositionsTree];

    public string Text(TreeItemContextMenuEventArgs args) => text["contextMenus_moveMenu"];

    public string Icon(TreeItemContextMenuEventArgs args) => "drive_file_move";

    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;

    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args)
    {
        return args.Value is ContentType;
    }

    public async Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e,
        NavigationManager navigationManager,
        ContextMenuService contextMenuService,
        IModalService modalService)
    {
        contextMenuService.Close();
        if (args.Value is not ContentType item)
        {
            return;
        }

        // The caller checks access, not the service (Roadmap D27): a plugin page may show the Structure trees' items
        var user = (await authenticationStateProvider.GetAuthenticationStateAsync()).User;
        if (!await backOfficeAccess.CanOpenSectionAsync(user, Constants.Sections.StructureSection))
        {
            notificationService.ToastError(text["general_actionFailed"], text["structure_cannotMoveContentType"]);
            return;
        }

        // The panel moves it, says so and reloads the trees (AppState); its title is the verb, the item under it
        var parameters = new Dictionary<string, object>
        {
            { nameof(MoveContentType.Item), item },
            { nameof(MoveContentType.IsElementType), item.IsElementType },
            { nameof(MoveContentType.IsComposition), item.IsComposition }
        };
        modalService.OpenSidePanel<MoveContentType>(text["general_move"], item.Name, "drive_file_move", parameters);
    }

    public int SortOrder => -98;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Organise;
}
