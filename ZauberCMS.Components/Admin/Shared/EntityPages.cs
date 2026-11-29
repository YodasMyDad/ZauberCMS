using ZauberCMS.Core;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Parameters;
using ContentItem = ZauberCMS.Core.Content.Models.Content;
using MediaItem = ZauberCMS.Core.Media.Models.Media;

namespace ZauberCMS.Components.Admin.Shared;

/// <summary>What a page's Actions menu acts on: the item as its tree gives it (<c>args.Value</c>), its name, the
/// section whose items it is offered (none for an item in a recycle bin) and the tree whose items it is offered.</summary>
internal sealed record EntityActionsTarget(object Item, string? Name, string? Section, string TreeAlias);

/// <summary>
/// Where a content or media page goes when its item has gone to the recycle bin or been deleted, whatever did it (the
/// page's Actions, the tree): the parent's page while the parent is live, else the section's start (Roadmap D223), as
/// Umbraco's delete dialogs send the open editor to the parent.
/// </summary>
internal static class EntityPages
{
    /// <summary>The parent page (<paramref name="parentId"/>) while it is live, else the Content section.</summary>
    public static async Task<string> ContentPageAfterDeleteAsync(IContentService contentService, Guid? parentId)
    {
        if (parentId is { } id &&
            await contentService.GetContentAsync(new GetContentParameters { Id = id, IncludeUnpublished = true }) != null)
        {
            return $"{Urls.AdminUpdateContent}/{id}";
        }

        return Urls.AdminContentBaseUrl;
    }

    /// <summary>The parent folder's page (<paramref name="parentId"/>) while it is live, else the Media section.</summary>
    public static async Task<string> MediaPageAfterDeleteAsync(IMediaService mediaService, Guid? parentId)
    {
        if (parentId is { } id && await mediaService.GetMediaAsync(new GetMediaParameters { Id = id }) != null)
        {
            return $"{Urls.AdminMediaFolder}/{id}";
        }

        return Urls.AdminMediaBaseUrl;
    }

    /// <summary>
    /// Whether a content page leaves after a delete of <paramref name="deleted"/> (null: the recycle bin was
    /// emptied): its item, read again (<paramref name="itemNow"/>), is gone, or went to the recycle bin with this delete
    /// (the delete was of it, or of a page above it that took it along: the pages binned together share one
    /// <c>DateUpdated</c>, the stamp Restore uses). A page in the bin, which the bin's tree opens, stays when another
    /// item goes to the bin, a page above it included (ZA-376).
    /// </summary>
    public static bool ContentPageLeaves(Guid itemId, ContentItem? itemNow, ContentItem? deleted)
    {
        if (itemNow == null)
        {
            return true;
        }

        return itemNow.Deleted && deleted != null &&
               (deleted.Id == itemId ||
                (itemNow.Path.Contains(deleted.Id) && SameStamp(itemNow.DateUpdated, deleted.DateUpdated)));
    }

    // The event carries the stamp as it was set, the read as the database keeps it (PostgreSQL to the microsecond)
    private static bool SameStamp(DateTime stored, DateTime set) =>
        Math.Abs((stored - set).Ticks) < TimeSpan.TicksPerMillisecond;

    /// <summary>
    /// Whether a delete of <paramref name="deleted"/> can concern the page of <paramref name="itemId"/> at
    /// <paramref name="itemPath"/> (its ancestors and itself, as last loaded): it is the page, a page above it, or the
    /// bin was emptied (null). The page reads its item again only then, so a delete elsewhere costs nothing on every
    /// open page.
    /// </summary>
    public static bool DeleteConcerns(Guid itemId, IReadOnlyCollection<Guid>? itemPath, ContentItem? deleted) =>
        deleted == null || deleted.Id == itemId || itemPath == null || itemPath.Contains(deleted.Id);

    /// <summary>Whether a change was made by another user than the one signed in (<paramref name="me"/>), as the
    /// events name them; a change with no user (a job) is nobody's.</summary>
    public static bool ByAnotherUser(string? username, string? me) =>
        !string.IsNullOrEmpty(username) && !string.Equals(username, me, StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether a media page leaves after a delete: its item, read again (<paramref name="itemNow"/>), is gone
    /// or in the recycle bin (the media pages are for live media; the bin's tree opens no page).</summary>
    public static bool MediaPageLeaves(MediaItem? itemNow) => itemNow is not { Deleted: false };

    /// <summary>
    /// Whether a media item's page leaves after a delete of <paramref name="deleted"/> (null: the recycle bin was
    /// emptied), as <see cref="ContentPageLeaves"/> decides for a page: its item, read again, is gone, or went to the
    /// recycle bin with this delete (of it, or of a folder above it: media binned together share one
    /// <c>DateUpdated</c>). An item already in the bin, which its page shows read-only (Roadmap D421), stays when another
    /// item is deleted; it left on every delete anywhere.
    /// </summary>
    public static bool MediaPageLeaves(Guid itemId, MediaItem? itemNow, MediaItem? deleted)
    {
        if (itemNow == null)
        {
            return true;
        }

        return itemNow.Deleted && deleted != null &&
               (deleted.Id == itemId ||
                (itemNow.Path.Contains(deleted.Id) && SameStamp(itemNow.DateUpdated, deleted.DateUpdated)));
    }
}
