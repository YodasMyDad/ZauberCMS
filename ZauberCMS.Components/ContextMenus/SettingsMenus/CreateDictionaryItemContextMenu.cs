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

/// <summary>
/// "Create dictionary item…" on the Dictionary node of the Settings tree (Roadmap R2.15; Umbraco's Dictionary root has
/// Create): the Dictionary page with its Create panel open, so its list shows the new item once it is saved.
/// </summary>
public class CreateDictionaryItemContextMenu(IStringLocalizer<ZauberText> text) : ITreeContextMenu
{
    public List<string> Sections { get; } = [];
    public List<string> TreeAlias { get; } = [Constants.Sections.Trees.SettingsLanguagesTree];
    public string Text(TreeItemContextMenuEventArgs args) => text["contextMenus_createDictionaryItemMenu"];
    public string Icon(TreeItemContextMenuEventArgs args) => "add";
    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;

    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args) =>
        args.Value is TreeStub { StubType: var type } && type == typeof(LanguageDictionary);

    public Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e,
        NavigationManager navigationManager, ContextMenuService contextMenuService, IModalService modalService)
    {
        contextMenuService.Close();
        navigationManager.NavigateTo(navigationManager.ToSiteUrl(SettingsCreateUrls.CreateDictionaryItem));
        return Task.CompletedTask;
    }

    public int SortOrder => -100;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Create;
}

/// <summary>
/// The Settings pages that open their Create panel as they open (<c>?create=true</c>): the tree's and the Languages
/// caption's Create items go there, so the page's list shows what was made (Roadmap R2.15).
/// </summary>
internal static class SettingsCreateUrls
{
    /// <summary>The query parameter the Languages and Dictionary pages read.</summary>
    public const string CreateParameter = "create";

    public const string CreateLanguage = Urls.AdminSettingsLanguages + "?" + CreateParameter + "=true";

    public const string CreateDictionaryItem = Urls.AdminSettingsLanguageDictionaries + "?" + CreateParameter + "=true";
}
