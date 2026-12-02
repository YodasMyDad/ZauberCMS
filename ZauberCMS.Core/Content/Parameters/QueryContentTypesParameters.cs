using System.Linq.Expressions;
using ZauberCMS.Core.Content.Models;

namespace ZauberCMS.Core.Content.Parameters;

public class QueryContentTypesParameters
{
    public bool IncludeElementTypes { get; set; }
    public bool OnlyElementTypes { get; set; }
    public bool OnlyCompositions { get; set; }
    public bool IncludeCompositions { get; set; }
    public bool RootOnly { get; set; }
    public bool AsNoTracking { get; set; } = true;
    public bool IncludeFolders { get; set; }
    public bool OnlyFolders { get; set; }
    public List<Guid> Ids { get; set; } = [];
    public int PageIndex { get; set; } = 1;
    public int AmountPerPage { get; set; } = 10;
    public Guid? ParentId { get; set; }
    public string? SearchTerm { get; set; }
    public GetContentTypesOrderBy OrderBy { get; set; } = GetContentTypesOrderBy.DateUpdatedDescending;
    public Expression<Func<ContentType, bool>>? WhereClause { get; set; }
    public Func<IQueryable<ContentType>>? Query { get; set; }

    /// <summary>
    /// Only the types that use this composition (whose compositions include it), ordered by name: a composition's
    /// "Used by" (Roadmap RB.7, Umbraco's <c>GetComposedOf</c>). Page and element types alike: the kind filters
    /// (<see cref="IncludeElementTypes"/>, <see cref="OnlyCompositions"/>, folders) and <see cref="OrderBy"/> do not
    /// apply.
    /// </summary>
    public Guid? UsingCompositionId { get; set; }

    /// <summary>
    /// Fills each type's <see cref="ContentType.Usage"/>: its pages (drafts and the recycle bin included) and, for an
    /// element type, its blocks by where they are. An element type's count walks every page that holds its blocks:
    /// for a screen that says what uses a type, not for a hot path.
    /// </summary>
    public bool IncludeUsage { get; set; }

    /// <summary>
    /// Loads each type's <see cref="ContentType.LastUpdatedBy"/> (the Structure dashboard's Updated by column, R8.3).
    /// </summary>
    public bool IncludeLastUpdatedBy { get; set; }
}

public enum GetContentTypesOrderBy
{
    DateUpdated,
    DateUpdatedDescending,
    DateCreated,
    DateCreatedDescending,
    Name,
    NameDescending
}
