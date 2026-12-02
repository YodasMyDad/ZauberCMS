namespace ZauberCMS.Core.Content.Models;

/// <summary>
/// A block of a Block List with its settings (UI redesign R4.10e): what <c>GetBlockItems</c> gives a view, in the
/// list's order. Render it with <c>&lt;RenderBlock Content="@item.Block" Settings="@item.Settings" … /&gt;</c>; a block
/// view that implements <c>IContentBlockSettings</c> gets the settings as its <c>Settings</c> parameter.
/// </summary>
/// <param name="Block">The block's own row.</param>
/// <param name="Settings">The block's settings row (of the settings element type its list gives the block's type), or
/// null when it has none.</param>
public sealed record BlockItem(Content Block, Content? Settings);
