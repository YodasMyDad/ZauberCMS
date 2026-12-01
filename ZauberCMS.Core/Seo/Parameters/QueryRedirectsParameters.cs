using System;
using System.Collections.Generic;
using System.Linq;
using ZauberCMS.Core.Seo.Models;

namespace ZauberCMS.Core.Seo.Parameters;

public class QueryRedirectsParameters
{
    public bool Cached { get; set; } = true;
    public bool AsNoTracking { get; set; } = true;
    public List<Guid> Ids { get; set; } = [];
    public int Amount { get; set; } = 5000;
    public GetSeoRedirectOrderBy OrderBy { get; set; } = GetSeoRedirectOrderBy.DateUpdatedDescending;
    public Func<IQueryable<SeoRedirect>>? Query { get; set; }

    /// <summary>
    /// Only the redirects that send visitors to this page (Roadmap R3.10, the Info view's Links): those whose To URL
    /// is the page's address, a path on this site (<c>/blog/my-post</c>) or a full address on one of the site's
    /// domains or its <c>Zauber:SiteUrl</c>; the query string, a <c>#fragment</c>, slashes around the path and letter
    /// case aside, as the front end looks a page up. <c>/</c> is the page the site's root shows: the redirect's
    /// domain's page, else the first root page. A regular expression's To URL with <c>$1</c> in it names no one page
    /// and is never matched. Read fresh every time (<see cref="Cached"/> is not used), in <see cref="OrderBy"/>;
    /// <see cref="Amount"/> applies to what matches. Null (the default) leaves the list as it is.
    /// </summary>
    public Guid? ContentId { get; set; }
}

public enum GetSeoRedirectOrderBy
{
    DateCreated,
    DateCreatedDescending,
    DateUpdated,
    DateUpdatedDescending,
    FromUrl
}