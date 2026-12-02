using ZauberCMS.Core.Content.Models;

namespace ZauberCMS.Components.Editors.Models;

/// <summary>
/// What one Block List editor shows: its blocks in order and the element types they use. Immutable: every operation
/// returns a new state. Which blocks were changed is not tracked here; edits go into the editor's
/// <see cref="ContentEditScope"/>, and the list's order is the property value.
/// </summary>
public record BlockListState
{
    public List<Content> Items { get; init; } = [];
    public Dictionary<Guid, ContentType> ContentTypes { get; init; } = [];

    /// <summary>Adds a block at <paramref name="insertAtIndex"/>, or at the end.</summary>
    public BlockListState AddItem(Content content, int? insertAtIndex = null)
    {
        var newItems = new List<Content>(Items);
        if (insertAtIndex is >= 0 && insertAtIndex.Value <= newItems.Count)
        {
            newItems.Insert(insertAtIndex.Value, content);
        }
        else
        {
            newItems.Add(content);
        }

        return this with { Items = newItems };
    }

    /// <summary>Replaces the block with the same id; an unknown block changes nothing.</summary>
    public BlockListState UpdateItem(Content content)
    {
        var index = Items.FindIndex(x => x.Id == content.Id);
        if (index < 0) return this;

        var newItems = new List<Content>(Items) { [index] = content };
        return this with { Items = newItems };
    }

    /// <summary>Removes the block. The save deletes it, with the blocks inside it, once nothing lists it.</summary>
    public BlockListState DeleteItem(Guid contentId)
    {
        if (Items.All(x => x.Id != contentId)) return this;
        return this with { Items = Items.Where(x => x.Id != contentId).ToList() };
    }

    /// <summary>Moves the block at <paramref name="oldIndex"/> to <paramref name="newIndex"/>.</summary>
    public BlockListState ReorderItems(int oldIndex, int newIndex)
    {
        if (oldIndex < 0 || oldIndex >= Items.Count || newIndex < 0 || newIndex >= Items.Count || oldIndex == newIndex)
        {
            return this;
        }

        var newItems = new List<Content>(Items);
        var item = newItems[oldIndex];
        newItems.RemoveAt(oldIndex);
        newItems.Insert(newIndex, item);
        return this with { Items = newItems };
    }

    /// <summary>Adds or replaces an element type, for previews.</summary>
    public BlockListState SetContentType(ContentType contentType)
    {
        var newContentTypes = new Dictionary<Guid, ContentType>(ContentTypes)
        {
            [contentType.Id] = contentType
        };

        return this with { ContentTypes = newContentTypes };
    }

    /// <summary>The block ids in order: the property value.</summary>
    public List<Guid> GetSerializedIds() => Items.Select(x => x.Id).ToList();

    /// <summary>
    /// The blocks shown open (their preview, or the blocks inside them, under their row; UI redesign R4.5). Kept for the
    /// editor's session only: nothing is stored, and every block starts closed (guide §8.2).
    /// </summary>
    public HashSet<Guid> Expanded { get; init; } = [];

    /// <summary>Whether the block's row is open.</summary>
    public bool IsExpanded(Guid contentId) => Expanded.Contains(contentId);

    /// <summary>Opens or closes one block's row.</summary>
    public BlockListState SetExpanded(Guid contentId, bool expanded)
    {
        if (expanded == Expanded.Contains(contentId)) return this;
        var newExpanded = new HashSet<Guid>(Expanded);
        if (expanded)
        {
            newExpanded.Add(contentId);
        }
        else
        {
            newExpanded.Remove(contentId);
        }

        return this with { Expanded = newExpanded };
    }

    /// <summary>Whether any block in the list is open: the list's one toggle then says "Collapse all", else "Expand all".</summary>
    public bool AnyExpanded => Items.Any(x => Expanded.Contains(x.Id));

    /// <summary>Opens every block of the list (<paramref name="expanded"/> true) or closes them all; the order stays.</summary>
    public BlockListState SetAllExpanded(bool expanded) =>
        this with { Expanded = expanded ? Items.Select(x => x.Id).ToHashSet() : [] };
}
