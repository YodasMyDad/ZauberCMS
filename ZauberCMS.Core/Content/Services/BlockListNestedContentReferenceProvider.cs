using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;

namespace ZauberCMS.Core.Content.Services;

/// <summary>
/// The built-in Block List editor's blocks: its value (<see cref="BlockListValue"/>) lists them in order, as ids or as
/// pairs of a block and its settings row. Both rows of a pair are the value's nested content, so a block's settings
/// are saved, versioned, copied and deleted with it (UI redesign R4.10a, R4.10b).
/// </summary>
public class BlockListNestedContentReferenceProvider : INestedContentReferenceProvider
{
    /// <summary>The Block List editor's alias (<c>BlockListEditorProperty.Alias</c> in ZauberCMS.Components).</summary>
    public const string BlockListEditorAlias = "ZauberCMS.BlockListEditor";

    public string EditorAlias => BlockListEditorAlias;

    /// <summary>Each block's id followed by its settings row's id, in the list's order.</summary>
    public IReadOnlyList<Guid> GetReferencedIds(string? value) =>
        BlockListValue.TryParse(value, out var list) ? list.ReferencedIds : [];

    /// <summary>The value with its blocks' and settings rows' ids mapped, in the format <see cref="BlockListValue.ToJson"/> writes.</summary>
    public string? RemapIds(string? value, IReadOnlyDictionary<Guid, Guid> map) =>
        BlockListValue.TryParse(value, out var list) ? list.Remap(map).ToJson() : value;
}
