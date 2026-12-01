namespace ZauberCMS.Core.Content.Models;

/// <summary>
/// What a content type save deletes from the content already stored when it takes off a property, a tab with its
/// properties or a composition (Roadmap RB.5, the Umbraco way): the values of those properties, the blocks they held
/// (with everything below them) and their tag links, on every page and block of the type, and for a composition of
/// every type using it, the recycle bin included. Set on <see cref="Parameters.SaveContentTypeParameters.RemovalImpact"/>
/// by the save, and by a dry run (<see cref="Parameters.SaveContentTypeParameters.ImpactOnly"/>) that a warning shows
/// before the real save.
/// </summary>
public class ContentTypeRemovalImpact
{
    /// <summary>Pages that lose a value (in their saved values or their pending draft).</summary>
    public int Pages { get; set; }

    /// <summary>Blocks that lose a value and stay (an element type's property or composition taken off).</summary>
    public int ChangedBlocks { get; set; }

    /// <summary>Values deleted: saved values and the values in pending drafts.</summary>
    public int Values { get; set; }

    /// <summary>Blocks deleted: those the removed values held, with everything below them.</summary>
    public int DeletedBlocks { get; set; }

    /// <summary>Whether the save deletes anything stored.</summary>
    public bool DeletesContent => Values > 0 || DeletedBlocks > 0;
}
