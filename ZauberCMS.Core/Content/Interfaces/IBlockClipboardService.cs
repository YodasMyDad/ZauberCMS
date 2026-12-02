using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Core.Content.Interfaces;

/// <summary>
/// Copies a block, with everything inside it, to a clipboard entry, and pastes an entry as new blocks (UI redesign
/// R4.9; Docs/BlockListEditor.md "Copy and paste"). The blocks are found through each property's
/// <see cref="INestedContentReferenceProvider"/>, so an editor of a site's own that hosts blocks copies and pastes too.
/// Nothing is saved: a paste gives unsaved blocks, which the page's save stores. Replaceable: a site registers its own
/// after <c>AddZauberCms</c>. Does no authorisation (Roadmap D27): the editor that calls it is the page's.
/// </summary>
public interface IBlockClipboardService
{
    /// <summary>
    /// A snapshot of the block, its settings row and every block inside it at any depth, as the editor shows them.
    /// Refused (with the reason) when the block holds more blocks, or deeper, than a page may.
    /// </summary>
    Task<HandlerResult<BlockClipboardEntry>> CopyBlockAsync(CopyBlockParameters parameters,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// New blocks with new ids from <see cref="PasteBlockParameters.Entry"/>, their values pointing at each other, for
    /// the list the parameters describe. A settings row of another settings type than the list gives the block's type
    /// (or when the list gives none) is left out so the block pastes without settings. Refused whole, with the reason,
    /// when the list would break a rule: a type it does not allow, or deleted since the copy; the list full; nesting
    /// deeper than <see cref="BlockLimits.MaxDepth"/>; a list inside the copy that breaks its own rules; the page over
    /// <see cref="BlockLimits.MaxBlocks"/> blocks. Nothing is half pasted.
    /// </summary>
    Task<HandlerResult<PastedBlock>> PasteBlockAsync(PasteBlockParameters parameters,
        CancellationToken cancellationToken = default);
}
