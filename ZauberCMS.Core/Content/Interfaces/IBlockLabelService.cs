using ZauberCMS.Core.Content.Parameters;

namespace ZauberCMS.Core.Content.Interfaces;

/// <summary>
/// Writes a block's label from its element type's template (<see cref="Models.ContentType.BlockLabel"/>): what the
/// Block List editor names the block by, in the list and in its buttons' names. Scoped and replaceable: a site
/// registers its own after <c>AddZauberCms</c> for other rules (Docs/BlockListEditor.md "Block labels").
/// </summary>
public interface IBlockLabelService
{
    /// <summary>
    /// The label as plain text, at most <c>BlockLabelText.MaxLength</c> characters and an ellipsis; null when the element type has no
    /// template or the template gives no text (every value it names is empty). The caller then names the block by
    /// its name.
    /// </summary>
    Task<string?> GetBlockLabelAsync(GetBlockLabelParameters parameters, CancellationToken cancellationToken = default);
}
