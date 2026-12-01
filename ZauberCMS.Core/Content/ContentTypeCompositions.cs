using Microsoft.EntityFrameworkCore;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Core.Content;

/// <summary>
/// One rule for the properties a page or block of a content type has: the type's own and those of its compositions
/// (Umbraco's <c>CompositionPropertyTypes</c>). Every place that needs them uses it (COMP-8): the page and content type
/// editors, validation, block walks, tags, labels, versions, export and import, the sitemap.
/// <list type="bullet">
/// <item>A type takes the properties of the compositions it lists (<see cref="ContentType.CompositionIds"/>) that are
/// compositions (<see cref="ContentType.IsComposition"/>), each once, not itself, in the order it lists them.</item>
/// <item>A composition takes no properties from others: it has its own only.</item>
/// <item>A property belongs to the composition that has it: a copy of it in the type's own list (same id, stored by an
/// older save) gives way to the composition's (COMP-10).</item>
/// </list>
/// </summary>
public static class ContentTypeCompositions
{
    /// <summary>
    /// The ids of the compositions <paramref name="contentType"/> takes properties from, before looking them up: its
    /// <see cref="ContentType.CompositionIds"/> without itself and repeats, in its order. None for a composition.
    /// </summary>
    public static IReadOnlyList<Guid> CompositionIdsOf(ContentType contentType)
    {
        ArgumentNullException.ThrowIfNull(contentType);
        if (contentType.IsComposition)
        {
            return [];
        }

        return contentType.CompositionIds.Where(id => id != contentType.Id).Distinct().ToList();
    }

    /// <summary>
    /// The compositions <paramref name="contentType"/> takes properties from, found among <paramref name="candidates"/>
    /// (any types: those it does not list, and those that are not compositions, are left out), in the order it lists
    /// them.
    /// </summary>
    public static List<ContentType> CompositionsOf(ContentType contentType, IEnumerable<ContentType> candidates)
    {
        ArgumentNullException.ThrowIfNull(contentType);
        ArgumentNullException.ThrowIfNull(candidates);

        var ids = CompositionIdsOf(contentType);
        if (ids.Count == 0)
        {
            return [];
        }

        var byId = new Dictionary<Guid, ContentType>();
        foreach (var candidate in candidates)
        {
            if (candidate.IsComposition && candidate.Id != contentType.Id)
            {
                byId.TryAdd(candidate.Id, candidate);
            }
        }

        return ids.Select(byId.GetValueOrDefault).OfType<ContentType>().ToList();
    }

    /// <summary>
    /// Every property a page or block of <paramref name="contentType"/> has: its own, then those of its compositions
    /// found among <paramref name="candidates"/> (<see cref="CompositionsOf"/>), each property once by id. A copy of a
    /// composition's property in the type's own list is left out for the composition's.
    /// </summary>
    public static List<PropertyType> PropertiesOf(ContentType contentType, IEnumerable<ContentType> candidates)
    {
        ArgumentNullException.ThrowIfNull(contentType);

        var compositions = CompositionsOf(contentType, candidates);
        var compositionProperties = compositions.SelectMany(c => c.ContentProperties).ToList();
        var compositionPropertyIds = compositionProperties.Select(p => p.Id).ToHashSet();

        var result = new List<PropertyType>();
        var seen = new HashSet<Guid>();
        foreach (var property in contentType.ContentProperties)
        {
            if (!compositionPropertyIds.Contains(property.Id) && seen.Add(property.Id))
            {
                result.Add(property);
            }
        }

        foreach (var property in compositionProperties)
        {
            if (seen.Add(property.Id))
            {
                result.Add(property);
            }
        }

        return result;
    }

    /// <summary>The compositions of <paramref name="contentType"/> as stored (not tracked), in its order.</summary>
    internal static async Task<List<ContentType>> LoadCompositionsAsync(IZauberDbContext dbContext,
        ContentType contentType, CancellationToken cancellationToken)
    {
        var ids = CompositionIdsOf(contentType).ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        var found = await dbContext.ContentTypes.AsNoTracking()
            .Where(x => ids.Contains(x.Id) && x.IsComposition)
            .ToListAsync(cancellationToken);
        return CompositionsOf(contentType, found);
    }

    /// <summary>
    /// Every property of the stored type <paramref name="contentTypeId"/> (<see cref="PropertiesOf"/>), as stored;
    /// empty when there is no such type.
    /// </summary>
    internal static async Task<List<PropertyType>> LoadPropertiesAsync(IZauberDbContext dbContext,
        Guid contentTypeId, CancellationToken cancellationToken)
    {
        var contentType = await dbContext.ContentTypes.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == contentTypeId, cancellationToken);
        if (contentType == null)
        {
            return [];
        }

        return PropertiesOf(contentType, await LoadCompositionsAsync(dbContext, contentType, cancellationToken));
    }
}
