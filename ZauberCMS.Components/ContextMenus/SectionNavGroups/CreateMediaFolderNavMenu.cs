using Blazored.Modal.Services;
using ZauberCMS.Components.Admin.MediaSection;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Core;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Sections.Interfaces;
using ZauberCMS.Core.Extensions;

namespace ZauberCMS.Components.ContextMenus.SectionNavGroups;

public class CreateMediaFolderNavMenu(IStringLocalizer<ZauberText> text) : ISectionNavGroupAction
{
    public string Text => text["contextMenus_createFolderMenu"];
    public string Icon => "folder";
    public string IconColor => string.Empty;
    public string SectionNavGroupAlias => Constants.Sections.SectionNavGroups.MediaNavGroup;
    public int SortOrder => -100;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Create;

    public Task ContextMenuAction(MenuItemEventArgs e, NavigationManager navigationManager, ContextMenuService contextMenuService,
        IModalService modalService)
    {
        // The Create folder panel at the top level (R6.4, mock-up media/g06-a), where the old page was
        contextMenuService.Close();
        MediaPanels.CreateFolder(modalService, text, null);
        return Task.CompletedTask;
    }
}