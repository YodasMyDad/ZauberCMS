namespace ZauberCMS.Core.Content.Models;

/// <summary>
/// A block copied to the clipboard (UI redesign R4.9; Docs/BlockListEditor.md "Copy and paste"): a snapshot of the block
/// as the editor showed it when it was copied, with its settings row and every block inside it at any depth, made by
/// <see cref="Interfaces.IBlockClipboardService.CopyBlockAsync"/> and kept by an
/// <see cref="Interfaces.IBlockClipboardStore"/>. Pasting it (<see cref="Interfaces.IBlockClipboardService.PasteBlockAsync"/>)
/// makes new blocks with new ids; the entry stays as it is, so it pastes again.
/// <para>
/// This is the format the clipboard is stored in (the default store keeps it as JSON in the browser), so its members
/// are a persisted format: new members get a default that reads an older entry as it was.
/// </para>
/// </summary>
public sealed class BlockClipboardEntry
{
    /// <summary>The entry's own id.</summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>The id of the block that was copied: a second copy of the same block replaces this entry.</summary>
    public Guid BlockId { get; set; }

    /// <summary>The id of the block's settings row among <see cref="Blocks"/>, or null when it had none.</summary>
    public Guid? SettingsId { get; set; }

    /// <summary>The block's element type.</summary>
    public Guid ContentTypeId { get; set; }

    /// <summary>What the block was called in its list when it was copied (its label, else its name).</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>The name of the page it was copied from, when known.</summary>
    public string? SourceName { get; set; }

    /// <summary>When it was copied (UTC).</summary>
    public DateTime DateCopied { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// The copied rows, parents first: the block, its settings row, then the blocks inside it (with their settings rows),
    /// level by level. Each keeps the id it had, which the values inside the others point at.
    /// </summary>
    public List<BlockClipboardBlock> Blocks { get; set; } = [];
}
