using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;

namespace ZauberCMS.Components.Admin.ContentSection;

/// <summary>
/// Where a page can go, and what can be created where (R3.16, RV-29): the rule the Copy and Move pickers grey places out
/// by, so a refusal comes before the button, and the content types the Create panel offers. A page type's allowed child
/// types decide; a type that names none allows every type, as Create has always offered (<c>ListContentTypes</c>); at
/// the top level a type must be allowed at the root. The content service refuses a move or copy by the same rule
/// (<see cref="ContentType.AllowsChildContentType"/>, ZA-842, RV-240), for a panel opened before the rules changed.
/// </summary>
internal static class ContentPlaces
{
    /// <summary>Whether a page of <paramref name="parentType"/> may hold a page of the type <paramref name="childTypeId"/>.</summary>
    public static bool AllowsChild(ContentType? parentType, Guid childTypeId) =>
        parentType?.AllowsChildContentType(childTypeId) ?? true;

    /// <summary>
    /// Whether <paramref name="page"/> can be copied or moved under <paramref name="place"/>: not into itself or a page
    /// below it (the server refuses a move below itself), and only where the place's type allows the page's type
    /// (Umbraco's document move greys out a parent whose type isn't an allowed parent).
    /// </summary>
    public static bool CanTake(Content place, Content page) =>
        place.Id != page.Id && !place.Path.Contains(page.Id) && AllowsChild(place.ContentType, page.ContentTypeId);

    /// <summary>
    /// The content types a page can be created as under <paramref name="parentId"/> (null: at the top level), by name:
    /// the types allowed at the root, or those the parent's type allows. Element types, compositions and folders never.
    /// </summary>
    public static async Task<List<ContentType>> CreatableTypesAsync(IContentService content, Guid? parentId)
    {
        var types = (await content.QueryContentTypesAsync(new QueryContentTypesParameters
        {
            AmountPerPage = int.MaxValue, RootOnly = parentId == null, OrderBy = GetContentTypesOrderBy.Name
        })).Items.ToList();
        if (parentId is not { } id)
        {
            return types;
        }

        var parent = await content.GetContentAsync(new GetContentParameters { Id = id, IncludeUnpublished = true });
        return types.Where(t => AllowsChild(parent?.ContentType, t.Id)).ToList();
    }
}
