namespace ZauberCMS.Core.Content.Parameters;

/// <summary>What <see cref="Interfaces.IBlockClipboardService.CopyBlockAsync"/> copies (UI redesign R4.9).</summary>
public class CopyBlockParameters
{
    /// <summary>The block, with its values as the editor shows them (its unsaved edits included).</summary>
    public required Models.Content Block { get; set; }

    /// <summary>The id of the block's settings row, from its list's value; null when it has none.</summary>
    public Guid? SettingsId { get; set; }

    /// <summary>
    /// The editor's unsaved blocks (every open level's edit scope, the nearest first): a block inside the copied one is
    /// read from these before the database.
    /// </summary>
    public IReadOnlyCollection<Models.Content> Drafts { get; set; } = [];

    /// <summary>What the block is called in its list (its label), kept with the copy.</summary>
    public string? Label { get; set; }

    /// <summary>The name of the page it is copied from, kept with the copy.</summary>
    public string? SourceName { get; set; }
}
