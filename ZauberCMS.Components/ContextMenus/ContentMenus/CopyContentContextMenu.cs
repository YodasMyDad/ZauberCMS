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
/// Copy… on a page (R3.16, RV-29; mock-up <c>workspace/c10-a</c>): the Copy panel, which copies and says so. Offered on
/// every saved page, as Umbraco offers Duplicate on every document; it was only on published ones (RV-170).
/// </summary>
public class CopyContentContextMenu(IStringLocalizer<ZauberText> text) : ITreeContextMenu
{
    public List<string> Sections => [Constants.Sections.ContentSection];
    public List<string> TreeAlias => [];
    public string Text(TreeItemContextMenuEventArgs args) => text["contextMenus_copyMenu"];

    public string Icon(TreeItemContextMenuEventArgs args) => "content_copy";

    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;

    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args) => args.Value is Content { Deleted: false };

    public async Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e, NavigationManager navigationManager,
        ContextMenuService contextMenuService, IModalService modalService)
    {
        contextMenuService.Close();
        var content = (Content)args.Value!;
        var parameters = new Dictionary<string, object>
        {
            { nameof(CopyContent.Content), content },
            { nameof(CopyContent.CopyContentCommand), new CopyContentParameters { ContentToCopy = content.Id } }
        };

        // Titled by its verb, the page under it (c10-a); the panel copies and says so
        await modalService.OpenSidePanel<CopyContent>(text["general_copy"], content.Name, "content_copy", parameters).Result;
    }

    public int SortOrder => -99;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Organise;
}
