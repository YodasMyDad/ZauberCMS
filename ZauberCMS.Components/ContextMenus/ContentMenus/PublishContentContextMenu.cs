using System.Security.Claims;
using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Mapping;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Sections.Interfaces;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Services;
using ZauberCMS.Core.Shared.Validation;

namespace ZauberCMS.Components.ContextMenus.ContentMenus;

/// <summary>
/// Publishes a page from its node's "…" and the page's Actions (Roadmap R2.7; Umbraco's document Publish), as the
/// editor's "Save and publish" does with what is stored: the saved draft when there is one, else the page. Offered on
/// a page that is not published as stored (never published, or with a saved draft). See
/// <see cref="ContentPublishing"/> for the checks and the save.
/// </summary>
public class PublishContentContextMenu(IContentService contentService, IBackOfficeAccessService backOfficeAccess,
    AuthenticationStateProvider authenticationStateProvider, ValidateService<Content> validateService,
    NotificationService notificationService, AppState appState, IStringLocalizer<ZauberText> text) : ITreeContextMenu
{
    public List<string> Sections => [Constants.Sections.ContentSection];
    public List<string> TreeAlias { get; } = [];
    public string Text(TreeItemContextMenuEventArgs args) => text["contextMenus_publish"];
    public string Icon(TreeItemContextMenuEventArgs args) => "publish";
    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;

    // A page, not a block, not in the recycle bin, with something to publish
    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args) =>
        args.Value is Content { IsNestedContent: false, Deleted: false } content &&
        (!content.Published || content.UnpublishedContentId != null || content.UnpublishedContent != null);

    public Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e,
        NavigationManager navigationManager, ContextMenuService contextMenuService, IModalService modalService)
    {
        contextMenuService.Close();
        return args.Value is Content content
            ? ContentPublishing.PublishAsync(content.Id, contentService, backOfficeAccess,
                authenticationStateProvider, validateService, notificationService, appState, text)
            : Task.CompletedTask;
    }

    // First in its part, as Umbraco's Publish (weight 600) comes before Unpublish and Culture and hostnames
    public int SortOrder => 30;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.General;
}

/// <summary>
/// Unpublishes a page from its node's "…" and the page's Actions (Roadmap R2.7; Umbraco's document Unpublish), as the
/// editor's Unpublish does: the stored page, with no field validation (ZA-902). Offered on a published page; neutral,
/// not destructive: it can be undone (guide §6.8). See <see cref="ContentPublishing"/>.
/// </summary>
public class UnpublishContentContextMenu(IContentPublishingService publishing, IBackOfficeAccessService backOfficeAccess,
    AuthenticationStateProvider authenticationStateProvider, NotificationService notificationService, AppState appState,
    IStringLocalizer<ZauberText> text) : ITreeContextMenu
{
    public List<string> Sections => [Constants.Sections.ContentSection];
    public List<string> TreeAlias { get; } = [];
    public string Text(TreeItemContextMenuEventArgs args) => text["contextMenus_unpublish"];
    public string Icon(TreeItemContextMenuEventArgs args) => "unpublished";
    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;

    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args) =>
        args.Value is Content { IsNestedContent: false, Deleted: false, Published: true };

    public Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e,
        NavigationManager navigationManager, ContextMenuService contextMenuService, IModalService modalService)
    {
        contextMenuService.Close();
        return args.Value is Content content
            ? ContentPublishing.UnpublishAsync(content.Id,
                text["contextMenus_contentUnpublished", content.Name ?? string.Empty], publishing, backOfficeAccess,
                authenticationStateProvider, notificationService, appState, text)
            : Task.CompletedTask;
    }

    public int SortOrder => 35;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.General;
}

/// <summary>
/// The tree's Publish and Unpublish (Roadmap R2.7), for a page as it is stored; the editor's Unpublish takes the same
/// path. Services do no authorisation (D27), so each checks first that the signed-in user may open Content
/// (<see cref="IBackOfficeAccessService"/>), as the editor's page is open only to them. Publish loads the page as the
/// editor does (its saved draft's values over it), runs the same validators (<see cref="ValidateService{T}"/>) and saves
/// it with <see cref="IContentService.SaveContentAsync"/> (its blocks' drafts are published with it,
/// Docs/BlockListEditor.md §4), which writes the audit row and the version. Unpublish is
/// <see cref="IContentPublishingService.UnpublishContentAsync"/>: the stored page's published state alone, with no
/// field validation (ZA-902). Each raises the editor's event (<see cref="AppState.NotifyContentSaved"/>), so the trees
/// and an open editor reload. The outcome is a notification.
/// </summary>
internal static class ContentPublishing
{
    /// <summary>Publishes the page <paramref name="contentId"/>; false when it was refused, not found or not saved (the
    /// notification says why).</summary>
    public static async Task<bool> PublishAsync(Guid contentId, IContentService contentService,
        IBackOfficeAccessService backOfficeAccess, AuthenticationStateProvider authenticationStateProvider,
        ValidateService<Content> validateService, NotificationService notificationService, AppState appState,
        IStringLocalizer<ZauberText> text)
    {
        var user = await ContentSectionUserAsync(backOfficeAccess, authenticationStateProvider, notificationService,
            text);
        if (user == null)
        {
            return false;
        }

        var content = await contentService.GetContentAsync(new GetContentParameters
        {
            Id = contentId, IncludeUnpublished = true, IncludeUnpublishedContent = true, Cached = false
        });
        if (content == null || content.Deleted || content.IsNestedContent)
        {
            notificationService.ToastError(text["contextMenus_unableToLoadContent"]);
            return false;
        }

        if (content.UnpublishedContent != null)
        {
            // The draft's values, as the editor shows and saves them; tree position, language and dates stay the
            // live ones (ZA-047)
            content.UnpublishedContent.JsonContent.MapDraftTo(content);
            content.PropertyData = content.UnpublishedContent.JsonContent.PropertyData;
        }

        content.Published = true;
        if (!await validateService.CanSave(content))
        {
            return false;
        }

        // Its blocks too, every one its values reach, as the editor's save checks them (UI redesign R4.18)
        var result = await contentService.SaveContentAsync(new SaveContentParameters
        {
            Content = content, ValidateBlocks = true
        });
        if (!result.Success)
        {
            if (result.Messages.Exists(m => m.MessageType == ResultMessageType.Error &&
                                            ValidationFields.TryParseBlockPropertyValue(m.Field, out _, out _)))
            {
                // A block's problem names a field only the page's editor shows: where to fix it, in "Not saved"
                notificationService.ToastError(text["shared_saveRefused"], text["content_blockProblemsOnPage"]);
                return false;
            }

            notificationService.ToastMessages(result.Messages, text);
            return false;
        }

        notificationService.ToastSuccess(text["contextMenus_contentPublished", content.Name ?? string.Empty]);
        await appState.NotifyContentSaved(result.Entity ?? content, user.GetUserName() ?? string.Empty);
        return true;
    }

    /// <summary>
    /// Takes the stored page <paramref name="contentId"/> off the site (ZA-902): nothing an editor has open is saved and
    /// no field is validated; a save hook can still refuse it. <paramref name="unpublishedText"/> is the success
    /// notification ("'Home' unpublished", the page named as the caller shows it). False when it was refused or not
    /// found (the notification says why).
    /// </summary>
    public static async Task<bool> UnpublishAsync(Guid contentId, string unpublishedText,
        IContentPublishingService publishing, IBackOfficeAccessService backOfficeAccess,
        AuthenticationStateProvider authenticationStateProvider, NotificationService notificationService,
        AppState appState, IStringLocalizer<ZauberText> text)
    {
        var user = await ContentSectionUserAsync(backOfficeAccess, authenticationStateProvider, notificationService,
            text);
        if (user == null)
        {
            return false;
        }

        var result = await publishing.UnpublishContentAsync(new UnpublishContentParameters { ContentId = contentId });
        notificationService.ToastResult(result, unpublishedText, text);
        if (!result.Success || result.Entity == null)
        {
            return false;
        }

        await appState.NotifyContentSaved(result.Entity, user.GetUserName() ?? string.Empty);
        return true;
    }

    // The signed-in user when they may open the Content section, else null with the notification that says so
    private static async Task<ClaimsPrincipal?> ContentSectionUserAsync(IBackOfficeAccessService backOfficeAccess,
        AuthenticationStateProvider authenticationStateProvider, NotificationService notificationService,
        IStringLocalizer<ZauberText> text)
    {
        var user = (await authenticationStateProvider.GetAuthenticationStateAsync()).User;
        if (await backOfficeAccess.CanOpenSectionAsync(user, Constants.Sections.ContentSection))
        {
            return user;
        }

        notificationService.ToastError(text["general_actionFailed"], text["contextMenus_noContentAccess"]);
        return null;
    }
}
