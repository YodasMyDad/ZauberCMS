using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.Admin.ContentSection.Dialogs;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Shared;

namespace ZauberCMS.Components.ContextMenus.ContentMenus;

public class CultureDomainsContentContextMenu(
    IContentService contentService,
    IMembershipService membershipService,
    NotificationService notificationService,
    AppState appState,
    IStringLocalizer<ZauberText> text) : ITreeContextMenu
{
    public List<string> Sections => [Constants.Sections.ContentSection];
    public List<string> TreeAlias { get; } = [];

    // One name on every page, as the approved menus and Umbraco's have it; the panel shows Domains for a root page only
    public string Text(TreeItemContextMenuEventArgs args) => text["contextMenus_cultureAndHostnamesMenu"];

    public string Icon(TreeItemContextMenuEventArgs args) => "language";

    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;

    // Every page, published or not, as Umbraco offers Culture and Hostnames on every document: a page not published yet
    // gets its language before it goes live, and a language a draft page has can be freed (Roadmap D430, ZA-582)
    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args) => args.Value is Content;

    public async Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e,
        NavigationManager navigationManager,
        ContextMenuService contextMenuService, IModalService modalService)
    {
        var content = (Content)args.Value!;
        // The dialog edits and saves this fresh copy, not the tree's object: the tree's copy can be stale (a stale
        // DateUpdated is refused as a concurrent edit) and must not be changed if the dialog is cancelled.
        var dbContent = await contentService.GetContentAsync(new GetContentParameters
            { Id = content.Id, IncludeUnpublished = true, Cached = false });
        contextMenuService.Close();
        if (dbContent is null)
        {
            notificationService.ShowErrorNotification(text["contextMenus_unableToLoadContent"]);
            return;
        }

        var currentUser = await membershipService.GetCurrentUser();
        // Titled as the menu item that opened it, with the page it edits (D207; it said "Domains & Culture", ZA-422)
        var languageDialog = modalService.OpenSidePanel<CultureDomains>(
            dbContent.IsRootContent
                ? text["contextMenus_cultureAndDomainsOf", dbContent.Name ?? string.Empty]
                : text["contextMenus_cultureOf", dbContent.Name ?? string.Empty],
            new Dictionary<string, object>
            {
                { "Content", dbContent }
            });
        var languageDialogResult = await languageDialog.Result;
        if (languageDialogResult is { Confirmed: true })
        {
            // The dialog has already saved the content and its domains; saving again here would be refused as a
            // concurrent edit (ZA-076).
            notificationService.ShowSuccessNotification(text["contextMenus_cultureUpdated"]);
            await appState.NotifyContentChanged(languageDialogResult.Data as Content ?? dbContent, currentUser?.Name ?? "Unknown");
        }
    }

    public int SortOrder => 60;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.General;
}