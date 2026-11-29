using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Core.Media.Parameters;

public class QueryMediaParameters
{
    public bool Cached { get; set; }
    public bool AsNoTracking { get; set; } = true;
    public List<Guid> Ids { get; set; } = [];
    public int PageIndex { get; set; } = 1;
    public int AmountPerPage { get; set; } = 10;
    public bool IncludeChildren { get; set; }
    public List<MediaType> MediaTypes { get; set; } = [];
    public GetMediaOrderBy OrderBy { get; set; } = GetMediaOrderBy.DateUpdatedDescending;
    public Expression<Func<Media.Models.Media, bool>>? WhereClause { get; set; }
    public Func<IQueryable<Media.Models.Media>>? Query { get; set; }
    public bool IncludeDeleted { get; set; }
}

public enum GetMediaOrderBy
{
    DateUpdated,
    DateUpdatedDescending,
    DateCreated,
    DateCreatedDescending,
    Name,
    NameDescending,

    /// <summary>
    /// By sort order, then name: the order of the media tree and a folder's list in the admin, which a folder's Sort
    /// sets (ZA-597, Roadmap D471; Umbraco's media are in their sort order). Media never sorted all have 0, so they are
    /// in name order.
    /// </summary>
    SortOrder
}