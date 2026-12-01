using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.Admin.ContentSection;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Localization;

namespace ZauberCMS.Components.ContextMenus.ContentMenus;

/// <summary>
/// Create… on a page, and its "+" (R3.16, C08; mock-ups <c>workspace/c08-a</c>, <c>c08-c</c>): the Create panel of the
/// types allowed under it, or the editor at once when one is (<see cref="ContentCreate"/>). Offered on every saved page,
/// as Umbraco offers Create on every document; it was only on published ones (RV-170).
/// </summary>
public class CreateContentContextMenu(IContentService contentService, IStringLocalizer<ZauberText> text) : ITreeContextMenu
{
    public List<string> Sections => [Constants.Sections.ContentSection];
    public List<string> TreeAlias { get; } = [];
    public string Text(TreeItemContextMenuEventArgs args) => text["contextMenus_createMenu"];
    public string Icon(TreeItemContextMenuEventArgs args) => "add";
    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;
    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args) => args.Value is Content { Deleted: false };

    public Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e, NavigationManager navigationManager,
        ContextMenuService contextMenuService, IModalService modalService)
    {
        var content = (Content)args.Value!;
        contextMenuService.Close();
        return ContentCreate.StartAsync(modalService, navigationManager, contentService, text, content.Id, content.Name);
    }

    public int SortOrder => -100;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Create;
}
