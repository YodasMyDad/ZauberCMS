using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Data;

namespace ZauberCMS.Core.Content;

/// <summary>
/// Where a page may go (ZA-842, RV-240): under a page whose type allows the page's type
/// (<see cref="ContentType.AllowsChildContentType"/>: a type that names no allowed child types takes every type), and at
/// the top level only when the page's type is allowed at the root. A move (a save that changes a page's parent, the
/// bin's restore to another place included), a copy and a new page (ZA-915) keep it, whoever calls them, as Umbraco's
/// <c>ContentEditingServiceBase.TryGetAndValidateParentIdAsync</c> refuses a create, move or copy that is not allowed as
/// a child or at the root (<c>ContentEditingOperationStatus.NotAllowed</c>); the admin's Create panel offers only those
/// types and its Copy, Move and Restore pickers grey out the same places (<c>ContentPlaces</c>), so the editor meets this
/// only when the rules changed while a panel was open. No page goes under a page in the recycle bin (ZA-921, RV-250): it
/// would be live under one that is not, in neither the content tree nor the bin's page, as Umbraco's same check refuses
/// it first (<c>InTrash</c>); the bin's restore back under its binned parent is refused by the restore's own message
/// ("Restore the parent page first", ZA-048), as that is not a move.
/// </summary>
internal static class ContentPlaceRules
{
    /// <summary>
    /// Why the page <paramref name="pageName"/>, of the type <paramref name="pageTypeId"/>, can't go under
    /// <paramref name="parentId"/> (null: at the top level), in the reader's language; null when it can. A parent in the
    /// recycle bin refuses every page, before its type is asked. A parent or type that is not stored is not this rule's
    /// to refuse: it is left to the save.
    /// </summary>
    public static async Task<string?> RefusalAsync(IZauberDbContext dbContext, IStringLocalizer text, string? pageName,
        Guid pageTypeId, Guid? parentId, CancellationToken cancellationToken)
    {
        if (parentId is not { } id)
        {
            var allowedAtRoot = await dbContext.ContentTypes.AsNoTracking()
                .Where(t => t.Id == pageTypeId)
                .Select(t => (bool?)t.AllowAtRoot)
                .FirstOrDefaultAsync(cancellationToken);
            return allowedAtRoot == false
                ? text["content_placeRefusedTopLevel", pageName ?? string.Empty].Value
                : null;
        }

        var parent = await dbContext.Contents.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new { c.Name, c.ContentTypeId, c.Deleted })
            .FirstOrDefaultAsync(cancellationToken);
        if (parent == null)
        {
            return null;
        }

        if (parent.Deleted)
        {
            return text["content_placeRefusedParentInBin", pageName ?? string.Empty, parent.Name ?? string.Empty].Value;
        }

        // Its allowed child types only, not the whole type (its properties and tabs)
        var parentType = await dbContext.ContentTypes.AsNoTracking()
            .Where(t => t.Id == parent.ContentTypeId)
            .Select(t => new ContentType { Id = t.Id, AllowedChildContentTypes = t.AllowedChildContentTypes })
            .FirstOrDefaultAsync(cancellationToken);
        return parentType == null || parentType.AllowsChildContentType(pageTypeId)
            ? null
            : text["content_placeRefusedUnderPage", pageName ?? string.Empty, parent.Name ?? string.Empty].Value;
    }
}
