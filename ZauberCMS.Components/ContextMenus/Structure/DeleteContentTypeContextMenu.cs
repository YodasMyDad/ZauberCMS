using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Sections.Interfaces;
using ZauberCMS.Core.Shared;

namespace ZauberCMS.Components.ContextMenus.Structure;

/// <summary>
/// Deletes a content type, element type, composition or folder from the Structure trees and the type's page Actions
/// (ZP-280, Roadmap D473; Umbraco's document type entity actions include Delete). Asked first, naming it; the service
/// refuses a type pages or blocks use, a composition a type uses and a folder with types in it, and says why. The
/// type's open pages leave for its folder, else the section (D223).
/// </summary>
public class DeleteContentTypeContextMenu(IContentService contentService, IBackOfficeAccessService backOfficeAccess,
    AuthenticationStateProvider authenticationStateProvider, DialogService confirmService,
    NotificationService notificationService, AppState appState, IStringLocalizer<ZauberText> text) : ITreeContextMenu
{
    public List<string> Sections { get; } = [];

    public List<string> TreeAlias { get; } =
    [
        Constants.Sections.Trees.StructureContentTypeTree, Constants.Sections.Trees.StructureElementTypeTree,
        Constants.Sections.Trees.StructureCompositionsTree
    ];

    public string Text(TreeItemContextMenuEventArgs args) => text["general_delete"];

    public string Icon(TreeItemContextMenuEventArgs args) => "delete";

    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;

    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args) => args.Value is ContentType;

    public async Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e,
        NavigationManager navigationManager, ContextMenuService contextMenuService, IModalService modalService)
    {
        contextMenuService.Close();
        if (args.Value is not ContentType type)
        {
            return;
        }

        // The caller checks access, not the service (Roadmap D27): a plugin page may show the Structure trees' items
        var user = (await authenticationStateProvider.GetAuthenticationStateAsync()).User;
        var name = type.Name ?? string.Empty;
        if (!await backOfficeAccess.CanOpenSectionAsync(user, Constants.Sections.StructureSection))
        {
            // What did not happen to what, the reason as its text (UI guide §6.7, ZA-781)
            notificationService.ToastError(text["contextMenus_itemNotDeleted", name], text["structure_cannotDeleteContentType"]);
            return;
        }

        var confirmed = await confirmService.Confirm(
            type.IsFolder ? text["structure_deleteFolderConfirm", name] : text["structure_deleteContentTypeNamedConfirm", name],
            text["shared_deleteNamed", name],
            new ConfirmOptions { OkButtonText = text["general_delete"], CancelButtonText = text["general_cancel"] });
        if (confirmed != true)
        {
            return;
        }

        var result = await contentService.DeleteContentTypeAsync(new DeleteContentTypeParameters { ContentTypeId = type.Id });
        if (!result.Success)
        {
            notificationService.ToastMessages(result.Messages, text);
            return;
        }

        notificationService.ToastSuccess(text["contextMenus_itemDeleted", name]);
        // The trees reload and the type's open pages leave (ContentTypeEditor, D223)
        await appState.NotifyContentTypeDeleted(type, user.Identity?.Name ?? string.Empty);
    }

    public int SortOrder => 150;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Destructive;
}
