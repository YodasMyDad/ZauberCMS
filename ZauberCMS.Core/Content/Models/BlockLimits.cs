namespace ZauberCMS.Core.Content.Models;

/// <summary>
/// The limits of one page's blocks (Docs/BlockListEditor.md "Data model"; UI redesign R4.13). A save over either is
/// refused with its own message, and the Block List editor adds no block deeper than <see cref="MaxDepth"/>.
/// </summary>
public static class BlockLimits
{
    /// <summary>
    /// The deepest level a block can sit at: a block on the page is level 1, a block inside it level 2. A list inside a
    /// block at this level adds no block. Also the guard against cycles in stored data and crafted values.
    /// </summary>
    public const int MaxDepth = 20;

    /// <summary>The most blocks one page (or other item) can hold, at every level together.</summary>
    public const int MaxBlocks = 5000;
}
