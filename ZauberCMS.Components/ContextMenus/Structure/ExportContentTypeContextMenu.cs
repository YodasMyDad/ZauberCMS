using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Radzen;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Sections.Interfaces;

namespace ZauberCMS.Components.ContextMenus.Structure;

/// <summary>
/// Exports a content type, element type or composition (not a folder) as <c>{alias}.json</c>, downloaded at once with
/// no dialog and no toast (UI redesign R5.18, mock-ups <c>types/t36-a</c>, <c>shell/b03-a</c>; RV-39, Umbraco's
/// document type Export entity action). The file is <see cref="IContentService.ExportContentTypeAsync"/>'s package
/// without content, which Import… on a Structure caption reads. After Move…, before the separator.
/// </summary>
public class ExportContentTypeContextMenu(IContentService contentService, IBackOfficeAccessService backOfficeAccess,
    AuthenticationStateProvider authenticationStateProvider, IJSRuntime jsRuntime, NotificationService notificationService,
    ILogger<ExportContentTypeContextMenu> logger, IStringLocalizer<ZauberText> text) : ITreeContextMenu
{
    private const string ScriptPath = "./_content/ZauberCMS.Components/js/admin-download.js";

    public List<string> Sections { get; } = [];

    public List<string> TreeAlias { get; } =
    [
        Constants.Sections.Trees.StructureContentTypeTree, Constants.Sections.Trees.StructureElementTypeTree,
        Constants.Sections.Trees.StructureCompositionsTree
    ];

    public string Text(TreeItemContextMenuEventArgs args) => text["contextMenus_export"];

    public string Icon(TreeItemContextMenuEventArgs args) => "download";

    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;

    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args) => args.Value is ContentType { IsFolder: false };

    public async Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e,
        NavigationManager navigationManager, ContextMenuService contextMenuService, IModalService modalService)
    {
        contextMenuService.Close();
        if (args.Value is not ContentType { IsFolder: false } type || string.IsNullOrWhiteSpace(type.Alias))
        {
            return;
        }

        // The caller checks access, not the service (Roadmap D27): a plugin page may show the Structure trees' items
        var user = (await authenticationStateProvider.GetAuthenticationStateAsync()).User;
        if (!await backOfficeAccess.CanOpenSectionAsync(user, Constants.Sections.StructureSection))
        {
            notificationService.ToastError(text["general_actionFailed"], text["structure_cannotExportContentType"]);
            return;
        }

        try
        {
            var json = await contentService.ExportContentTypeAsync(type.Alias);
            if (json == null)
            {
                // Gone since the tree was drawn (deleted, or its alias changed)
                notificationService.ToastError(text["general_actionFailed"], text["structure_typeNotLoaded"]);
                return;
            }

            await using var script = await jsRuntime.InvokeAsync<IJSObjectReference>("import", ScriptPath);
            await script.InvokeVoidAsync("downloadText", $"{type.Alias}.json", json, "application/json");
        }
        catch (Exception exception) when (exception is JSDisconnectedException or TaskCanceledException)
        {
            // The browser has gone: there is nobody to give the file to. One that would not take it (a JSException)
            // goes to the menu, which says "Action failed" (s12-g)
            logger.LogDebug(exception, "Exporting the content type {Alias}: the browser went before its file", type.Alias);
        }
    }

    // After Move… (-98), before the separator (shell/b03-a)
    public int SortOrder => -97;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Organise;
}
