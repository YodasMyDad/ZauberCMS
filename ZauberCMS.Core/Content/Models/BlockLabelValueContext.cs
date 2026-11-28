using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Core.Content.Models;

/// <summary>One value an <see cref="Interfaces.IBlockLabelValueFormatter"/> writes as text for a block label.</summary>
public sealed class BlockLabelValueContext
{
    /// <summary>The stored value of the property on the block (as the editor shows it: unsaved edits included).</summary>
    public string? Value { get; init; }

    /// <summary>The property, from the element type or one of its compositions (its editor, its settings).</summary>
    public required PropertyType Property { get; init; }

    /// <summary>The block whose label is written.</summary>
    public required Content Block { get; init; }
}
