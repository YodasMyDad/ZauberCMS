using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Shared.Models;
using MediaItem = ZauberCMS.Core.Media.Models.Media;

namespace ZauberCMS.Admin.E2E.Infrastructure;

/// <summary>
/// The site's media service as it is, except that a test can make the list of one folder fail to load
/// (<see cref="FailFolder"/>): the folder view's and the media picker's "could not be loaded" with Retry (UI redesign R6.1,
/// R6.6; mock-ups screens-05-12/s07-h, editors/e05-h). Only queries of that folder's items fail (a query whose where
/// clause takes an item in it), so a test of its own folder touches no other test's.
/// </summary>
public sealed class FailableMediaService(IMediaService inner) : IMediaService
{
    private static readonly object Gate = new();
    private static readonly HashSet<Guid> Failing = [];

    /// <summary>The items of <paramref name="folderId"/> fail to load until the result is disposed.</summary>
    public static IDisposable FailFolder(Guid folderId)
    {
        lock (Gate)
        {
            Failing.Add(folderId);
        }

        return new Undo(folderId);
    }

    private static bool Fails(QueryMediaParameters parameters)
    {
        Guid[] failing;
        lock (Gate)
        {
            failing = [.. Failing];
        }

        if (failing.Length == 0 || parameters.WhereClause == null || parameters.Ids.Count != 0)
        {
            return false;
        }

        var where = parameters.WhereClause.Compile();
        return failing.Any(id => where(new MediaItem { Name = string.Empty, ParentId = id }));
    }

    public Task<PaginatedList<MediaItem>> QueryMediaAsync(QueryMediaParameters parameters, CancellationToken cancellationToken = default) =>
        Fails(parameters)
            ? throw new InvalidOperationException("The test made this folder's items fail to load (FailableMediaService).")
            : inner.QueryMediaAsync(parameters, cancellationToken);

    public Task<MediaItem?> GetMediaAsync(GetMediaParameters parameters, CancellationToken cancellationToken = default) =>
        inner.GetMediaAsync(parameters, cancellationToken);

    public Task<HandlerResult<MediaItem>> SaveMediaAsync(SaveMediaParameters parameters, CancellationToken cancellationToken = default) =>
        inner.SaveMediaAsync(parameters, cancellationToken);

    public Task<HandlerResult<MediaItem>> DeleteMediaAsync(DeleteMediaParameters parameters, CancellationToken cancellationToken = default) =>
        inner.DeleteMediaAsync(parameters, cancellationToken);

    public Task<HandlerResult<MediaItem>> RestoreMediaAsync(RestoreMediaParameters parameters, CancellationToken cancellationToken = default) =>
        inner.RestoreMediaAsync(parameters, cancellationToken);

    public Task<HandlerResult<int?>> EmptyMediaRecycleBinAsync(EmptyMediaRecycleBinParameters parameters, CancellationToken cancellationToken = default) =>
        inner.EmptyMediaRecycleBinAsync(parameters, cancellationToken);

    public Task<List<MediaUsage>> GetMediaUsageAsync(GetMediaUsageParameters parameters, CancellationToken cancellationToken = default) =>
        inner.GetMediaUsageAsync(parameters, cancellationToken);

    public Task<bool> HasChildMediaAsync(HasChildMediaParameters parameters, CancellationToken cancellationToken = default) =>
        inner.HasChildMediaAsync(parameters, cancellationToken);

    public Task<TreeLevel<MediaItem>> GetMediaTreeLevelAsync(MediaTreeLevelParameters parameters, CancellationToken cancellationToken = default) =>
        inner.GetMediaTreeLevelAsync(parameters, cancellationToken);

    public Task<Dictionary<string, Guid>> GetRestrictedMediaUrlsAsync(GetRestrictedMediaUrlsParameters parameters, CancellationToken cancellationToken = default) =>
        inner.GetRestrictedMediaUrlsAsync(parameters, cancellationToken);

    public Task<Dictionary<string, RestrictedMediaEntry>> GetRestrictedMediaAccessAsync(GetRestrictedMediaUrlsParameters parameters, CancellationToken cancellationToken = default) =>
        inner.GetRestrictedMediaAccessAsync(parameters, cancellationToken);

    private sealed class Undo(Guid folderId) : IDisposable
    {
        public void Dispose()
        {
            lock (Gate)
            {
                Failing.Remove(folderId);
            }
        }
    }
}
