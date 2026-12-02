using Blazored.Modal;
using Blazored.Modal.Services;
using Microsoft.Extensions.Localization;
using ZauberCMS.Components.Admin.StructureSection.Dialogs;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;

namespace ZauberCMS.Components.Admin.StructureSection;

/// <summary>
/// The Structure section's create panels (UI redesign R5.7; guide §7.10; RV-39, RV-402; mock-up types/t30-d), one way
/// to open each from every place that offers it: Create folder from a folder's "…" and from each tree caption's "…"
/// and "+" (Content types, Element types, Compositions). Each is a side panel titled as the opener's label, with "in
/// {place}" under it. The <c>/createfolder</c> addresses (public <c>Urls</c> constants) still open the folder page.
/// </summary>
internal static class StructurePanels
{
    /// <summary>
    /// Create folder (t30-d): one Name row, Cancel and Create folder. <paramref name="parent"/> is the folder it goes
    /// in (its tree from its kind); none: the top level of the tree <paramref name="elementTypes"/> and
    /// <paramref name="compositions"/> say (neither: Content types).
    /// </summary>
    public static IModalReference CreateFolder(IModalService modals, IStringLocalizer<ZauberText> text, ContentType? parent,
        bool elementTypes = false, bool compositions = false)
    {
        if (parent != null)
        {
            elementTypes = parent.IsElementType;
            compositions = parent.IsComposition;
        }

        var place = parent?.Name is { Length: > 0 } name ? name : TreeName(text, elementTypes, compositions);
        var parameters = new Dictionary<string, object>
        {
            { nameof(CreateTypeFolderPanel.PlaceName), place },
            { nameof(CreateTypeFolderPanel.IsElementType), elementTypes },
            { nameof(CreateTypeFolderPanel.IsComposition), compositions }
        };
        if (parent != null)
        {
            parameters.Add(nameof(CreateTypeFolderPanel.ParentId), parent.Id);
        }

        return modals.OpenSidePanel<CreateTypeFolderPanel>(text["structure_createFolder"], text["structure_createFolderIn", place],
            "create_new_folder", parameters);
    }

    // The tree's caption, as the sidebar names it
    private static string TreeName(IStringLocalizer<ZauberText> text, bool elementTypes, bool compositions) =>
        compositions ? text["sections_compositionsGroup"]
        : elementTypes ? text["sections_elementTypesGroup"]
        : text["sections_contentTypesGroup"];
}
