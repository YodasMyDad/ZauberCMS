using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace ZauberCMS.Core.Content.Models;

/// <summary>
/// One block in a Block List value: the block's content row and, when its type has a settings element type, the row
/// that holds its settings (Docs/BlockListEditor.md §1, UI redesign R4.10a).
/// </summary>
/// <param name="ContentId">The block's own <see cref="Content"/> row.</param>
/// <param name="SettingsId">The block's settings row, or null when it has none.</param>
public readonly record struct BlockListEntry(Guid ContentId, Guid? SettingsId = null);

/// <summary>
/// The value of a Block List property (<c>ZauberCMS.BlockListEditor</c>): its blocks in order, each with its settings
/// row if it has one. Two formats are read, mixed in one list too: the ids <c>["id", …]</c> that every list was stored
/// as before block settings, and the pairs <c>[{ "contentId": "id", "settingsId": "id" }, …]</c>. <see cref="ToJson"/>
/// writes the ids when no block has settings, so a list without settings is stored as it always was (R4.10a, RV-3).
/// <para>
/// Read with <see cref="Parse"/> (empty for anything else) or <see cref="TryParse"/> (false for anything else). A
/// block's id is kept once, the first time; an empty id is left out (in either format); a settings id is kept only on
/// one block and never when it is the id of a block in the list, so each settings row belongs to one block.
/// </para>
/// </summary>
public sealed class BlockListValue
{
    private const string ContentIdName = "contentId";
    private const string SettingsIdName = "settingsId";

    /// <summary>A list with no blocks.</summary>
    public static BlockListValue Empty { get; } = new([]);

    /// <summary>A list of these blocks, in this order (see the class's rules for repeated and empty ids).</summary>
    public BlockListValue(IEnumerable<BlockListEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        var list = new List<BlockListEntry>();
        var contentIds = new HashSet<Guid>();
        foreach (var entry in entries)
        {
            if (entry.ContentId != Guid.Empty && contentIds.Add(entry.ContentId))
            {
                list.Add(entry);
            }
        }

        // A settings row belongs to one block, and is never a block itself
        var settingsIds = new HashSet<Guid>();
        for (var i = 0; i < list.Count; i++)
        {
            if (list[i].SettingsId is { } settingsId &&
                (settingsId == Guid.Empty || contentIds.Contains(settingsId) || !settingsIds.Add(settingsId)))
            {
                list[i] = list[i] with { SettingsId = null };
            }
        }

        Entries = list;
        ContentIds = list.Select(e => e.ContentId).ToList();
        SettingsIds = list.Where(e => e.SettingsId != null).Select(e => e.SettingsId!.Value).ToList();
        ReferencedIds = list.SelectMany(e => e.SettingsId is { } s ? new[] { e.ContentId, s } : [e.ContentId]).ToList();
    }

    /// <summary>The blocks, in order.</summary>
    public IReadOnlyList<BlockListEntry> Entries { get; }

    /// <summary>The blocks' own ids, in order.</summary>
    public IReadOnlyList<Guid> ContentIds { get; }

    /// <summary>The ids of the settings rows, in the order of their blocks.</summary>
    public IReadOnlyList<Guid> SettingsIds { get; }

    /// <summary>
    /// Every row the list owns, each block followed by its settings: what the built-in
    /// <c>INestedContentReferenceProvider</c> gives Core, so settings rows are saved, versioned, copied and deleted
    /// with their blocks.
    /// </summary>
    public IReadOnlyList<Guid> ReferencedIds { get; }

    /// <summary>True when at least one block has a settings row (the list is then written as pairs).</summary>
    public bool HasSettings => SettingsIds.Count > 0;

    /// <summary>The settings row of the block <paramref name="contentId"/>, or null.</summary>
    public Guid? SettingsIdOf(Guid contentId)
    {
        foreach (var entry in Entries)
        {
            if (entry.ContentId == contentId) return entry.SettingsId;
        }

        return null;
    }

    /// <summary>
    /// The value read from a stored property value, in either format; <see cref="Empty"/> when it is empty or not a
    /// Block List value.
    /// </summary>
    public static BlockListValue Parse(string? value) => TryParse(value, out var result) ? result : Empty;

    /// <summary>
    /// Reads a stored property value in either format. False when it is empty or not a Block List value (not a JSON
    /// array, or an item that is neither an id nor an object with a <c>contentId</c>).
    /// </summary>
    public static bool TryParse(string? value, [NotNullWhen(true)] out BlockListValue? result)
    {
        result = null;
        if (string.IsNullOrWhiteSpace(value) || value.TrimStart()[0] != '[') return false;

        try
        {
            using var document = JsonDocument.Parse(value);
            var entries = new List<BlockListEntry>();
            foreach (var item in document.RootElement.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String && item.TryGetGuid(out var id))
                {
                    entries.Add(new BlockListEntry(id));
                }
                else if (item.ValueKind == JsonValueKind.Object &&
                         ReadId(item, ContentIdName) is { } contentId)
                {
                    entries.Add(new BlockListEntry(contentId, ReadId(item, SettingsIdName)));
                }
                else
                {
                    return false;
                }
            }

            result = new BlockListValue(entries);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>
    /// The list with each id that is a key in <paramref name="map"/> (a block's or a settings row's) replaced by the
    /// mapped id: a copy of a page gets copies of its blocks and their settings.
    /// </summary>
    public BlockListValue Remap(IReadOnlyDictionary<Guid, Guid> map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return new BlockListValue(Entries.Select(e => new BlockListEntry(
            map.TryGetValue(e.ContentId, out var content) ? content : e.ContentId,
            e.SettingsId is { } settings && map.TryGetValue(settings, out var mapped) ? mapped : e.SettingsId)));
    }

    /// <summary>
    /// The value to store: <c>["id", …]</c> when no block has settings, else
    /// <c>[{ "contentId": "id", "settingsId": "id" }, …]</c> (a block without settings has no <c>settingsId</c>).
    /// </summary>
    public string ToJson()
    {
        if (!HasSettings) return JsonSerializer.Serialize(ContentIds);

        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartArray();
            foreach (var entry in Entries)
            {
                writer.WriteStartObject();
                writer.WriteString(ContentIdName, entry.ContentId);
                if (entry.SettingsId is { } settingsId)
                {
                    writer.WriteString(SettingsIdName, settingsId);
                }

                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        }

        return System.Text.Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <inheritdoc />
    public override string ToString() => ToJson();

    // A property's id, matched ignoring case ("contentId", "ContentId"); null when missing or not an id. An empty id is
    // given as it is: the list leaves it out, as it does an empty id in the ids format
    private static Guid? ReadId(JsonElement item, string name)
    {
        foreach (var property in item.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase) &&
                property.Value.ValueKind == JsonValueKind.String && property.Value.TryGetGuid(out var id))
            {
                return id;
            }
        }

        return null;
    }
}
