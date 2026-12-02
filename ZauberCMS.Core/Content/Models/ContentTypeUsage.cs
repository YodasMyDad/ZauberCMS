namespace ZauberCMS.Core.Content.Models;

/// <summary>
/// What uses a content type (Roadmap RB.7): its pages and, for an element type, its blocks by where they are. Filled
/// on <see cref="ContentType.Usage"/> when a query asks for it
/// (<see cref="Parameters.QueryContentTypesParameters.IncludeUsage"/>). The admin shows it in a type's "Used by"
/// list and says it before a delete or a removal.
/// </summary>
public class ContentTypeUsage
{
    /// <summary>The type's pages: published or not, with a pending draft or not, and in the recycle bin.</summary>
    public int Pages { get; set; }

    /// <summary>Of <see cref="Pages"/>, those in the recycle bin.</summary>
    public int RecycledPages { get; set; }

    /// <summary>An element type's blocks that a page's saved values reach (the page not in the recycle bin).</summary>
    public int LiveBlocks { get; set; }

    /// <summary>An element type's blocks that only a page's pending draft reaches (the page not in the recycle bin).</summary>
    public int DraftBlocks { get; set; }

    /// <summary>An element type's blocks on pages in the recycle bin.</summary>
    public int RecycledBlocks { get; set; }

    /// <summary>
    /// An element type's blocks no page reaches (a value of a property or composition taken off the page's type held
    /// them, or a block that is itself unreached). Deleting the element type deletes them.
    /// </summary>
    public int UnreachedBlocks { get; set; }

    /// <summary>
    /// An element type's pages that hold its blocks, each once with how it holds them (its saved values, only its
    /// pending draft, or it is in the recycle bin; a page that holds one block live and another in its draft is live):
    /// live first, then draft only, then the recycle bin, each by name. What a delete refusal names (UI redesign R5.16,
    /// mock-up <c>types/t32-c</c>). Empty for any other kind of type.
    /// </summary>
    public List<ContentTypeUsagePage> BlockPages { get; set; } = [];
}
