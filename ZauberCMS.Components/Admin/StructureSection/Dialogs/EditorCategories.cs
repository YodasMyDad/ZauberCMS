using Microsoft.Extensions.Localization;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Localization;

namespace ZauberCMS.Components.Admin.StructureSection.Dialogs;

/// <summary>
/// The group an editor is listed under in the type editor's editor picker (UI redesign R5.14, Lee's B10; RV-10):
/// <see cref="IContentProperty.Category"/>, a built-in group's name in the admin's language, or a plugin's own group
/// as it is written. An editor with no category is in Common. The picker groups by this name, so a plugin's group
/// written as a built-in one is shown ("Rich content") joins it.
/// </summary>
internal static class EditorCategories
{
    /// <summary>The group of an editor that does not say (<see cref="IContentProperty.Category"/>'s default).</summary>
    public const string Common = "Common";

    /// <summary>The name of the group <paramref name="editor"/> is listed under, as the picker shows it.</summary>
    public static string NameOf(IContentProperty editor, IStringLocalizer<ZauberText> text)
    {
        var category = string.IsNullOrWhiteSpace(editor.Category) ? Common : editor.Category.Trim();

        // The built-in groups, by the id an editor gives (any case), in the admin's language (Editors.resx)
        return category.ToUpperInvariant() switch
        {
            "COMMON" => text["editors_categoryCommon"].Value,
            "LISTS" => text["editors_categoryLists"].Value,
            "MEDIA" => text["editors_categoryMedia"].Value,
            "PICKERS" => text["editors_categoryPickers"].Value,
            "RICHCONTENT" => text["editors_categoryRichContent"].Value,
            "STRUCTURE" => text["editors_categoryStructure"].Value,
            _ => category
        };
    }
}
