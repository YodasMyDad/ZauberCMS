using ZauberCMS.Core.Content.Models;

namespace ZauberCMS.Core.Content.Parameters;

public class SaveContentTypeParameters
{
    public ContentType? ContentType { get; set; }

    /// <summary>
    /// A dry run (Roadmap RB.5): the save checks and tidies the type as it would (its compositions, its properties'
    /// <c>IsFromComposition</c>) and works out <see cref="RemovalImpact"/>, but
    /// stores nothing. A screen shows the impact and asks before it saves for real.
    /// </summary>
    public bool ImpactOnly { get; set; }

    /// <summary>
    /// Refuse the save, before anything is stored, when it would delete content: an import the caller did not allow
    /// to (`ImportContentTypeParameters.AllowRemovals`), checked on what this save staged (ZA-TBD).
    /// </summary>
    internal bool RefuseRemovals { get; set; }

    /// <summary>
    /// Set by the save: what it deleted from the content already stored (or, with <see cref="ImpactOnly"/>, would
    /// delete) because the type no longer has a property or composition. Empty for a new type.
    /// </summary>
    public ContentTypeRemovalImpact? RemovalImpact { get; set; }
}
