using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.Admin.StructureSection;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Sections.Interfaces;

namespace ZauberCMS.Components.ContextMenus.Structure;

/// <summary>
/// Create folder… on a Structure folder's "…" (UI redesign R5.7, mock-up <c>types/t30-d</c>): the Create folder panel in
/// that folder. Only for a user who may open Structure, asked as it opens and again at the save (ZA-1281).
/// </summary>
public class CreateContentTypeFolderContextMenu(IStringLocalizer<ZauberText> text, IBackOfficeAccessService backOfficeAccess,
    AuthenticationStateProvider authenticationStateProvider, NotificationService notificationService) : ITreeContextMenu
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


    public async Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e, NavigationManager navigationManager,
        ContextMenuService contextMenuService, IModalService modalService)
    {
        if (args.Value is not ContentType contentType)
        {
            return;
        }

        contextMenuService.Close();
        // The caller checks access, not the service (Roadmap D27): a plugin page may show the Structure trees' items
        var user = (await authenticationStateProvider.GetAuthenticationStateAsync()).User;
        if (!await backOfficeAccess.CanOpenSectionAsync(user, Constants.Sections.StructureSection))
        {
            notificationService.ToastError(text["general_actionFailed"], text["structure_cannotCreateTypeFolder"]);
            return;
        }

        // The Create folder panel in this folder (R5.7, mock-up types/t30-d), where the folder page opened
        StructurePanels.CreateFolder(modalService, text, contentType);
    }

    public int SortOrder => -99;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Create;
}