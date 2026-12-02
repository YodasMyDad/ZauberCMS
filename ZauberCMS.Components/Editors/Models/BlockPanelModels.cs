namespace ZauberCMS.Components.Editors.Models;

/// <summary>
/// A problem a block was left with (UI redesign R4.12: Back, a peek, a crumb or Close all's Keep leave a block panel
/// with its errors): the property it is about (<see cref="Guid.Empty"/> for one about the block as a whole) and its
/// message. Kept in the <see cref="ContentEditScope"/>, so it commits and rolls back with the block's values.
/// <paramref name="Checked"/>: found by the server's check of the page's blocks (R4.18) rather than in the block's
/// panel; the page's next save asks again, so those are dropped first (<see cref="ContentEditScope.ClearChecked"/>).
/// </summary>
internal sealed record BlockProblem(Guid PropertyId, string Message, bool Checked = false, bool InSettings = false);

/// <summary>
/// Where a block panel goes once it shows (UI redesign R4.14): the block to reach, this panel's own or one inside it,
/// and the property to focus there (null: the block's first field). A summary link and a container's child link open
/// the panels down to it. <paramref name="InSettings"/> distinguishes a settings property when the block type and its
/// settings type share a composition (ZA-1364).
/// </summary>
internal sealed record BlockTarget(Guid BlockId, Guid? PropertyId, bool InSettings = false);

/// <summary>
/// A block list that opens one of its blocks when asked (UI redesign R4.14): each list says so to the scope of the
/// editor it sits in (<see cref="ContentEditScope.AddList"/>), by the property it edits.
/// </summary>
internal interface IBlockListOpener
{
    /// <summary>
    /// Opens <paramref name="blockId"/>, one of the list's blocks, in its panel, which then goes on to
    /// <paramref name="target"/>. Returns once that panel has closed (as the block's Edit does): call it without
    /// waiting from a click that should end at once.
    /// </summary>
    Task OpenBlockAsync(Guid blockId, BlockTarget target);
}
