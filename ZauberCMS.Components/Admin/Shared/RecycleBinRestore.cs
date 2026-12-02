using Blazored.Modal.Services;
using Microsoft.Extensions.Localization;
using ZauberCMS.Components.Admin.Shared.Dialogs;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Shared.Models;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Components.Admin.Shared;

/// <summary>
/// Where a Restore puts an item (ZP-262, Roadmap D470): back where it was (<see cref="Original"/>), or, when the page
/// or folder it was in is in the recycle bin or gone, the place the editor chose: <see cref="ParentId"/>, null for the
/// top level.
/// </summary>
internal sealed record RestorePlace(bool ChangeParent, Guid? ParentId)
{
    /// <summary>Back where it was.</summary>
    public static readonly RestorePlace Original = new(false, null);
}

/// <summary>
/// A page's Restore, one way for the content recycle bin's tree menu and the page's own recycle-bin notice (ZA-524,
/// Roadmap D421), and for both bins the question where to put an item whose parent is still in the bin or gone
/// (ZP-262, D470). Media has the service's <c>RestoreMediaAsync</c>.
/// </summary>
internal static class RecycleBinRestore
{
    /// <summary>
    /// Takes the page out of the recycle bin with what went there with it (a URL taken in the meantime gets a suffix),
    /// and tells every open admin it changed; to <paramref name="place"/> when it is another one (its pages' paths with
    /// it). Null when the page is not stored; a page already live (restored by someone else, or with a page above it)
    /// is a success with nothing saved.
    /// </summary>
    internal static async Task<HandlerResult<ContentItem>?> RestoreContentAsync(IContentService contentService,
        IMembershipService membershipService, AppState appState, Guid contentId, RestorePlace? place = null)
    {
        var dbContent = await contentService.GetContentAsync(new GetContentParameters
            { Id = contentId, IncludeChildren = true, IncludeUnpublished = true, IncludeDeleted = true });
        if (dbContent is null)
        {
            return null;
        }

        if (!dbContent.Deleted)
        {
            return new HandlerResult<ContentItem> { Success = true, Entity = dbContent };
        }

        var currentUser = await membershipService.GetCurrentUser();
        dbContent.Deleted = false;
        if (place is { ChangeParent: true })
        {
            // The save checks the place is live and not below the page, and gives the pages below their new paths
            dbContent.ParentId = place.ParentId;
            dbContent.IsRootContent = place.ParentId == null;
        }

        var saveResult = await contentService.SaveContentAsync(new SaveContentParameters { Content = dbContent, ExcludePropertyData = true });
        if (saveResult.Success)
        {
            await appState.NotifyContentChanged(dbContent, currentUser?.Name ?? "Unknown");
        }

        return saveResult;
    }

    /// <summary>
    /// Where to restore a page: <see cref="RestorePlace.Original"/> while the page it was in is live (or it was a root
    /// page, or it is not binned or not stored: the restore says so); else the editor chooses in a side panel
    /// (<see cref="RestoreToPlace"/>, the top level only when its type is allowed at the root, the pages whose type
    /// doesn't allow it greyed out, ZA-916). Null: the panel was closed without a choice.
    /// </summary>
    internal static async Task<RestorePlace?> ChooseContentPlaceAsync(IContentService contentService,
        IModalService modalService, IStringLocalizer<ZauberText> text, Guid contentId)
    {
        var item = await contentService.GetContentAsync(new GetContentParameters
            { Id = contentId, IncludeUnpublished = true, IncludeDeleted = true });
        if (item is not { Deleted: true, ParentId: { } parentId })
        {
            return RestorePlace.Original;
        }

        var parent = await contentService.GetContentAsync(new GetContentParameters
            { Id = parentId, IncludeUnpublished = true, IncludeDeleted = true });
        if (parent is { Deleted: false })
        {
            return RestorePlace.Original;
        }

        var type = await contentService.GetContentTypeAsync(new GetContentTypeParameters { Id = item.ContentTypeId });
        return await AskAsync(modalService, text, item.Name, parent?.Name, isMedia: false, type?.AllowAtRoot ?? false,
            page: item);
    }

    /// <summary>
    /// Where to restore a media item: <see cref="RestorePlace.Original"/> while the folder it was in is live (or it
    /// was at the top level, or it is not binned or not stored: the restore says so); else the editor chooses a live
    /// folder or the top level in a side panel (<see cref="RestoreToPlace"/>). Null: the panel was closed without a
    /// choice.
    /// </summary>
    internal static async Task<RestorePlace?> ChooseMediaPlaceAsync(IMediaService mediaService,
        IModalService modalService, IStringLocalizer<ZauberText> text, Guid mediaId)
    {
        var item = await mediaService.GetMediaAsync(new GetMediaParameters { Id = mediaId, IncludeDeleted = true });
        if (item is not { Deleted: true, ParentId: { } parentId })
        {
            return RestorePlace.Original;
        }

        var parent = await mediaService.GetMediaAsync(new GetMediaParameters { Id = parentId, IncludeDeleted = true });
        if (parent is { Deleted: false })
        {
            return RestorePlace.Original;
        }

        return await AskAsync(modalService, text, item.Name, parent?.Name, isMedia: true, allowTopLevel: true);
    }

    /// <summary>The media restore's parameters for <paramref name="place"/>.</summary>
    internal static RestoreMediaParameters MediaParameters(Guid mediaId, RestorePlace place) => new()
        { MediaId = mediaId, ChangeParent = place.ChangeParent, ParentId = place.ParentId };

    private static async Task<RestorePlace?> AskAsync(IModalService modalService, IStringLocalizer<ZauberText> text,
        string? itemName, string? parentName, bool isMedia, bool allowTopLevel, ContentItem? page = null)
    {
        var parameters = new Dictionary<string, object>
        {
            { nameof(RestoreToPlace.ItemName), itemName ?? string.Empty },
            { nameof(RestoreToPlace.IsMedia), isMedia },
            { nameof(RestoreToPlace.AllowTopLevel), allowTopLevel }
        };
        if (parentName != null)
        {
            parameters.Add(nameof(RestoreToPlace.ParentName), parentName);
        }

        if (page != null)
        {
            parameters.Add(nameof(RestoreToPlace.Page), page);
        }

        // The panel's title with Restore's icon (p08-b)
        var panel = modalService.OpenSidePanel<RestoreToPlace>(text["shared_restoreTitle", itemName ?? string.Empty],
            subtitle: null, icon: "settings_backup_restore", parameters);
        var result = await panel.Result;
        return result is { Confirmed: true, Data: Guid chosen }
            ? new RestorePlace(true, chosen == Guid.Empty ? null : chosen)
            : null;
    }
}
