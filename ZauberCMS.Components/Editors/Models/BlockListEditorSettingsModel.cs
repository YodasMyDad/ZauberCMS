using System.Text.Json.Serialization;

namespace ZauberCMS.Components.Editors.Models;

/// <summary>
/// The Block List editor's settings for one property (UI redesign R4.10c, RV-3, RV-37; Docs/BlockListEditor.md §12):
/// its block types, each with an optional settings element type, how many blocks it holds, its Add button's text and
/// the previews' stylesheets. Saving a page enforces the types and the numbers (R4.7).
/// </summary>
public class BlockListEditorSettingsModel
{
    /// <summary>
    /// The block types the list can add, in the order the settings show them, each with its settings element type if
    /// it has one. Empty: every element type can be added and none has settings.
    /// </summary>
    [JsonPropertyName("Blocks")]
    public List<BlockListBlockType> Blocks { get; set; } = [];

    /// <summary>The fewest blocks the list holds; null (or under 1) for no minimum.</summary>
    [JsonPropertyName("MinBlocks")]
    public int? MinBlocks { get; set; }

    /// <summary>The most blocks the list holds; null (or under 1) for no limit.</summary>
    [JsonPropertyName("MaxBlocks")]
    public int? MaxBlocks { get; set; }

    /// <summary>
    /// The text on the list's Add button; empty gives "Add block", or "Add {type}" when the list allows one type.
    /// </summary>
    [JsonPropertyName("CreateLabel")]
    public string? CreateLabel { get; set; }

    /// <summary>
    /// CSS stylesheet paths (relative to website root, e.g. "/css/styles.css") loaded into each
    /// block preview's shadow root, so the site's CSS styles the previews and nothing else in the admin.
    /// </summary>
    [JsonPropertyName("Stylesheets")]
    public List<string> Stylesheets { get; set; } = [];

    /// <summary>
    /// True to open every block's preview automatically when a page is loaded (and when new blocks are added or pasted),
    /// instead of starting collapsed to compact rows. Defaults to <c>false</c>.
    /// </summary>
    [JsonPropertyName("ExpandPreviewsByDefault")]
    public bool ExpandPreviewsByDefault { get; set; }

    /// <summary>
    /// Back-compat shim for settings JSON saved under the original misspelled key "Styleheets".
    /// The deserialiser populates this property, which migrates the value into <see cref="Stylesheets"/>.
    /// Never serialised back out (getter returns null), so saves write the corrected key only.
    /// Once a record is re-saved it stops carrying the legacy key.
    /// </summary>
    [JsonPropertyName("Styleheets")]
    [JsonInclude]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public List<string>? StyleheetsLegacy
    {
        get => null;
        set
        {
            if (value is { Count: > 0 } && Stylesheets.Count == 0)
            {
                Stylesheets = value;
            }
        }
    }

    /// <summary>
    /// The element types the list allows: each <see cref="Blocks"/> row's, in order; empty, every element type is
    /// allowed. Setting it gives each id a row, keeping the settings type of a row that is already there (settings
    /// and code written before <see cref="Blocks"/> set it). Not stored: <see cref="Blocks"/> is.
    /// </summary>
    [JsonIgnore]
    public IEnumerable<Guid> AllowedElementTypeIds
    {
        get => Blocks.Select(b => b.ElementTypeId).ToList();
        set => Blocks = (value ?? []).Where(id => id != Guid.Empty).Distinct()
            .Select(id => Blocks.FirstOrDefault(b => b.ElementTypeId == id) ?? new BlockListBlockType { ElementTypeId = id })
            .ToList();
    }

    /// <summary>
    /// Reads the settings saved before <see cref="Blocks"/> (<c>AllowedElementTypeIds</c>): each id becomes a row with
    /// no settings type, unless the settings have <see cref="Blocks"/> too. Never written back.
    /// </summary>
    [JsonPropertyName("AllowedElementTypeIds")]
    [JsonInclude]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public List<Guid>? AllowedElementTypeIdsLegacy
    {
        get => null;
        set
        {
            if (value is { Count: > 0 } && Blocks.Count == 0)
            {
                AllowedElementTypeIds = value;
            }
        }
    }

    /// <summary>The settings element type of the list's blocks of <paramref name="elementTypeId"/>, or null.</summary>
    public Guid? SettingsElementTypeOf(Guid elementTypeId) =>
        Blocks.FirstOrDefault(b => b.ElementTypeId == elementTypeId)?.SettingsElementTypeId;
}

/// <summary>One block type of a Block List (UI redesign R4.10c, RV-3): an element type and its settings type.</summary>
public class BlockListBlockType
{
    /// <summary>The element type of the list's blocks of this type.</summary>
    [JsonPropertyName("ElementTypeId")]
    public Guid ElementTypeId { get; set; }

    /// <summary>
    /// The element type of these blocks' settings (each block's settings are a row of it, saved with the block), or
    /// null for none.
    /// </summary>
    [JsonPropertyName("SettingsElementTypeId")]
    public Guid? SettingsElementTypeId { get; set; }
}
