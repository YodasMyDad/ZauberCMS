namespace ZauberCMS.Core.Content.Models;

/// <summary>
/// What <see cref="Interfaces.IBlockClipboardService.PasteBlockAsync"/> made of a clipboard entry: new, unsaved blocks
/// with new ids, their values pointing at each other (UI redesign R4.9). The editor keeps every one of
/// <see cref="Blocks"/> as an unsaved block of the page (<c>ContentEditScope.SetDraft</c>) and puts
/// <see cref="Block"/>'s id, with <see cref="Settings"/>'s, in its list's value; the page's save stores them.
/// </summary>
/// <param name="Block">The pasted block.</param>
/// <param name="Settings">Its settings row, or null.</param>
/// <param name="Blocks">Every new row, parents first: the block, its settings row, then the blocks inside it.</param>
public sealed record PastedBlock(Content Block, Content? Settings, IReadOnlyList<Content> Blocks);
