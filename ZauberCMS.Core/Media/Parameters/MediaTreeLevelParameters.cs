using ZauberCMS.Core.Media.Models;

namespace ZauberCMS.Core.Media.Parameters;

/// <summary>A page of an admin media tree node: <see cref="ParentId"/>'s children, or the top level.</summary>
public class MediaTreeLevelParameters
{
    /// <summary>The folder whose children to load; null for the top level.</summary>
    public Guid? ParentId { get; set; }

    /// <summary>Instead of a folder's children, exactly these items (for a tree given its top level by its caller).</summary>
    public List<Guid>? Ids { get; set; }

    /// <summary>How many children to skip (those already shown).</summary>
    public int Skip { get; set; }

    /// <summary>How many to load.</summary>
    public int Take { get; set; } = Shared.Models.TreeLoadMore.PageSize;

    /// <summary>Only these types (folders are always included); empty for all.</summary>
    public List<MediaType> MediaTypes { get; set; } = [];

    /// <summary>
    /// The recycle bin instead of the live media. With no <see cref="ParentId"/>, the items at the top of the bin
    /// (whose folder is not in it), most recently binned first; with one, what is in the bin inside that folder.
    /// </summary>
    public bool InRecycleBin { get; set; }

    /// <summary>
    /// The page around this item instead of the one at <see cref="Skip"/>, as Umbraco's tree "siblings" gives it
    /// (Roadmap D320): the level the other parameters name, from <see cref="Before"/> items before the item (fewer at
    /// the start of the level) to <see cref="After"/> after it, in the tree's order. The result's <c>Skip</c> is how
    /// many items come before the page, so the item is at <c>Skip</c> plus its index in <c>Items</c>; an item that is
    /// not in the level (or not of <see cref="MediaTypes"/>) gives no items. <see cref="Skip"/> and
    /// <see cref="Take"/> are not used, and with <see cref="Ids"/> this is not used.
    /// </summary>
    public Guid? TargetId { get; set; }

    /// <summary>With <see cref="TargetId"/>: how many items before it the page starts.</summary>
    public int Before { get; set; }

    /// <summary>With <see cref="TargetId"/>: how many items after it the page ends.</summary>
    public int After { get; set; }
}
