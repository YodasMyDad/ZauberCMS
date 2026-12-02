namespace ZauberCMS.Core.Media.Models;

/// <summary>
/// One place that points at a media item: a property value of a page or of a member. A use inside a block is the page
/// that holds the block; a block whose chain reaches no page is itself.
/// </summary>
/// <param name="MediaId">The media item that is used.</param>
/// <param name="Source">Where the reference is.</param>
/// <param name="ItemId">The id of the page (the block's page for a use inside a block) or user.</param>
/// <param name="ItemName">Its name, for showing to an editor.</param>
/// <param name="ItemInRecycleBin">The content item or user is itself in the recycle bin.</param>
public sealed record MediaUsage(Guid MediaId, MediaUsageSource Source, Guid ItemId, string? ItemName, bool ItemInRecycleBin);

public enum MediaUsageSource
{
    Content,
    User
}
