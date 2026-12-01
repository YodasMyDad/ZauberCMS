using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.Admin.ContentSection.Dialogs;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;

namespace ZauberCMS.Components.ContextMenus.ContentMenus;

/// <summary>
/// Public access… on a page (R3.16, C11, RV-29; mock-ups <c>workspace/c11-a</c>, <c>c11-b</c>): the Public access panel,
/// which saves and says so. Offered on every saved page, as Umbraco offers Public access on every document; it was only
/// on published pages with a view (RV-170): a page with no view still holds the pages below it, which follow its access.
/// </summary>
public class RestrictAccessContextMenu(IStringLocalizer<ZauberText> text) : ITreeContextMenu
{
    public List<string> Sections => [Constants.Sections.ContentSection];
    public List<string> TreeAlias => [];
    public string Text(TreeItemContextMenuEventArgs args) => text["contextMenus_publicAccessMenu"];

    public string Icon(TreeItemContextMenuEventArgs args) => "lock";

    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;

    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args) => args.Value is Content { Deleted: false };

    public async Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e,
        NavigationManager navigationManager,
        ContextMenuService contextMenuService, IModalService modalService)
    {
        contextMenuService.Close();
        var content = (Content)args.Value!;
        var parameters = new Dictionary<string, object> { { nameof(RestrictAccess.ContentId), content.Id } };

        // Titled as the action, the page under it (c11-a); the panel saves and says so
        await modalService.OpenSidePanel<RestrictAccess>(text["contextMenus_publicAccess"], content.Name, "lock", parameters).Result;
    }

    public int SortOrder => 50;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.General;
}
