using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Core;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Languages.Models;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.ContextMenus.SettingsMenus;

/// <summary>"Create…" on the Languages node of the Settings tree: the Languages page with its Create panel open.</summary>
public class CreateLanguageContextMenu(IStringLocalizer<ZauberText> text) : ITreeContextMenu
{
    public List<string> Sections { get; } = [];
    public List<string> TreeAlias { get; } = [Constants.Sections.Trees.SettingsLanguagesTree];
    public string Text(TreeItemContextMenuEventArgs args) => text["contextMenus_createMenu"];

    public string Icon(TreeItemContextMenuEventArgs args) => "add";

    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;

    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args)
    {
        if (args.Value is TreeStub treeStub)
        {
            if (treeStub.StubType == typeof(Language))
            {
                return true;   
            }
        }
        return false;
    }

    // The Languages page opens its own Create panel (?create=true), so its list shows the new language once saved:
    // made from here in place, the open list was not reloaded (ZA-TBD, R2.15)
    public Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e, NavigationManager navigationManager,
        ContextMenuService contextMenuService, IModalService modalService)
    {
        contextMenuService.Close();
        navigationManager.NavigateTo(navigationManager.ToSiteUrl(SettingsCreateUrls.CreateLanguage));
        return Task.CompletedTask;
    }

    public int SortOrder => -90;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Create;
}