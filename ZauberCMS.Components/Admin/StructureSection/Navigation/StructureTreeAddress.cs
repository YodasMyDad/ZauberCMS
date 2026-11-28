using ZauberCMS.Components.Trees;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Shared;

namespace ZauberCMS.Components.Admin.StructureSection.Navigation;

/// <summary>
/// The content type a Structure tree selects for the page shown (ZA-369, Roadmap D262): the content type, element type
/// or composition the address edits, when it is of the tree's kind, with the folders above it opened.
/// </summary>
internal static class StructureTreeAddress
{
    // Folders nest a few levels at most; a loop in stored parents stops here
    private const int MaxDepth = 32;

    /// <summary>Whether <paramref name="type"/> is listed by the Content Types tree.</summary>
    public static bool IsContentType(ContentType type) => !type.IsElementType && !type.IsComposition;

    /// <summary>Whether <paramref name="type"/> is listed by the Element Types tree.</summary>
    public static bool IsElementType(ContentType type) => type.IsElementType && !type.IsComposition;

    /// <summary>Whether <paramref name="type"/> is listed by the Compositions tree.</summary>
    public static bool IsComposition(ContentType type) => type.IsComposition && !type.IsElementType;

    /// <summary>
    /// The type shown at <paramref name="path"/> when the tree lists it (<paramref name="isTreesKind"/>), else null;
    /// <paramref name="selected"/> is returned without a query when it is the one. The folders above a type read
    /// for the address are marked open in <paramref name="treeState"/>.
    /// </summary>
    public static async Task<ContentType?> ShownAsync(IContentService contentService, TreeState treeState, string path,
        object? selected, Func<ContentType, bool> isTreesKind, Func<bool> isCurrent)
    {
        var id = TreeAddressFollower.IdAfter(path, Urls.AdminStructureUpdateContentType);
        if (id == null)
        {
            return null;
        }

        if (selected is ContentType known && known.Id == id)
        {
            return known;
        }

        var type = await contentService.GetContentTypeAsync(new GetContentTypeParameters { Id = id.Value });
        if (type == null || !isTreesKind(type) || !isCurrent())
        {
            return null;
        }

        var parentId = type.ParentId;
        for (var depth = 0; parentId is { } folderId && depth < MaxDepth; depth++)
        {
            treeState.NodeExpanded(folderId);
            var folder = await contentService.GetContentTypeAsync(new GetContentTypeParameters { Id = folderId });
            parentId = folder?.ParentId;
        }

        return isCurrent() ? type : null;
    }
}
