using ZauberCMS.Core.Content.Models;

namespace ZauberCMS.Core.Content.Interfaces;

/// <summary>
/// Where the signed-in user's copied blocks are kept (UI redesign R4.9, RV-466). The default (ZauberCMS.Components)
/// keeps them in the browser's local storage, per user, with no expiry: a block copied again replaces its entry, and the
/// 20 newest are kept. A site that wants the clipboard to follow a user between browsers registers its own (on the
/// server) after <c>AddZauberCms</c>. One per circuit (scoped).
/// </summary>
public interface IBlockClipboardStore
{
    /// <summary>The entries, newest first; none when the store cannot be read.</summary>
    Task<IReadOnlyList<BlockClipboardEntry>> GetEntriesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Keeps <paramref name="entry"/> as the newest (an entry of the same block is replaced). False when it could not
    /// be kept (no room): nothing is kept of it.
    /// </summary>
    Task<bool> AddAsync(BlockClipboardEntry entry, CancellationToken cancellationToken = default);

    /// <summary>Removes the entries with these ids.</summary>
    Task RemoveAsync(IReadOnlyCollection<Guid> entryIds, CancellationToken cancellationToken = default);

    /// <summary>Raised after an entry was added or removed through this store.</summary>
    event EventHandler? Changed;
}
