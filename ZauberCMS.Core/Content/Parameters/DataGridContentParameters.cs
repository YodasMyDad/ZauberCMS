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
}