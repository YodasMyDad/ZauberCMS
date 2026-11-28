namespace ZauberCMS.Core.Content.Parameters;

/// <summary>A page of an admin content tree node: <see cref="ParentId"/>'s children, or the root pages.</summary>
public class ContentTreeLevelParameters
{
    /// <summary>The node whose children to load; null for the root pages.</summary>
    public Guid? ParentId { get; set; }

    /// <summary>Instead of a node's children, exactly these items (for a tree given its top level by its caller).</summary>
    public List<Guid>? Ids { get; set; }

    /// <summary>How many children to skip (those already shown).</summary>
    public int Skip { get; set; }

    /// <summary>How many to load.</summary>
    public int Take { get; set; } = Shared.Models.TreeLoadMore.PageSize;

    /// <summary>Include unpublished pages (the admin trees do).</summary>
    public bool IncludeUnpublished { get; set; } = true;

    /// <summary>
    /// The recycle bin instead of the live pages. With no <see cref="ParentId"/>, the items at the top of the bin
    /// (whose parent is not in it), most recently binned first; with one, what is in the bin below that item.
    /// <see cref="IncludeUnpublished"/> is ignored.
    /// </summary>
    public bool InRecycleBin { get; set; }

    /// <summary>
    /// The page around this item instead of the one at <see cref="Skip"/>, as Umbraco's tree "siblings" gives it
    /// (Roadmap D320): the level the other parameters name, from <see cref="Before"/> items before the item (fewer at
    /// the start of the level) to <see cref="After"/> after it, in the tree's order. The result's <c>Skip</c> is how
    /// many items come before the page, so the item is at <c>Skip</c> plus its index in <c>Items</c>; an item that is
    /// not in the level gives no items. <see cref="Skip"/> and <see cref="Take"/> are not used, and with
    /// <see cref="Ids"/> this is not used.
    /// </summary>
    public Guid? TargetId { get; set; }

    /// <summary>With <see cref="TargetId"/>: how many items before it the page starts.</summary>
    public int Before { get; set; }

    /// <summary>With <see cref="TargetId"/>: how many items after it the page ends.</summary>
    public int After { get; set; }
}
