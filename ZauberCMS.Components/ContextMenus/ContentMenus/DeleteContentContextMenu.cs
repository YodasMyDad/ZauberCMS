using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;

namespace ZauberCMS.Components.ContextMenus.ContentMenus;

/// <summary>Moves a page (with everything below it) to the recycle bin.</summary>
public class DeleteContentContextMenu(IContentService contentService, DialogService confirmService, NotificationService notificationService, IStringLocalizer<ZauberText> text) : ITreeContextMenu
{
    public List<string> Sections => [Constants.Sections.ContentSection];
    public List<string> TreeAlias { get; } = [];
    public string Text(TreeItemContextMenuEventArgs args) => text["contextMenus_moveToRecycleBin"];

    public string Icon(TreeItemContextMenuEventArgs args) => "delete";

    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;
    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args)
    {
        return args.Value is Content;
    }

    public async Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e, NavigationManager navigationManager,
        ContextMenuService contextMenuService, IModalService modalService)
    {
        var content = (Content)args.Value!;
        var dbContent = await contentService.GetContentAsync(new GetContentParameters { Id = content.Id, IncludeChildren = true, IncludeUnpublished = true, Cached = false});
        // Confirm dialogue, say if there are children, and confirm then delete all
        var hasChildren = dbContent!.Children.Count != 0;
        var message = hasChildren
            ? text["contextMenus_moveContentWithChildrenToRecycleBinConfirm"].Value
            : text["contextMenus_moveContentToRecycleBinConfirm"].Value;
        var delete = await confirmService.Confirm(message, text["contextMenus_moveToRecycleBin"], new ConfirmOptions { OkButtonText = text["general_yes"], CancelButtonText = text["general_no"] });
        if (delete == true)
        {
            var result = await contentService.DeleteContentAsync(new DeleteContentParameters {ContentId = dbContent.Id, MoveToRecycleBin = true});
            notificationService.Notify(new NotificationMessage { 
                Severity = result.Success ? NotificationSeverity.Success : NotificationSeverity.Error, 
                Summary = result.Success ? text["general_success"] : text["general_error"], 
                Detail = result.Messages.MessagesAsString(), Duration = 4000 });
            // The service raises the content events (ZA-378: this menu raised the change a second time, so every tree
            // in every admin reloaded twice)
        }
    }

    public int SortOrder => 150;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Destructive;
}