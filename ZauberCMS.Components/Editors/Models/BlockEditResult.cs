using ZauberCMS.Core.Content.Models;

namespace ZauberCMS.Components.Editors.Models;

/// <summary>
/// What a block's panel (<c>ContentEditor</c> with <c>IsBlockList</c>) gives back when it is kept, with Done, Back, a
/// peek, a crumb or Close all's Keep: its <c>ModalResult.Data</c> (UI redesign R4.10d; Docs/BlockListEditor.md §3, §7).
/// Both are in the edit scope the panel was given by then, so the opener commits that scope and writes the pair into its
/// value (<see cref="BlockListEntry"/>).
/// </summary>
/// <param name="Block">The block's values as the panel left them.</param>
/// <param name="Settings">
/// The block's settings row (a new one when the block had none, or one of another type than its list now gives it), or
/// null when its list gives its type no settings type: a settings row it had is then no longer its.
/// </param>
public sealed record BlockEditResult(Content Block, Content? Settings);
