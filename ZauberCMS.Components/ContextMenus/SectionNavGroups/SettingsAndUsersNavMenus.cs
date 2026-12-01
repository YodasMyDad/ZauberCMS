using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.ContextMenus.SettingsMenus;
using ZauberCMS.Core;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Sections.Interfaces;

namespace ZauberCMS.Components.ContextMenus.SectionNavGroups;

/// <summary>
/// "Create role…" on the Users section's header (Roadmap R2.15, AD-2; Umbraco's user groups root has Create): the new
/// role's page.
/// </summary>
public class CreateRoleNavMenu(IStringLocalizer<ZauberText> text) : ISectionNavGroupAction
{
    public string Text => text["contextMenus_createRoleMenu"];
    public string Icon => "add";
    public string IconColor => string.Empty;
    public string SectionNavGroupAlias => Constants.Sections.SectionNavGroups.UsersNavGroup;
    public int SortOrder => -100;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Create;

    public Task ContextMenuAction(MenuItemEventArgs e, NavigationManager navigationManager,
        ContextMenuService contextMenuService, IModalService modalService)
    {
        contextMenuService.Close();
        navigationManager.NavigateTo(navigationManager.ToSiteUrl(Urls.AdminUsersAddRole));
        return Task.CompletedTask;
    }
}

/// <summary>
/// "Create language…" on the Settings section's Languages caption (Roadmap R2.15, AD-2; Umbraco's Languages root has
/// Create): the Languages page with its Create panel open.
/// </summary>
public class CreateLanguageNavMenu(IStringLocalizer<ZauberText> text) : ISectionNavGroupAction
{
    public string Text => text["contextMenus_createLanguageMenu"];
    public string Icon => "add";
    public string IconColor => string.Empty;
    public string SectionNavGroupAlias => Constants.Sections.SectionNavGroups.SettingsLanguagesNavGroup;
    public int SortOrder => -100;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Create;

    public Task ContextMenuAction(MenuItemEventArgs e, NavigationManager navigationManager,
        ContextMenuService contextMenuService, IModalService modalService)
    {
        contextMenuService.Close();
        navigationManager.NavigateTo(navigationManager.ToSiteUrl(SettingsCreateUrls.CreateLanguage));
        return Task.CompletedTask;
    }
}

/// <summary>
/// "Create dictionary item…" on the Settings section's Languages caption (Roadmap R2.15; Umbraco's Dictionary root has
/// Create): the Dictionary page with its Create panel open.
/// </summary>
public class CreateDictionaryItemNavMenu(IStringLocalizer<ZauberText> text) : ISectionNavGroupAction
{
    public string Text => text["contextMenus_createDictionaryItemMenu"];
    public string Icon => "add";
    public string IconColor => string.Empty;
    public string SectionNavGroupAlias => Constants.Sections.SectionNavGroups.SettingsLanguagesNavGroup;
    public int SortOrder => -90;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Create;

    public Task ContextMenuAction(MenuItemEventArgs e, NavigationManager navigationManager,
        ContextMenuService contextMenuService, IModalService modalService)
    {
        contextMenuService.Close();
        navigationManager.NavigateTo(navigationManager.ToSiteUrl(SettingsCreateUrls.CreateDictionaryItem));
        return Task.CompletedTask;
    }
}
