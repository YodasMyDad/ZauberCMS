using System;

namespace ZauberCMS.Core.Media.Parameters;

/// <summary>
/// Takes a media item out of the recycle bin, with the items that went to the bin with it.
/// </summary>
public class RestoreMediaParameters
{
    public Guid MediaId { get; set; }

    /// <summary>
    /// True to restore it into <see cref="ParentId"/> rather than the folder it was in, as Umbraco's Restore offers
    /// another location when the original one is in the recycle bin or gone (ZP-262, Roadmap D470). The new place must
    /// be a live folder (or the top level), not the item or a folder below it.
    /// </summary>
    public bool ChangeParent { get; set; }

    /// <summary>With <see cref="ChangeParent"/>: the folder to restore it into; null for the top level.</summary>
    public Guid? ParentId { get; set; }
}
