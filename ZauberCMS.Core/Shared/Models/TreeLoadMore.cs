namespace ZauberCMS.Core.Shared.Models;

/// <summary>
/// The "Show more" row at the end of a tree node whose children are shown a page at a time (Roadmap D26). Choosing
/// it loads the next page in its place. Its text is in the admin's language: <c>TreeExtensions.ShowMoreText</c>
/// (ZauberCMS.Components) gives it, and the tree templates show it (ZA-270).
/// </summary>
public class TreeLoadMore
{
    /// <summary>How many children a tree shows at once.</summary>
    public const int PageSize = 100;

    /// <summary>The node whose children this row continues; null for the top level.</summary>
    public Guid? ParentId { get; set; }

    /// <summary>How many children are already shown.</summary>
    public int Skip { get; set; }

    /// <summary>How many children the node has in all.</summary>
    public int TotalItems { get; set; }

    /// <summary>How many children the row loads when it is chosen.</summary>
    public int NextCount => Math.Min(PageSize, TotalItems - Skip);

    /// <summary>How many children are not shown yet.</summary>
    public int NotShownCount => TotalItems - Skip;

    /// <summary>The row that follows <paramref name="level"/>, or null when the level is the last page.</summary>
    public static TreeLoadMore? After<T>(TreeLevel<T> level, Guid? parentId) => level.HasMore
        ? new TreeLoadMore { ParentId = parentId, Skip = level.Skip + level.Items.Count, TotalItems = level.TotalItems }
        : null;
}
