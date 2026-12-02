using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Core.Content.Parameters;

public class DataGridContentParameters : BaseQueryContentParameters
{
    public int Skip { get; set; }
    public int Take { get; set; } = 20;
    public string? Order { get; set; }
    public string? Filter { get; set; }

    /// <summary>
    /// Only pages whose name contains this, ignoring case (the content list view's "Filter by name", R3.16): matched
    /// as text, never parsed as a filter expression. Null or empty: every page.
    /// </summary>
    public string? SearchTerm { get; set; }

    /// <summary>
    /// Loads each page's <see cref="Models.Content.Parent"/> without loading <see cref="Models.Content.PropertyData"/>
    /// (the Content dashboard and Unpublished content panel, R8.2).
    /// </summary>
    public bool IncludeParent { get; set; }

    /// <summary>
    /// Only pages that are not published yet or have saved unpublished changes (matching
    /// <see cref="QueryContentParameters.OnlyUnpublished"/>, without loading <see cref="Models.Content.PropertyData"/>; R8.2).
    /// </summary>
    public bool OnlyUnpublished { get; set; }
}