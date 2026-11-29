using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Shared.Models;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Components.Admin.Shared;

/// <summary>
/// A page's Restore, one way for the content recycle bin's tree menu and the page's own recycle-bin notice (ZA-524,
/// Roadmap D421). Media has the service's <c>RestoreMediaAsync</c>.
/// </summary>
internal static class RecycleBinRestore
{
    /// <summary>
    /// Takes the page out of the recycle bin with what went there with it (a URL taken in the meantime gets a suffix),
    /// and tells every open admin it changed. Null when the page is not stored; a page already live (restored by
    /// someone else, or with a page above it) is a success with nothing saved.
    /// </summary>
    internal static async Task<HandlerResult<ContentItem>?> RestoreContentAsync(IContentService contentService,
        IMembershipService membershipService, AppState appState, Guid contentId)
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
        var saveResult = await contentService.SaveContentAsync(new SaveContentParameters { Content = dbContent, ExcludePropertyData = true });
        if (saveResult.Success)
        {
            await appState.NotifyContentChanged(dbContent, currentUser?.Name ?? "Unknown");
        }

        return saveResult;
    }
}
