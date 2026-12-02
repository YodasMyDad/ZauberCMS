using Blazored.Modal;
using Blazored.Modal.Services;
using Microsoft.Extensions.Localization;
using ZauberCMS.Components.Admin.MediaSection.Dialogs;
using ZauberCMS.Components.Editors;
using ZauberCMS.Core;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Media.Models;

namespace ZauberCMS.Components.Admin.MediaSection;

/// <summary>
/// The Media section's create panels (UI redesign R6.4; guide §7.8; RV-40, RV-41; mock-ups media/g06-a, g06-c, g06-d),
/// one way to open each from every place that offers it: a folder's "…" and "+", the section header's "…" and "+",
/// the folder view's Create folder ▾ and the old <c>/createmedia</c> addresses (<see cref="Address"/>). Each is a side
/// panel titled as the opener's label, with "In {folder}" or "At the top level" under it.
/// </summary>
internal static class MediaPanels
{
    /// <summary>The query that opens a panel on a folder's page or the Media start (<see cref="Address"/>).</summary>
    public const string PanelQuery = "panel";

    /// <summary><see cref="PanelQuery"/>'s value for the upload panel.</summary>
    public const string UploadPanel = "upload";

    /// <summary><see cref="PanelQuery"/>'s value for the Create folder panel.</summary>
    public const string CreateFolderPanel = "createfolder";

    /// <summary>
    /// Opens the panel a page's address asks for (<see cref="PanelQuery"/>) over that page: the upload (titled Upload
    /// media in a folder, Create media at the top level) or Create folder. True when one was opened.
    /// </summary>
    public static bool OpenAsked(IModalService modals, IStringLocalizer<ZauberText> text, string? panel, Media? folder)
    {
        switch (panel)
        {
            case UploadPanel:
                Upload(modals, text, folder, folder == null ? text["media_createMedia"] : text["contextMenus_uploadMedia"]);
                return true;
            case CreateFolderPanel:
                CreateFolder(modals, text, folder);
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// The address of a folder's page (or the Media start) that opens <paramref name="panel"/> over it: where the old
    /// <c>/createmedia</c> pages' addresses go (R6.4; they are public <c>Urls</c> constants, so they keep working).
    /// </summary>
    public static string Address(Guid? folderId, string panel) => folderId == null
        ? $"{Urls.AdminMediaBaseUrl}?{PanelQuery}={panel}"
        : $"{Urls.AdminMediaFolder}/{folderId}?{PanelQuery}={panel}";

    /// <summary>Where the new item goes, the panel's sub line: "In Hackney", or "At the top level".</summary>
    public static string Where(IStringLocalizer<ZauberText> text, Media? folder) =>
        folder == null ? text["media_atTopLevel"] : text["media_inFolder", folder.Name ?? string.Empty];

    /// <summary>Create folder (g06-a): one Name row, Cancel and Create folder.</summary>
    public static IModalReference CreateFolder(IModalService modals, IStringLocalizer<ZauberText> text, Media? folder)
    {
        var parameters = new Dictionary<string, object>();
        if (folder != null)
        {
            parameters.Add(nameof(CreateMediaFolderPanel.ParentId), folder.Id);
        }

        return modals.OpenSidePanel<CreateMediaFolderPanel>(text["media_createFolder"], Where(text, folder), "create_new_folder",
            parameters);
    }

    /// <summary>
    /// Upload media (a folder's) or Create media (the top level's), one panel (g06-c, g06-d; RV-40: the media type comes
    /// from the file, so Umbraco's type step is skipped): the drop zone, uploading on drop, and Close.
    /// </summary>
    public static IModalReference Upload(IModalService modals, IStringLocalizer<ZauberText> text, Media? folder, string title)
    {
        var parameters = new Dictionary<string, object>
        {
            { nameof(MultipleMediaUpload.ShowFolder), false },
            { nameof(MultipleMediaUpload.ShowClose), true },
            // Under the panel's h2 title
            { nameof(MultipleMediaUpload.QueueHeadingLevel), 3 }
        };
        if (folder != null)
        {
            parameters.Add(nameof(MultipleMediaUpload.ParentId), folder.Id);
        }

        return modals.OpenSidePanel<MultipleMediaUpload>(title, Where(text, folder), "upload_file", parameters);
    }
}
