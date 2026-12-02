using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Editors.Models;

/// <summary>
/// The way from a page (or a block) down to a block inside it, through its block lists (UI redesign R4.12, R4.14): the
/// list each level is in and the block there. A refused save names a block's problem by it ("Page sections › Our
/// services › Tabs: …", bl-27), and a summary link or a container's child link opens the block panels along it.
/// </summary>
internal static class BlockPaths
{
    /// <summary>One step down: the block list (its property's id on the item that holds it) and the block in it.</summary>
    internal sealed record Step(Guid PropertyId, Guid BlockId);

    /// <summary>
    /// The steps from <paramref name="from"/> down to <paramref name="target"/>, or null when none of its block lists
    /// reaches it (a block removed since). Read a level at a time, each level's blocks by <paramref name="load"/> (the
    /// edit's drafts first, then the database), at most <see cref="BlockLimits.MaxDepth"/> levels down. A value that is
    /// not a block list, or ids that are not blocks (a picked page), lead nowhere.
    /// </summary>
    internal static async Task<List<Step>?> FindAsync(Content from, Guid target,
        Func<IReadOnlyCollection<Guid>, Task<IReadOnlyDictionary<Guid, Content>>> load)
    {
        var level = new List<(Content Item, List<Step> Path)> { (from, []) };
        var seen = new HashSet<Guid> { from.Id };
        for (var depth = 0; depth < BlockLimits.MaxDepth && level.Count > 0; depth++)
        {
            var next = new List<(Guid Id, List<Step> Path)>();
            foreach (var (item, path) in level)
            {
                foreach (var value in item.PropertyData)
                {
                    if (!BlockListValue.TryParse(value.Value, out var list) || list == null)
                    {
                        continue;
                    }

                    foreach (var id in list.ContentIds)
                    {
                        List<Step> steps = [.. path, new Step(value.ContentTypePropertyId, id)];
                        if (id == target)
                        {
                            return steps;
                        }

                        if (seen.Add(id))
                        {
                            next.Add((id, steps));
                        }
                    }
                }
            }

            if (next.Count == 0)
            {
                return null;
            }

            var loaded = await load(next.Select(n => n.Id).ToList());
            level = next.Where(n => loaded.ContainsKey(n.Id)).Select(n => (loaded[n.Id], n.Path)).ToList();
        }

        return null;
    }

    /// <summary>
    /// The names along <paramref name="steps"/> from <paramref name="from"/>, then <paramref name="field"/>'s: the page's
    /// list's property name, each block's label in its list, … and the field's name, joined by <paramref name="join"/>
    /// ("Page sections › Before you visit › Is the studio step-free? › Getting here › Link", bl-27: the lists inside the
    /// blocks are not named, the blocks say where). <paramref name="typeOf"/> gives an item's content type's properties
    /// with its compositions'; <paramref name="labelOf"/> a block's label at its place (its template's, else its name,
    /// else its place in words).
    /// </summary>
    internal static async Task<string> LabelAsync(Content from, IReadOnlyList<Step> steps, Guid? field,
        Func<IReadOnlyCollection<Guid>, Task<IReadOnlyDictionary<Guid, Content>>> load,
        Func<Guid, Task<IReadOnlyList<PropertyType>>> typeOf,
        Func<Content, int, Task<string>> labelOf,
        Func<string, string, string> join)
    {
        var names = new List<string>();
        var owner = from;
        var blocks = await load(steps.Select(s => s.BlockId).ToList());
        foreach (var step in steps)
        {
            if (ReferenceEquals(owner, from))
            {
                var property = (await typeOf(owner.ContentTypeId)).FirstOrDefault(p => p.Id == step.PropertyId);
                names.Add(property?.Name ?? property?.Alias ?? string.Empty);
            }

            if (!blocks.TryGetValue(step.BlockId, out var block))
            {
                break;
            }

            var value = owner.PropertyData.FirstOrDefault(v => v.ContentTypePropertyId == step.PropertyId)?.Value;
            var index = BlockListValue.TryParse(value, out var list) && list != null
                ? list.ContentIds.ToList().IndexOf(step.BlockId)
                : 0;
            names.Add(await labelOf(block, Math.Max(index, 0)));
            owner = block;
        }

        if (field is { } fieldId && fieldId != Guid.Empty)
        {
            var property = (await typeOf(owner.ContentTypeId)).FirstOrDefault(p => p.Id == fieldId);
            if (property != null)
            {
                names.Add(property.Name ?? property.Alias ?? string.Empty);
            }
        }

        var shown = names.Where(n => n.Length > 0).ToList();
        return shown.Count == 0 ? string.Empty : shown.Aggregate(join);
    }
}
