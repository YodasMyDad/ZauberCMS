using System.Text.Json;
using System.Text.Json.Serialization;

namespace ZauberCMS.Components.Shared;

/// <summary>
/// What an editor loaded or last saved, for its unsaved-changes question (ZP-040, Roadmap D260): the editor gives the
/// values it edits (its fields, lists and nested values, without navigation properties), remembers them when it
/// loads and saves, and has changes while they differ. Compared as JSON, so a list reordered or a nested value
/// changed counts, a value set back is no change, and no text and an empty one are the same.
/// </summary>
internal sealed class EditedValues
{
    private static readonly JsonSerializerOptions Options = new()
    {
        ReferenceHandler = ReferenceHandler.IgnoreCycles,
        Converters = { new NoTextIsEmpty() }
    };

    private string? _remembered;

    /// <summary>True once the editor has remembered what it loaded: until then nothing can be lost.</summary>
    public bool IsRemembered => _remembered != null;

    /// <summary>Remembers <paramref name="values"/> as the ones loaded or saved.</summary>
    public void Remember(object values) => _remembered = Snapshot(values);

    /// <summary>Forgets what was remembered: another item is loading, and nothing of it can be lost yet.</summary>
    public void Forget() => _remembered = null;

    /// <summary>Whether <paramref name="values"/> differ from the ones remembered (false before any are).</summary>
    public bool Differ(object values) =>
        _remembered != null && !string.Equals(_remembered, Snapshot(values), StringComparison.Ordinal);

    internal static string Snapshot(object values) => JsonSerializer.Serialize(values, values.GetType(), Options);

    // A text box bound to a value that was null gives an empty text once typed in and cleared: the same nothing
    private sealed class NoTextIsEmpty : JsonConverter<string>
    {
        public override bool HandleNull => true;

        public override string Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            reader.GetString() ?? string.Empty;

        public override void Write(Utf8JsonWriter writer, string? value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value ?? string.Empty);
    }
}
