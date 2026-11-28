using ZauberCMS.Core.Content.Models;

namespace ZauberCMS.Core.Content.Interfaces;

/// <summary>
/// Writes one property editor's value as the plain text a block label shows (<c>{{alias}}</c> in an element type's
/// <see cref="ContentType.BlockLabel"/>). A value whose editor has no formatter is shown by
/// <c>BlockLabelText.FromValue</c>: its text with any HTML removed, the words of a JSON list joined, ids left out.
/// Implement this for an editor whose value means something else to a person (picked items, a date, a code): a
/// public, non-abstract class in a scanned assembly is discovered (constructor injection works), and a site's or
/// plugin's formatter for an editor wins over ZauberCMS's own. Docs/BlockListEditor.md "Block labels".
/// </summary>
public interface IBlockLabelValueFormatter
{
    /// <summary>
    /// The alias of the property editor whose values this writes (<c>IContentProperty.Alias</c>, stored on the
    /// property as <c>PropertyType.ComponentAlias</c>).
    /// </summary>
    string EditorAlias { get; }

    /// <summary>
    /// The value as plain text for a person, or null or empty for nothing. Never markup: the label is shown as text,
    /// so tags would be shown as they are written.
    /// </summary>
    Task<string?> FormatAsync(BlockLabelValueContext context, CancellationToken cancellationToken = default);
}
