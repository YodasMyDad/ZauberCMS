using Microsoft.AspNetCore.Components.Forms;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Core.Providers;

public interface IStorageProvider
{
    /// <summary>
    /// Saves the file
    /// </summary>
    /// <param name="browserFile"></param>
    /// <param name="existingMedia"></param>
    /// <param name="parentFolderName"></param>
    /// <param name="overwrite"></param>
    public Task<HandlerResult<Media.Models.Media>> SaveFile(IBrowserFile browserFile, Media.Models.Media? existingMedia = null, string? parentFolderName = null, bool overwrite = true);
    
    /// <summary>
    /// Deletes the file and what the provider made from it (the disk provider removes the image's resized copies,
    /// Roadmap D63). A permanent media delete calls it before the commit; an exception rolls the delete back.
    /// </summary>
    /// <param name="url"></param>
    public Task<bool> DeleteFile(string? url);

    /// <summary>
    /// Checks to determine if a file can be used
    /// </summary>
    /// <param name="browserFile"></param>
    /// <param name="onlyImages"></param>
    public Task<HandlerResult<Media.Models.Media>> CanUseFile(IBrowserFile browserFile, bool onlyImages = false);

    /// <summary>
    /// Opens a stored file for reading, by the media item's <c>Url</c>; <c>null</c> when there is no such file. The
    /// caller disposes the stream. ZauberCMS reads files back only in the one-off check of the image sizes recorded
    /// before they were read as shown (ZA-405, Roadmap D290). A provider that cannot read its files back keeps this
    /// default, which throws <see cref="NotSupportedException"/>; that check then leaves the items and tries again
    /// each day.
    /// </summary>
    /// <param name="url">The media item's <c>Url</c>, as <see cref="SaveFile"/> set it.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <exception cref="NotSupportedException">The provider cannot read its files back.</exception>
    public Task<Stream?> OpenFileAsync(string url, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException($"{GetType().FullName} cannot read its files back (IStorageProvider.OpenFileAsync).");

}