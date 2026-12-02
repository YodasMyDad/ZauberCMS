using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.ContextMenus.MediaRecycleBinMenus;
using ZauberCMS.Components.Shared;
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
/// Empty recycle bin, one way for the bin page's header button and the bin root's tree menu items (UI redesign R3.22,
/// RV-28; mock-up <c>admin/p08-n</c>): our confirm, "Empty recycle bin?" with what goes and a red "Empty recycle bin"
/// (Umbraco's <c>empty-recycle-bin.collection-action.ts</c>: <c>umbConfirmModal</c>, danger, the same label), then
/// everything in the bin deleted for good and said in a toast. An empty bin says so and asks nothing.
/// </summary>
internal static class RecycleBinEmpty
{
    private const int MaxUsages = 50;

    /// <summary>The confirm both bins ask with: the title, <paramref name="text"/>, and the red verb (p08-n).</summary>
    private static AdminConfirmOptions Confirm(IStringLocalizer<ZauberText> l, string text) => new()
    {
        Title = l["contextMenus_emptyRecycleBinTitle"],
        Text = text,
        ConfirmText = l["contextMenus_emptyRecycleBin"],
        Danger = true,
        Icon = "delete_forever"
    };

    /// <summary>
    /// Deletes every page in the content recycle bin for good, with what is below each, once confirmed. True when
    /// something was deleted. <paramref name="emptying"/> is told once the confirm says yes, before the deletes (the
    /// bin page's button shows them running, ZA-966).
    /// </summary>
    public static async Task<bool> EmptyContentAsync(IContentService contentService,
        IMembershipService membershipService, DialogService dialogService, NotificationService notificationService,
        AppState appState, IStringLocalizer<ZauberText> text, Action? emptying = null)
    {
        // Every item at the top of the bin, collected before deleting anything (it stopped at 1000 rows before).
        // Deleting an item also deletes the recycled items and blocks below it, so only these are deleted here.
        var topLevelItems = new List<Guid>();
        TreeLevel<ContentItem> level;
        do
        {
            level = await contentService.GetContentTreeLevelAsync(new ContentTreeLevelParameters
            {
                InRecycleBin = true,
                Skip = topLevelItems.Count,
                Take = 500
            });
            topLevelItems.AddRange(level.Items.Select(x => x.Id));
        } while (level.HasMore && level.Items.Count > 0);

        if (topLevelItems.Count == 0)
        {
            // Nothing was deleted: it says the bin is empty, as the media bin's does (ZA-780: "Recycle bin emptied")
            notificationService.ToastInfo(text["contextMenus_recycleBinIsEmpty"]);
            return false;
        }

        // The count chooses the sentence's form: "the 1 items" read wrong (ZA-305, D170)
        if (!await dialogService.ConfirmAsync(Confirm(text,
                text.Plural("contextMenus_deleteAllContentConfirm", topLevelItems.Count).Value)))
        {
            return false;
        }

        emptying?.Invoke();

        var currentUser = await membershipService.GetCurrentUser();
        var successCount = 0;
        var errorCount = 0;
        foreach (var contentId in topLevelItems)
        {
            var result = await contentService.DeleteContentAsync(new DeleteContentParameters { ContentId = contentId });
            if (result.Success)
            {
                successCount++;
            }
            else
            {
                errorCount++;
            }
        }

        // One change for the whole bin, after every delete
        await appState.NotifyContentChanged(null, currentUser?.Name ?? "Unknown");

        if (errorCount == 0)
        {
            // What happened to what, the count as its one sentence (UI guide §6.7, ZA-781)
            notificationService.ToastSuccess(text["contextMenus_recycleBinEmptied"],
                text.Plural("contextMenus_recycleBinItemsDeleted", successCount));
        }
        else
        {
            // Nothing deleted is an error, not "partly emptied" (ZA-328)
            notificationService.Toast(successCount == 0 ? NotificationSeverity.Error : NotificationSeverity.Warning,
                successCount == 0 ? text["contextMenus_recycleBinNotEmptied"] : text["contextMenus_recycleBinPartlyEmptied"],
                text.Plural("contextMenus_recycleBinItemsPartlyDeleted", successCount,
                    text.Plural("contextMenus_recycleBinItemsFailed", errorCount).Value));
        }

        return successCount > 0;
    }

    /// <summary>
    /// Deletes everything in the media recycle bin for good, with the files, once confirmed; the confirm says which
    /// pages and members still use any of it. True when the bin was emptied. <paramref name="emptying"/> is told once
    /// the confirm says yes (ZA-966).
    /// </summary>
    public static async Task<bool> EmptyMediaAsync(IMediaService mediaService, DialogService dialogService,
        NotificationService notificationService, IStringLocalizer<ZauberText> text, Action? emptying = null)
    {
        // Only the count is needed here; the usage check looks at every binned item on the server
        var binned = await mediaService.QueryMediaAsync(new QueryMediaParameters
        {
            WhereClause = x => x.Deleted,
            IncludeDeleted = true,
            AmountPerPage = 1
        });
        var count = binned.TotalItems;
        if (count == 0)
        {
            notificationService.ToastInfo(text["contextMenus_recycleBinIsEmpty"]);
            return false;
        }

        var usages = await mediaService.GetMediaUsageAsync(new GetMediaUsageParameters
        {
            AllInRecycleBin = true,
            IncludeDescendants = false,
            Max = MaxUsages
        });
        // The count chooses the sentence's form: "all 1 items" read wrong (ZA-305, D170)
        var usage = MediaUsageText.Describe(usages, MaxUsages, text);
        if (!await dialogService.ConfirmAsync(Confirm(text,
                text.Plural("contextMenus_emptyMediaRecycleBinConfirm", count, usage).Value)))
        {
            return false;
        }

        emptying?.Invoke();

        // The service raises the media events, so the bin's page, its link and the trees refresh
        var result = await mediaService.EmptyMediaRecycleBinAsync(new EmptyMediaRecycleBinParameters());
        if (result.Success)
        {
            notificationService.ToastSuccess(text.Plural("contextMenus_mediaRecycleBinEmptied", result.Entity ?? 0));
        }

        if (!result.Success || result.Messages.Count != 0)
        {
            notificationService.ToastMessages(result.Messages, text);
        }

        return result.Success;
    }
}
