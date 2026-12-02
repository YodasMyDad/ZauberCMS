using System.Text.RegularExpressions;
using ZauberCMS.Core.Content.Mapping;
using ZauberCMS.Core.Content.Models;

namespace ZauberCMS.Components.Editors.Models;

/// <summary>
/// The unsaved block edits of one content editor (Docs/BlockListEditor.md). The page's editor holds the root scope.
/// Opening a block opens a child scope of the editor it was opened from: what is edited there, blocks inside it
/// included, stays in that scope until its editor is saved (<see cref="Commit"/>, into the parent scope) or cancelled
/// (<see cref="Rollback"/>, gone). Nothing reaches the database until the page is saved, and then every block edit
/// goes in that one save (<c>IContentService.SaveContentAsync</c> with the root scope's <see cref="Drafts"/> as <c>Blocks</c>).
/// <para>
/// Which blocks a list holds, and their order, lives in the list's property value on the item that owns it, as it
/// always did; a scope only holds the edited blocks themselves. A block that was removed, or whose edit was cancelled
/// further up, is simply no longer reached and is ignored by the save.
/// </para>
/// A property editor that hosts nested content gets the scope of the editor it sits in as a cascading parameter.
/// Belongs to one circuit; not thread-safe.
/// </summary>
public sealed partial class ContentEditScope
{
    private const int MaxPreviewDepth = 20;

    private readonly Dictionary<Guid, Content> _drafts = new();

    // The problems of blocks left with errors (UI redesign R4.12): by block id, an empty list for a block left valid
    // since, which hides an older entry further up
    private readonly Dictionary<Guid, IReadOnlyList<BlockProblem>> _problems = new();

    // The blocks each block with problems sits in, from the page down: which rows say "Contains problems" and which
    // lists count it (UI redesign R4.6)
    private readonly Dictionary<Guid, IReadOnlyList<Guid>> _ancestors = new();

    // The block lists of this scope's editor, by the property they edit (UI redesign R4.14)
    private readonly Dictionary<Guid, IBlockListOpener> _lists = new();

    // Committed or rolled back: what the editor that left it waits for (UI redesign R4.4)
    private readonly TaskCompletionSource _settled = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private ContentEditScope(ContentEditScope? parent)
    {
        Parent = parent;
        Depth = parent == null ? 0 : parent.Depth + 1;
    }

    /// <summary>The scope of a page's (or other root item's) editor.</summary>
    public static ContentEditScope CreateRoot() => new(null);

    /// <summary>The scope this one commits into; null for the root.</summary>
    public ContentEditScope? Parent { get; }

    /// <summary>
    /// How many block levels this scope is below the page: 0 for the root (the page's editor), 1 for a block opened
    /// from the page, and so on. A block list in an editor with this scope holds blocks at level
    /// <c>Depth + 1</c>, so at <see cref="ZauberCMS.Core.Content.Models.BlockLimits.MaxDepth"/> it adds none (UI redesign R4.13).
    /// </summary>
    public int Depth { get; }

    /// <summary>Committed or rolled back; it takes no more edits.</summary>
    public bool IsClosed { get; private set; }

    /// <summary>The blocks edited in this scope (and committed into it from its children).</summary>
    public IReadOnlyCollection<Content> Drafts => _drafts.Values;

    /// <summary>A scope for an editor opened from this one.</summary>
    public ContentEditScope BeginChild()
    {
        ThrowIfClosed();
        return new ContentEditScope(this);
    }

    /// <summary>The newest unsaved values of a block, from this scope or the scopes it sits in; null when the block
    /// has not been edited (read it from the database).</summary>
    public Content? GetDraft(Guid id)
    {
        for (var scope = this; scope != null; scope = scope.Parent)
        {
            if (scope._drafts.TryGetValue(id, out var draft)) return draft;
        }

        return null;
    }

    /// <summary>Records the block's new values in this scope. The object is kept as it is: don't change it after.</summary>
    public void SetDraft(Content draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ThrowIfClosed();
        _drafts[draft.Id] = draft;
    }

    /// <summary>Keeps this scope's edits: they move to the parent scope. Does nothing if already closed.</summary>
    public void Commit()
    {
        if (IsClosed) return;
        if (Parent == null) throw new InvalidOperationException("The root scope is saved, not committed.");
        Parent.ThrowIfClosed();
        foreach (var (id, draft) in _drafts)
        {
            Parent._drafts[id] = draft;
        }

        // A block's problems go with its values (R4.12): the marks commit and roll back with the scope
        var updatedIds = _problems.Count > 0 ? _problems.Keys.ToList() : null;
        foreach (var (id, problems) in _problems)
        {
            Parent._problems[id] = problems;
        }

        foreach (var (id, ancestors) in _ancestors)
        {
            Parent._ancestors[id] = ancestors;
        }

        Close();
        if (updatedIds != null)
        {
            Parent.OnProblemsChanged(updatedIds);
        }
    }

    /// <summary>Drops this scope's edits, those of blocks inside it included. Does nothing if already closed.</summary>
    public void Rollback()
    {
        if (IsClosed) return;
        if (Parent == null) throw new InvalidOperationException("The root scope is discarded, not rolled back.");
        Close();
    }

    /// <summary>
    /// A copy of <paramref name="item"/> for a block preview: <c>PendingBlockListChanges[alias]</c> holds the unsaved
    /// blocks whose ids appear in that property's value, in whatever format the editor stores them (copies of their
    /// own, all the way down), so a preview that calls
    /// <c>GetBlocks(alias, contentService, includePendingChanges: true)</c> shows the edits before the page is saved.
    /// </summary>
    public Content CreatePreviewCopy(Content item) => CreatePreviewCopy(item, 0, [item.Id]);

    private Content CreatePreviewCopy(Content item, int depth, HashSet<Guid> path)
    {
        var copy = item.MapToNew();
        copy.ContentType = item.ContentType;
        copy.PropertyData = item.PropertyData;
        if (depth >= MaxPreviewDepth) return copy;

        foreach (var value in item.PropertyData)
        {
            var ids = ParseIds(value.Value);
            if (ids == null) continue;

            Dictionary<Guid, Content>? pending = null;
            foreach (var id in ids)
            {
                var draft = GetDraft(id);
                if (draft == null || !path.Add(id)) continue;
                pending ??= new Dictionary<Guid, Content>();
                pending[id] = CreatePreviewCopy(draft, depth + 1, path);
                path.Remove(id);
            }

            if (pending != null)
            {
                copy.PendingBlockListChanges[value.Alias] = pending;
            }
        }

        return copy;
    }

    // Any GUID in the value: the Block List editor's JSON array, or a custom editor's own format
    [GeneratedRegex("[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}")]
    private static partial Regex GuidPattern();

    private static List<Guid>? ParseIds(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var ids = new List<Guid>();
        foreach (Match match in GuidPattern().Matches(value))
        {
            if (Guid.TryParse(match.Value, out var id) && id != Guid.Empty && !ids.Contains(id)) ids.Add(id);
        }

        return ids.Count == 0 ? null : ids;
    }

    // ---- UI redesign R4.4, R4.12, R4.14: the block panel stack ----

    /// <summary>
    /// What the item this scope's editor edits is called (the page's name, the first crumb of its block panels,
    /// R4.4); set by that editor. Read from the root scope.
    /// </summary>
    internal Func<string?>? ItemName { get; set; }

    /// <summary>
    /// The item this scope's editor is currently editing (its working copy, unsaved edits included), set by that
    /// editor so clipboard count checks (ZA-1357) see unsaved page and open-panel edits.
    /// </summary>
    internal Func<Content?>? CurrentItem { get; set; }

    /// <summary>The scope of the page's editor that this one is under (this one for the root).</summary>
    internal ContentEditScope Root
    {
        get
        {
            var scope = this;
            while (scope.Parent != null)
            {
                scope = scope.Parent;
            }

            return scope;
        }
    }

    /// <summary>
    /// Completes once this scope is committed or rolled back: the editor of a block left keeping its changes waits for
    /// the list under it to have taken them in before the next level goes (Close all, a peek, R4.4).
    /// </summary>
    internal Task Settled => _settled.Task;

    /// <summary>Raised with the affected block IDs when problems in this scope are set, updated, cleared, or committed from a child (ZA-1368).</summary>
    internal event Action<IReadOnlyCollection<Guid>>? ProblemsChanged;

    private void OnProblemsChanged(IReadOnlyCollection<Guid> blockIds) => ProblemsChanged?.Invoke(blockIds);

    /// <summary>
    /// The problems <paramref name="blockId"/> was left with (a block panel left with errors, R4.12), or none: it was
    /// left valid. They commit and roll back with this scope.
    /// </summary>
    internal void SetProblems(Guid blockId, IReadOnlyList<BlockProblem> problems)
    {
        ArgumentNullException.ThrowIfNull(problems);
        ThrowIfClosed();
        _problems[blockId] = problems;
        _ancestors[blockId] = ChainAncestors(blockId);
        OnProblemsChanged([blockId]);
    }

    /// <summary>
    /// As <see cref="SetProblems(Guid, IReadOnlyList{BlockProblem})"/>, for a block this scope's editor is not open on
    /// (the page's save, R4.18): <paramref name="ancestors"/> are the blocks it sits in, from the page down.
    /// </summary>
    internal void SetProblems(Guid blockId, IReadOnlyList<BlockProblem> problems, IReadOnlyList<Guid> ancestors)
    {
        ArgumentNullException.ThrowIfNull(problems);
        ArgumentNullException.ThrowIfNull(ancestors);
        ThrowIfClosed();
        _problems[blockId] = problems;
        _ancestors[blockId] = ancestors;
        OnProblemsChanged([blockId]);
    }

    /// <summary>
    /// The block the editor with this scope is open on (a block panel's), set by that editor once it has loaded it; null
    /// for the page's. The blocks of this scope and those it sits in are where a problem recorded here sits (R4.6).
    /// </summary>
    internal Guid? BlockId { get; set; }

    // The blocks of the panels this scope sits in, from the page down, never the block itself
    private List<Guid> ChainAncestors(Guid rowId)
    {
        var ids = new List<Guid>();
        for (var scope = this; scope != null; scope = scope.Parent)
        {
            if (scope.BlockId is { } id)
            {
                ids.Insert(0, id);
            }
        }

        if (ids.Count > 0 && ids[^1] == rowId)
        {
            ids.RemoveAt(ids.Count - 1);
        }

        return ids;
    }

    /// <summary>The blocks <paramref name="rowId"/> sits in, from the page down, as last recorded with its problems.</summary>
    internal IReadOnlyList<Guid> AncestorsOf(Guid rowId)
    {
        for (var scope = this; scope != null; scope = scope.Parent)
        {
            if (scope._ancestors.TryGetValue(rowId, out var ancestors)) return ancestors;
        }

        return [];
    }

    /// <summary>
    /// Whether a block inside <paramref name="blockId"/> (at any depth) has problems, as this scope sees them: its row
    /// says "Contains problems" (R4.6, bl-27).
    /// </summary>
    internal bool ContainsProblems(Guid blockId) =>
        Problems.Keys.Any(id => id != blockId && AncestorsOf(id).Contains(blockId));

    /// <summary>
    /// How many problems <paramref name="blocks"/> have, theirs and those of every block inside them,
    /// as this scope sees them: a list's "N problems in these blocks" and its tab's count (R4.6, bl-27, bl-28).
    /// </summary>
    internal int ProblemCountWithin(IReadOnlyCollection<Guid> blocks)
    {
        if (blocks.Count == 0) return 0;
        return Problems.Where(p => blocks.Contains(p.Key) || AncestorsOf(p.Key).Any(blocks.Contains))
            .Sum(p => p.Value.Count);
    }

    /// <summary>
    /// Drops the problems the server's check found (<see cref="BlockProblem.Checked"/>) from this scope: the page's
    /// save asks again (R4.18). Problems recorded in a block's panel stay.
    /// </summary>
    internal void ClearChecked()
    {
        List<Guid>? updatedIds = null;
        foreach (var (id, problems) in _problems.ToList())
        {
            if (!problems.Any(p => p.Checked)) continue;
            var kept = problems.Where(p => !p.Checked).ToList();
            if (kept.Count > 0)
            {
                _problems[id] = kept;
            }
            else
            {
                _problems.Remove(id);
                _ancestors.Remove(id);
            }

            updatedIds ??= [];
            updatedIds.Add(id);
        }

        if (updatedIds != null)
        {
            OnProblemsChanged(updatedIds);
        }
    }

    /// <summary>The problems <paramref name="blockId"/> was last left with, in this scope or the scopes it sits in.</summary>
    internal IReadOnlyList<BlockProblem> ProblemsOf(Guid blockId)
    {
        for (var scope = this; scope != null; scope = scope.Parent)
        {
            if (scope._problems.TryGetValue(blockId, out var problems)) return problems;
        }

        return [];
    }

    /// <summary>Every block with problems, as this scope sees them (the newest entry of each block wins).</summary>
    internal IReadOnlyDictionary<Guid, IReadOnlyList<BlockProblem>> Problems
    {
        get
        {
            var all = new Dictionary<Guid, IReadOnlyList<BlockProblem>>();
            for (var scope = this; scope != null; scope = scope.Parent)
            {
                foreach (var (id, problems) in scope._problems)
                {
                    all.TryAdd(id, problems);
                }
            }

            return all.Where(p => p.Value.Count > 0).ToDictionary(p => p.Key, p => p.Value);
        }
    }

    /// <summary>A block list of this scope's editor, for the property it edits (R4.14: a block opened by its path).</summary>
    internal void AddList(Guid propertyId, IBlockListOpener list) => _lists[propertyId] = list;

    /// <summary>The list no longer shows in this scope's editor.</summary>
    internal void RemoveList(Guid propertyId, IBlockListOpener list)
    {
        if (_lists.TryGetValue(propertyId, out var registered) && ReferenceEquals(registered, list))
        {
            _lists.Remove(propertyId);
        }
    }

    /// <summary>The block list of this scope's editor that edits <paramref name="propertyId"/>, or null.</summary>
    internal IBlockListOpener? ListOf(Guid propertyId) => _lists.GetValueOrDefault(propertyId);

    /// <summary>
    /// Where a block's panel opened with this scope goes once it shows (R4.14): the block to open further down, or
    /// itself, and the property to focus there (null: its first field).
    /// </summary>
    internal BlockTarget? Target { get; set; }

    private void Close()
    {
        IsClosed = true;
        _drafts.Clear();
        _problems.Clear();
        _ancestors.Clear();
        _lists.Clear();
        _settled.TrySetResult();
    }

    private void ThrowIfClosed()
    {
        if (IsClosed) throw new InvalidOperationException("This edit scope was already committed or rolled back.");
    }
}
