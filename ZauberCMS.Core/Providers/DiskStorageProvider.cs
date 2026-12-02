using System.Text.RegularExpressions;
using ImageResize.Core.Configuration;
using ImageResize.Core.Extensions;
using ImageResize.Core.Interfaces;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ZauberCMS.Core.Data.Interfaces;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Media;
using ZauberCMS.Core.Settings;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Core.Providers;

public class DiskStorageProvider(
    IWebHostEnvironment env,
    IDataService dataService,
    IOptions<ZauberSettings> settings,
    IImageResizerService imageResizerService,
    IStringLocalizer<ZauberText> text,
    ILogger<DiskStorageProvider>? logger = null,
    IOptions<ImageResizeOptions>? imageResizeOptions = null)
    : IStorageProvider
{
    private readonly ZauberSettings _settings = settings.Value;
    private readonly ILogger _logger = logger ?? NullLogger<DiskStorageProvider>.Instance;

    /// <summary>
    /// Removes the resized copies ImageResize made of the file at <paramref name="url"/> (D63, ZA-155): they are the
    /// image too, and a file removed for good must not live on in the cache.
    /// </summary>
    private void RemoveResizedCopies(string url)
    {
        if (imageResizeOptions != null)
        {
            ResizedImageCache.RemoveCopies(imageResizeOptions.Value, url, _logger);
        }
    }

    /// <inheritdoc />
    public async Task<HandlerResult<Media.Models.Media>> CanUseFile(IBrowserFile file, bool onlyImages = false)
    {
        var globalSettingsRequest = await dataService.GetGlobalSettings();

        var result = new HandlerResult<Media.Models.Media> { Success = true };

        if (onlyImages && !file.IsImage())
        {
            result.Messages.Add(new ResultMessage
            {
                Message = text["media_fileMustBeImage"],
                MessageType = ResultMessageType.Error
            });
            result.Success = false;
        }
        else
        {
            // Check allowed filetypes
            var fileExtension = Path.GetExtension(file.Name).ToLowerInvariant();
            if (globalSettingsRequest.AllowedFileTypes.Contains(fileExtension))
            {
                if (file.Size > globalSettingsRequest.MaxUploadFileSizeInBytes)
                {
                    // The limit said, so the editor knows what fits (R6.2, mock-up screens-05-12/s07-d)
                    result.Messages.Add(new ResultMessage
                    {
                        Message = text["media_fileTooLargeLimit", Megabytes(globalSettingsRequest.MaxUploadFileSizeInBytes)],
                        MessageType = ResultMessageType.Error
                    });
                    result.Success = false;
                }
                else if (!await MagicBytesMatchExtension(file, fileExtension, globalSettingsRequest.MaxUploadFileSizeInBytes))
                {
                    result.Messages.Add(new ResultMessage
                    {
                        Message = text["media_fileContentsMismatch"],
                        MessageType = ResultMessageType.Error
                    });
                    result.Success = false;
                }
            }
            else
            {
                result.Messages.Add(new ResultMessage
                {
                    Message = text["media_fileNotAllowed"],
                    MessageType = ResultMessageType.Error
                });
                result.Success = false;
            }
        }

        return result;
    }

    // A size in megabytes as the limit is set (Global settings' maximum upload size): "20 MB", "1.5 MB"
    private string Megabytes(long bytes) =>
        text["media_fileSizeMegabytes", (bytes / (1024d * 1024d)).ToString("0.##", System.Globalization.CultureInfo.CurrentCulture)];

    // Defence in depth on top of the extension allow-list: the name is chosen by the uploader, so the first
    // bytes are compared with what the extension promises (UploadContentCheck).
    private static async Task<bool> MagicBytesMatchExtension(IBrowserFile file, string extension, long maxBytes)
    {
        var buffer = new byte[UploadContentCheck.HeadLength];
        int read;
        try
        {
            await using var stream = file.OpenReadStream(maxBytes);
            read = await stream.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false);
        }
        catch
        {
            return false;
        }

        return UploadContentCheck.Matches(extension, buffer.AsSpan(0, read));
    }

    /// <inheritdoc />
    /// <remarks>Only a file under the web root; any other address, or a file that is not there, gives <c>null</c>.</remarks>
    public Task<Stream?> OpenFileAsync(string url, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (url.IsNullOrWhiteSpace() || !TryResolveUnderWebRoot(url, out var fullFilePath) || !File.Exists(fullFilePath))
        {
            return Task.FromResult<Stream?>(null);
        }

        try
        {
            return Task.FromResult<Stream?>(new FileStream(fullFilePath, FileMode.Open, FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete, 81920, useAsync: true));
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException or NotSupportedException)
        {
            // Removed in the meantime, or a name no file can have (a NotSupportedException from this provider must
            // not read as the interface's "cannot read its files back")
            return Task.FromResult<Stream?>(null);
        }
    }

    /// <inheritdoc />
    public Task<bool> DeleteFile(string? url)
    {
        return Task.Run(() =>
        {
            if (url.IsNullOrWhiteSpace())
            {
                return false;
            }

            if (!TryResolveUnderWebRoot(url, out var fullFilePath))
            {
                return false;
            }

            if (File.Exists(fullFilePath))
            {
                File.Delete(fullFilePath);
                RemoveResizedCopies(url!);
                RemoveEmptyUploadFolder(Path.GetDirectoryName(fullFilePath));
                return true;
            }

            RemoveResizedCopies(url!);
            return false;
        });
    }

    /// <inheritdoc />
    public async Task<HandlerResult<Media.Models.Media>> SaveFile(IBrowserFile file,
        Media.Models.Media? existingMedia = null, string? folderName = null, bool overwrite = true)
    {
        var result = await CanUseFile(file);
        if (!result.Success)
        {
            // Named: a caller that shows the refusal on its own (the item page, a plugin, a starter kit's import) says
            // which file it was; the upload's list names each file itself, from CanUseFile's reasons (R6.2)
            foreach (var message in result.Messages)
            {
                message.Message = text["media_fileRefused", file.Name, message.Message];
            }
        }
        else
        {
            // Clear any messages
            result.Messages.Clear();

            try
            {
                var media = new Media.Models.Media();
                if (existingMedia != null)
                {
                    media = existingMedia;
                }

                if (string.IsNullOrEmpty(media.Name))
                {
                    media.Name = file.Name;
                }

                if (!folderName.IsNullOrWhiteSpace() && !IsSafeFolderSegment(folderName))
                {
                    result.AddMessage(text["media_invalidFolderName"], ResultMessageType.Error);
                    result.Success = false;
                    return result;
                }

                var relativePath = folderName.IsNullOrWhiteSpace()
                    ? Path.Combine(_settings.UploadFolderName ?? "media", media.Id.ToString())
                    : Path.Combine(_settings.UploadFolderName ?? "media", folderName);

                if (!TryResolveUnderWebRoot(relativePath, out var dirToSave))
                {
                    result.AddMessage(text["media_invalidUploadPath"], ResultMessageType.Error);
                    result.Success = false;
                    return result;
                }

                var di = new DirectoryInfo(dirToSave);
                if (!di.Exists)
                {
                    di.Create();
                }
                
                // Sanitize the filename for URL safety while preserving the extension
                var sanitizedFileName = SanitizeFileName(file.Name);
                
                var globalSettingsRequest = await dataService.GetGlobalSettings();
                var filePath = Path.Combine(dirToSave, sanitizedFileName);
                await using (var stream = file.OpenReadStream(globalSettingsRequest.MaxUploadFileSizeInBytes))
                {
                    if (Path.GetExtension(sanitizedFileName).Equals(".svg", StringComparison.OrdinalIgnoreCase))
                    {
                        // An SVG can carry script; only a cleaned copy is stored (SvgSanitizer).
                        using var buffered = new MemoryStream();
                        await stream.CopyToAsync(buffered);
                        buffered.Position = 0;
                        if (!SvgSanitizer.TrySanitize(buffered, out var svg))
                        {
                            result.AddMessage(text["media_invalidSvg"], ResultMessageType.Error);
                            result.Success = false;
                            return result;
                        }

                        await File.WriteAllTextAsync(filePath, svg);
                    }
                    else if (file.IsImage())
                    {
                        using var image = await stream.OverMaxSizeCheckAsync(globalSettingsRequest.MaxImageSizeInPixels, imageResizerService);
                        await image.SaveAsync(filePath);
                        media.Width = image.Width;
                        media.Height = image.Height;
                    }
                    else
                    {
                        // Straight to the file: buffering in memory held about twice the file's size per upload
                        // (ZA-084). A failed copy (too large, the browser went away) leaves no partial file.
                        try
                        {
                            await using var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write,
                                FileShare.None, 81920, useAsync: true);
                            await stream.CopyToAsync(fileStream);
                        }
                        catch
                        {
                            TryDeleteFile(filePath);
                            throw;
                        }
                    }
                }

                media.Url = Path.Combine(relativePath, sanitizedFileName).Replace("\\", "/");
                // A file written over another of the same name: the old image's copies go with it
                RemoveResizedCopies(media.Url);
                media.FileSize = file.Size;
                media.MediaType = file.Name.ToFileType();
                result.Entity = media;
            }
            catch (Exception ex)
            {
                // Logged with the detail; the editor gets a message without server paths or internals (ZA-084)
                _logger.LogError(ex, "Saving the uploaded file {FileName} failed", file.Name);
                result.AddMessage(text["media_fileNotSaved"], ResultMessageType.Error);
                result.Success = false;
            }

            return result;
        }

        return result;
    }

    private void TryDeleteFile(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Could not remove the partly written file {Path}", path);
        }
    }

    /// <summary>
    /// Each upload has its own folder (<c>media/{id}/</c>): once its file is gone, the empty folder goes too.
    /// Never the upload folder itself, and nothing outside it.
    /// </summary>
    private void RemoveEmptyUploadFolder(string? directory)
    {
        if (directory.IsNullOrWhiteSpace() ||
            !TryResolveUnderWebRoot(_settings.UploadFolderName ?? "media", out var uploadRoot))
        {
            return;
        }

        var uploadRootWithSep = uploadRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var full = Path.GetFullPath(directory!);
        if (!full.StartsWith(uploadRootWithSep, StringComparison.OrdinalIgnoreCase) ||
            !Directory.Exists(full) || Directory.EnumerateFileSystemEntries(full).Any())
        {
            return;
        }

        try
        {
            Directory.Delete(full);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Something was written to it in the meantime, or it can't be removed: the file is gone, keep the folder
        }
    }

    private bool TryResolveUnderWebRoot(string relativeOrUrlPath, out string fullPath)
    {
        var rootFull = Path.GetFullPath(env.WebRootPath);
        var rootWithSep = rootFull.EndsWith(Path.DirectorySeparatorChar)
            ? rootFull
            : rootFull + Path.DirectorySeparatorChar;

        var normalised = relativeOrUrlPath.TrimStart('/', '\\').Replace('/', Path.DirectorySeparatorChar);

        try
        {
            var combined = Path.Combine(rootFull, normalised);
            fullPath = Path.GetFullPath(combined);
        }
        catch
        {
            fullPath = string.Empty;
            return false;
        }

        return fullPath.StartsWith(rootWithSep, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsSafeFolderSegment(string segment)
    {
        if (string.IsNullOrWhiteSpace(segment)) return false;
        if (segment.Contains("..")) return false;
        if (Path.IsPathRooted(segment)) return false;
        if (segment.IndexOfAny(['/', '\\', ':', '*', '?', '"', '<', '>', '|']) >= 0) return false;
        if (segment.Any(char.IsControl)) return false;
        return true;
    }

    /// <summary>
    /// Sanitizes a filename to be URL-safe by replacing spaces and special characters.
    /// Preserves the file extension.
    /// </summary>
    /// <param name="fileName">The original filename</param>
    /// <returns>A sanitized filename safe for URLs</returns>
    private static string SanitizeFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return fileName;
        }

        // Get the extension and name separately
        var extension = Path.GetExtension(fileName);
        var nameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);

        // Replace spaces with hyphens
        nameWithoutExtension = nameWithoutExtension.Replace(" ", "-");

        // Remove or replace characters that are not alphanumeric, hyphens, or underscores
        // Keep dots for versioned filenames like "file.v2.txt"
        nameWithoutExtension = Regex.Replace(nameWithoutExtension, @"[^a-zA-Z0-9\-_\.]", "-");

        // Replace multiple consecutive hyphens with a single hyphen
        nameWithoutExtension = Regex.Replace(nameWithoutExtension, @"-+", "-");

        // Remove leading and trailing hyphens
        nameWithoutExtension = nameWithoutExtension.Trim('-');

        // Reconstruct the filename with the extension
        return $"{nameWithoutExtension}{extension}";
    }

    /*public Task<Media.Models.Media> ToMedia(FileSaveResult fileSaveResult, Guid? id = null, Guid? parentId = null)
    {
        return Task.Run(() =>
        {
            var mediaItem = new Media.Models.Media
            {
                FileSize = fileSaveResult.FileSize ?? fileSaveResult.OriginalFile?.Size ?? 0,
                Name = fileSaveResult.Name ?? fileSaveResult.OriginalFile?.Name
            };
            if (id != null)
            {
                mediaItem.Id = id.Value;
            }
            if (parentId != null)
            {
                mediaItem.ParentId = parentId.Value;
            }
            mediaItem.Width = fileSaveResult.Width;
            mediaItem.Height = fileSaveResult.Height;
            mediaItem.MediaType = fileSaveResult.MediaType ?? fileSaveResult.OriginalFile?.Name.ToFileType() ?? MediaType.Unknown;
            mediaItem.DateCreated = DateTime.UtcNow;
            mediaItem.Url = fileSaveResult.SavedFileUrl;
            return mediaItem;
        });
    }*/
}