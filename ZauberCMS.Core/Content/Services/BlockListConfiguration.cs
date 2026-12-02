using System.Text.Json;

namespace ZauberCMS.Core.Content.Services;

/// <summary>
/// The rules of one Block List property, read from its settings JSON (<c>BlockListEditorSettingsModel</c> in
/// ZauberCMS.Components, which Core cannot reference): the block types it allows, each with its settings element type,
/// and how many blocks it must hold (UI redesign R4.7, R4.10b, RV-3). <c>Blocks</c> is the list of types; settings
/// saved before it give their <c>AllowedElementTypeIds</c>, each a type without settings. No types: every element type
/// is allowed and none has settings.
/// </summary>
internal sealed class BlockListConfiguration
{
    private readonly Dictionary<Guid, Guid?> _settingsTypes;

    private BlockListConfiguration(Dictionary<Guid, Guid?> settingsTypes, int? minBlocks, int? maxBlocks)
    {
        _settingsTypes = settingsTypes;
        MinBlocks = minBlocks;
        MaxBlocks = maxBlocks;
    }

    /// <summary>The fewest blocks the list holds, or null for no minimum.</summary>
    public int? MinBlocks { get; }

    /// <summary>The most blocks the list holds, or null for no limit.</summary>
    public int? MaxBlocks { get; }

    /// <summary>True when the list names its block types (else every element type is allowed).</summary>
    public bool LimitsTypes => _settingsTypes.Count > 0;

    /// <summary>Whether a block of the element type <paramref name="elementTypeId"/> may be in the list.</summary>
    public bool Allows(Guid elementTypeId) => !LimitsTypes || _settingsTypes.ContainsKey(elementTypeId);

    /// <summary>The settings element type of the list's blocks of <paramref name="elementTypeId"/>, or null for none.</summary>
    public Guid? SettingsTypeOf(Guid elementTypeId) => _settingsTypes.GetValueOrDefault(elementTypeId);

    /// <summary>
    /// The rules in <paramref name="settings"/>. Settings in another shape (or none) give no rules. A minimum under 1
    /// and a maximum under 1 are no limit, as the settings form's empty boxes are.
    /// </summary>
    public static BlockListConfiguration Read(string? settings)
    {
        var types = new Dictionary<Guid, Guid?>();
        int? min = null, max = null;
        if (string.IsNullOrWhiteSpace(settings)) return new BlockListConfiguration(types, min, max);

        try
        {
            using var document = JsonDocument.Parse(settings);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return new BlockListConfiguration(types, min, max);
            }

            JsonElement? legacy = null;
            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (Is(property, "Blocks") && property.Value.ValueKind == JsonValueKind.Array)
                {
                    foreach (var block in property.Value.EnumerateArray())
                    {
                        if (block.ValueKind == JsonValueKind.Object &&
                            ReadGuid(block, "ElementTypeId") is { } elementTypeId)
                        {
                            types.TryAdd(elementTypeId, ReadGuid(block, "SettingsElementTypeId"));
                        }
                    }
                }
                else if (Is(property, "AllowedElementTypeIds") && property.Value.ValueKind == JsonValueKind.Array)
                {
                    legacy = property.Value.Clone();
                }
                else if (Is(property, "MinBlocks") && property.Value.ValueKind == JsonValueKind.Number &&
                         property.Value.TryGetInt32(out var minValue) && minValue > 0)
                {
                    min = minValue;
                }
                else if (Is(property, "MaxBlocks") && property.Value.ValueKind == JsonValueKind.Number &&
                         property.Value.TryGetInt32(out var maxValue) && maxValue > 0)
                {
                    max = maxValue;
                }
            }

            // Settings saved before Blocks: the allowed types, none with settings
            if (types.Count == 0 && legacy is { } ids)
            {
                foreach (var id in ids.EnumerateArray())
                {
                    if (id.ValueKind == JsonValueKind.String && id.TryGetGuid(out var elementTypeId) &&
                        elementTypeId != Guid.Empty)
                    {
                        types.TryAdd(elementTypeId, null);
                    }
                }
            }
        }
        catch (JsonException)
        {
            // Settings in another shape: no rules
        }

        return new BlockListConfiguration(types, min, max);
    }

    private static bool Is(JsonProperty property, string name) =>
        string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase);

    private static Guid? ReadGuid(JsonElement element, string name)
    {
        foreach (var property in element.EnumerateObject())
        {
            if (Is(property, name) && property.Value.ValueKind == JsonValueKind.String &&
                property.Value.TryGetGuid(out var id) && id != Guid.Empty)
            {
                return id;
            }
        }

        return null;
    }
}
