using ZauberCMS.Core.Content.Models;

namespace ZauberCMS.Core.Content.Parameters;

/// <summary>
/// Where <see cref="Interfaces.IBlockClipboardService.PasteBlockAsync"/> pastes a copied block: the list it goes in,
/// as the editor shows it (UI redesign R4.9).
/// </summary>
public class PasteBlockParameters
{
    /// <summary>The copy to paste.</summary>
    public required BlockClipboardEntry Entry { get; set; }

    /// <summary>The list's settings, as its property stores them (<c>PropertyType.Settings</c>): its block types and limits.</summary>
    public string? ListSettings { get; set; }

    /// <summary>The list's name (its property's name), for a refusal's text.</summary>
    public string ListName { get; set; } = string.Empty;

    /// <summary>How many blocks the list holds now.</summary>
    public int ListCount { get; set; }

    /// <summary>The level the pasted block lands at: 1 in a list on the page, one more for each block above it.</summary>
    public int Level { get; set; } = 1;

    /// <summary>
    /// The item whose list it goes in (the page, or the block above it): the page it is on is counted against
    /// <see cref="BlockLimits.MaxBlocks"/>, as stored and with <see cref="Drafts"/>. Null for an item not saved yet.
    /// </summary>
    public Guid? OwnerId { get; set; }

    /// <summary>The editor's unsaved blocks (every open level's edit scope, the nearest first).</summary>
    public IReadOnlyCollection<Models.Content> Drafts { get; set; } = [];

    /// <summary>
    /// The root page being edited, when known (including a new page not stored yet or one with unsaved block edits):
    /// walked with <see cref="Drafts"/> to count its blocks against <see cref="BlockLimits.MaxBlocks"/>. Null falls
    /// back to climbing from <see cref="OwnerId"/>.
    /// </summary>
    public Models.Content? RootContent { get; set; }
}
