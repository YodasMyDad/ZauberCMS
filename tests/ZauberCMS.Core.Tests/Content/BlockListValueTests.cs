using System.Text.Json;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Services;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// The Block List value in both formats (UI redesign R4.10a): the ids every list was stored as, and the pairs of a
/// block and its settings row; the built-in reference provider gives Core both rows of a pair.
/// </summary>
public class BlockListValueTests
{
    private static readonly Guid A = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid B = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid C = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid SettingsA = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid SettingsC = Guid.Parse("55555555-5555-5555-5555-555555555555");

    private readonly BlockListNestedContentReferenceProvider _provider = new();

    [Fact]
    public void Reads_ids_and_pairs()
    {
        var ids = BlockListValue.Parse(JsonSerializer.Serialize(new[] { A, B }));
        Assert.Equal([A, B], ids.ContentIds);
        Assert.Empty(ids.SettingsIds);
        Assert.False(ids.HasSettings);

        var pairs = BlockListValue.Parse(
            $$"""[{"contentId":"{{A}}","settingsId":"{{SettingsA}}"},{"contentId":"{{B}}"},{"ContentId":"{{C}}","SettingsId":"{{SettingsC}}"}]""");
        Assert.Equal([A, B, C], pairs.ContentIds);
        Assert.Equal([SettingsA, SettingsC], pairs.SettingsIds);
        Assert.Equal(SettingsA, pairs.SettingsIdOf(A));
        Assert.Null(pairs.SettingsIdOf(B));
        Assert.Equal([A, SettingsA, B, C, SettingsC], pairs.ReferencedIds);

        // Both formats in one list, as a list half rewritten by code would hold
        var mixed = BlockListValue.Parse($$"""["{{A}}",{"contentId":"{{B}}","settingsId":null}]""");
        Assert.Equal([A, B], mixed.ContentIds);
        Assert.Empty(mixed.SettingsIds);

        // The provider gives Core each block followed by its settings row
        Assert.Equal([A, SettingsA, B],
            _provider.GetReferencedIds($$"""[{"contentId":"{{A}}","settingsId":"{{SettingsA}}"},"{{B}}"]"""));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("text")]
    [InlineData("{\"contentId\":\"11111111-1111-1111-1111-111111111111\"}")]
    [InlineData("[\"not an id\"]")]
    [InlineData("[{\"name\":\"a navigation item\"}]")]
    [InlineData("[1, 2]")]
    [InlineData("[\"11111111-1111-1111-1111-111111111111\"")]
    public void Anything_else_is_not_a_block_list_value(string? value)
    {
        Assert.False(BlockListValue.TryParse(value, out _));
        Assert.Empty(BlockListValue.Parse(value).Entries);
        Assert.Empty(_provider.GetReferencedIds(value));
        Assert.Equal(value, _provider.RemapIds(value, new Dictionary<Guid, Guid> { [A] = B }));
    }

    [Fact]
    public void Repeated_and_empty_ids_are_left_out_and_a_settings_row_belongs_to_one_block()
    {
        var value = BlockListValue.Parse(
            $$"""["{{Guid.Empty}}",{"contentId":"{{A}}","settingsId":"{{SettingsA}}"},"{{A}}",{"contentId":"{{B}}","settingsId":"{{SettingsA}}"},{"contentId":"{{C}}","settingsId":"{{A}}"}]""");

        Assert.Equal([A, B, C], value.ContentIds);
        // The second use of a settings row, and a settings id that is a block's, are dropped
        Assert.Equal([SettingsA], value.SettingsIds);
        Assert.Null(value.SettingsIdOf(B));
        Assert.Null(value.SettingsIdOf(C));

        // An empty block id in a pair is left out as it is in the ids format: the rest of the list is still read
        var withEmpty = BlockListValue.Parse($$"""[{"contentId":"{{Guid.Empty}}","settingsId":"{{SettingsA}}"},{"contentId":"{{B}}"}]""");
        Assert.Equal([B], withEmpty.ContentIds);
    }

    [Fact]
    public void Writes_ids_when_no_settings()
    {
        var ids = new BlockListValue([new BlockListEntry(A), new BlockListEntry(B)]);
        Assert.Equal(JsonSerializer.Serialize(new[] { A, B }), ids.ToJson());
        Assert.Equal("[]", BlockListValue.Empty.ToJson());

        // With one block's settings the list is written as pairs; a block without settings has no settingsId
        var pairs = new BlockListValue([new BlockListEntry(A, SettingsA), new BlockListEntry(B)]);
        Assert.Equal($$"""[{"contentId":"{{A}}","settingsId":"{{SettingsA}}"},{"contentId":"{{B}}"}]""",
            pairs.ToJson());
        // and read back as it was written
        Assert.Equal(pairs.Entries, BlockListValue.Parse(pairs.ToJson()).Entries);

        // A pair list whose settings are all gone goes back to ids
        Assert.Equal(JsonSerializer.Serialize(new[] { A, B }),
            new BlockListValue(pairs.Entries.Select(e => e with { SettingsId = null })).ToJson());
    }

    [Fact]
    public void Remaps_content_and_settings()
    {
        var newA = Guid.NewGuid();
        var newSettingsA = Guid.NewGuid();
        var map = new Dictionary<Guid, Guid> { [A] = newA, [SettingsA] = newSettingsA };

        var remapped = BlockListValue.Parse(_provider.RemapIds(
            $$"""[{"contentId":"{{A}}","settingsId":"{{SettingsA}}"},"{{B}}"]""", map));

        Assert.Equal([new BlockListEntry(newA, newSettingsA), new BlockListEntry(B)], remapped.Entries);

        // A list of ids stays a list of ids
        Assert.Equal(JsonSerializer.Serialize(new[] { newA, B }),
            _provider.RemapIds(JsonSerializer.Serialize(new[] { A, B }), map));
    }
}
