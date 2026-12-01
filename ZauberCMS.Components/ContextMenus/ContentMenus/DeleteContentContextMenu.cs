using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.Shared;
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
        var dbContent = await contentService.GetContentAsync(new GetContentParameters { Id = content.Id, IncludeUnpublished = true, Cached = false});
        if (dbContent == null)
        {
            // Gone since the tree drew it (deleted in another admin): nothing to ask about
            return;
        }

        // Our confirm (R3.9, s12-a): the verb, not red, since the bin gives it back; one text with or without pages
        // below it (they go too), as Umbraco's trash confirm (recycle-bin/entity-action/trash/trash.action.ts)
        var delete = await confirmService.ConfirmAsync(new AdminConfirmOptions
        {
            Title = text["content_moveToRecycleBinConfirm", dbContent.Name ?? string.Empty],
            Text = text["content_moveToRecycleBinDetail"],
            ConfirmText = text["contextMenus_moveToRecycleBin"],
            Icon = "delete"
        });
        if (delete)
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