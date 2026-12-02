namespace ZauberCMS.Core.Content.Models;

/// <summary>One copied row of a <see cref="BlockClipboardEntry"/>: a block or a settings row, as the editor showed it.</summary>
public sealed class BlockClipboardBlock
{
    /// <summary>The row's id when it was copied.</summary>
    public Guid Id { get; set; }

    /// <summary>Its element type.</summary>
    public Guid ContentTypeId { get; set; }

    /// <summary>Its stored name (a block's label falls back to it).</summary>
    public string? Name { get; set; }

    /// <summary>Its Published switch.</summary>
    public bool Published { get; set; }

    /// <summary>Its values, by the id of the property (<c>PropertyType.Id</c>) each belongs to.</summary>
    public Dictionary<Guid, string> Values { get; set; } = [];
}
