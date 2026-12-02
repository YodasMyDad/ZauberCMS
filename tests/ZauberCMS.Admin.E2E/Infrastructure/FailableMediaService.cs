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
/// clause takes an item in it), so a test of its own folder touches no other test's. Lane p6f: a test can also hold
/// a folder's list (<see cref="HoldFolder"/>: a slow load) or the saves into it (<see cref="HoldSavesInto"/>: a slow
/// upload) until it lets them go.
/// </summary>
public sealed class FailableMediaService(IMediaService inner) : IMediaService
{
    private static readonly object Gate = new();
    private static readonly HashSet<Guid> Failing = [];
    private static readonly Dictionary<Guid, TaskCompletionSource> HeldLists = [];
    private static readonly Dictionary<Guid, TaskCompletionSource> HeldSaves = [];

    /// <summary>Queries of the items of <paramref name="folderId"/> wait until the result is disposed.</summary>
    public static IDisposable HoldFolder(Guid folderId) => Hold(HeldLists, folderId);

    /// <summary>Saves into <paramref name="folderId"/> (an upload's files) wait until the result is disposed.</summary>
    public static IDisposable HoldSavesInto(Guid folderId) => Hold(HeldSaves, folderId);

    private static IDisposable Hold(Dictionary<Guid, TaskCompletionSource> held, Guid folderId)
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (Gate)
        {
            held[folderId] = gate;
        }

        return new Let(() =>
        {
            lock (Gate)
            {
                held.Remove(folderId);
            }

            gate.TrySetResult();
        });
    }

    private static Task? ListHeld(QueryMediaParameters parameters)
    {
        KeyValuePair<Guid, TaskCompletionSource>[] held;
        lock (Gate)
        {
            held = [.. HeldLists];
        }

        if (held.Length == 0 || parameters.WhereClause == null || parameters.Ids.Count != 0)
        {
            return null;
        }

        var where = parameters.WhereClause.Compile();
        return held.FirstOrDefault(h => where(new MediaItem { Name = string.Empty, ParentId = h.Key })).Value?.Task;
    }

    private static Task? SaveHeld(SaveMediaParameters parameters)
    {
        lock (Gate)
        {
            return parameters.ParentFolderId is { } folderId && HeldSaves.TryGetValue(folderId, out var gate) ? gate.Task : null;
        }
    }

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

    public async Task<PaginatedList<MediaItem>> QueryMediaAsync(QueryMediaParameters parameters, CancellationToken cancellationToken = default)
    {
        if (Fails(parameters))
        {
            throw new InvalidOperationException("The test made this folder's items fail to load (FailableMediaService).");
        }

        if (ListHeld(parameters) is { } held)
        {
            await held;
        }

        return await inner.QueryMediaAsync(parameters, cancellationToken);
    }

    public Task<MediaItem?> GetMediaAsync(GetMediaParameters parameters, CancellationToken cancellationToken = default) =>
        inner.GetMediaAsync(parameters, cancellationToken);

    public async Task<HandlerResult<MediaItem>> SaveMediaAsync(SaveMediaParameters parameters, CancellationToken cancellationToken = default)
    {
        if (SaveHeld(parameters) is { } held)
        {
            await held;
        }

        return await inner.SaveMediaAsync(parameters, cancellationToken);
    }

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

    private sealed class Let(Action release) : IDisposable
    {
        public void Dispose() => release();
    }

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
