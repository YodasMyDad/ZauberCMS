using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.Admin.ContentSection;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Sections.Interfaces;

namespace ZauberCMS.Components.ContextMenus.SectionNavGroups;

/// <summary>
/// Create content… at the top level: the Content section's "+", its header's menu and the empty tree's action (R3.16,
/// C08; mock-ups <c>workspace/c08-b</c>, <c>c08-c</c>): the Create panel of the types allowed at the root, or the editor
/// at once when one is (<see cref="ContentCreate"/>).
/// </summary>
public class CreateContentNavMenu(IContentService contentService, IStringLocalizer<ZauberText> text) : ISectionNavGroupAction
{
    public string Text => text["contextMenus_createContent"];
    public string Icon => "add";
    public string IconColor => string.Empty;
    public string SectionNavGroupAlias => Constants.Sections.SectionNavGroups.ContentNavGroup;
    public int SortOrder => -100;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Create;

    public Task ContextMenuAction(MenuItemEventArgs e, NavigationManager navigationManager, ContextMenuService contextMenuService,
        IModalService modalService)
    {
        contextMenuService.Close();
        return ContentCreate.StartAsync(modalService, navigationManager, contentService, text, null, null);
    }
}
