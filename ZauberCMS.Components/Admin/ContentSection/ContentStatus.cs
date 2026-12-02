using Microsoft.Extensions.Localization;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Localization;

namespace ZauberCMS.Components.Admin.ContentSection;

/// <summary>
/// A page's publication state (R8.2; shared by the list view, Content dashboard and Unpublished content panel):
/// read from <see cref="Content.Published"/> and <see cref="Content.UnpublishedContentId"/>, so the draft row itself
/// never needs to be loaded.
/// </summary>
internal static class ContentStatus
{
    public static string ToneClass(Content page) =>
        !page.Published ? "zauber-status-neutral"
        : page.UnpublishedContentId != null ? "zauber-status-warning"
        : "zauber-status-success";

    public static string Label(Content page, IStringLocalizer<ZauberText> text)
    {
        if (!page.Published)
        {
            return text["content_statusNotPublished"].Value;
        }

        return page.UnpublishedContentId != null
            ? text["content_containsUnpublishedChanges"].Value
            : text["content_statusPublished"].Value;
    }
}
