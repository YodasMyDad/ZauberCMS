using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Membership.Interfaces;

namespace ZauberCMS.Components.Editors.Models;

/// <summary>
/// The default <see cref="IBlockClipboardStore"/> (UI redesign R4.9, RV-466): the signed-in user's copies in the
/// browser's local storage, under a key made from the SHA-256 of their id (another user on the browser has their own),
/// as Umbraco keeps its clipboard. No expiry; a block copied again replaces its entry; the
/// <see cref="MaxEntries"/> newest are kept. It lasts as long as the browser keeps it: through signing out and
/// restarting, not to another browser. One per circuit.
/// </summary>
public class BrowserBlockClipboardStore(
    IJSRuntime jsRuntime,
    ICurrentUserAccessor currentUser,
    ILogger<BrowserBlockClipboardStore> logger) : IBlockClipboardStore, IAsyncDisposable
{
    /// <summary>How many copies are kept: the oldest go first.</summary>
    internal const int MaxEntries = 20;

    private const string ScriptPath = "./_content/ZauberCMS.Components/js/block-clipboard.js";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private Task<IJSObjectReference>? _scriptTask;
    private bool _disposed;

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public async Task<IReadOnlyList<BlockClipboardEntry>> GetEntriesAsync(CancellationToken cancellationToken = default)
    {
        var key = await KeyAsync(cancellationToken);
        if (key == null) return [];
        var json = await CallAsync<string?>("read", cancellationToken, key);
        if (string.IsNullOrWhiteSpace(json)) return [];
        try
        {
            var stored = JsonSerializer.Deserialize<StoredClipboard>(json, Json);
            if (stored?.Entries == null) return [];
            var entries = stored.Entries
                .Where(e => e is { Blocks.Count: > 0 }
                            && e.Id != Guid.Empty
                            && e.BlockId != Guid.Empty
                            && e.ContentTypeId != Guid.Empty
                            && e.Blocks.All(b => b != null && b.Id != Guid.Empty))
                .DistinctBy(e => e.Id)
                .ToList();
            foreach (var entry in entries)
            {
                entry.Label ??= string.Empty;
                foreach (var block in entry.Blocks)
                {
                    block.Values ??= new();
                }
            }

            return entries;
        }
        catch (JsonException ex)
        {
            // Written by something else, or an older shape it can't read: an empty clipboard, written over by the next copy
            logger.LogDebug(ex, "The block clipboard in the browser could not be read");
            return [];
        }
    }

    /// <inheritdoc />
    public async Task<bool> AddAsync(BlockClipboardEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var entries = (await GetEntriesAsync(cancellationToken))
            .Where(e => e.BlockId != entry.BlockId && e.Id != entry.Id)
            .Prepend(entry)
            .Take(MaxEntries)
            .ToList();
        return await WriteAsync(entries, cancellationToken);
    }

    /// <inheritdoc />
    public async Task RemoveAsync(IReadOnlyCollection<Guid> entryIds, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entryIds);
        var entries = await GetEntriesAsync(cancellationToken);
        var kept = entries.Where(e => !entryIds.Contains(e.Id)).ToList();
        if (kept.Count != entries.Count)
        {
            await WriteAsync(kept, cancellationToken);
        }
    }

    private async Task<bool> WriteAsync(List<BlockClipboardEntry> entries, CancellationToken cancellationToken)
    {
        var key = await KeyAsync(cancellationToken);
        if (key == null) return false;
        var json = entries.Count == 0 ? null : JsonSerializer.Serialize(new StoredClipboard { Entries = entries }, Json);
        var written = await CallAsync<bool>("write", cancellationToken, key, json);
        if (written)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }

        return written;
    }

    // The user's own key: none for nobody signed in (no clipboard)
    private async Task<string?> KeyAsync(CancellationToken cancellationToken)
    {
        var principal = await currentUser.GetPrincipalAsync(cancellationToken);
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return null;
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes("zauber:block-clipboard:" + userId));
        return "zauber-block-clipboard-" + Convert.ToHexStringLower(hash);
    }

    private Task<IJSObjectReference> GetScriptAsync(CancellationToken cancellationToken)
    {
        var existing = _scriptTask;
        if (existing is { IsFaulted: false, IsCanceled: false })
        {
            return existing;
        }

        var task = ImportScriptAsync(cancellationToken);
        _scriptTask = task;
        return task;
    }

    private async Task<IJSObjectReference> ImportScriptAsync(CancellationToken cancellationToken)
    {
        try
        {
            var script = await jsRuntime.InvokeAsync<IJSObjectReference>("import", cancellationToken, ScriptPath);
            if (_disposed)
            {
                await DisposeScriptAsync(script);
                throw new ObjectDisposedException(nameof(BrowserBlockClipboardStore));
            }

            return script;
        }
        catch
        {
            _scriptTask = null;
            throw;
        }
    }

    private async Task<T?> CallAsync<T>(string function, CancellationToken cancellationToken, params object?[] arguments)
    {
        if (_disposed) return default;
        try
        {
            var script = await GetScriptAsync(cancellationToken);
            return await script.InvokeAsync<T>(function, cancellationToken, arguments);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or TaskCanceledException or InvalidOperationException or ObjectDisposedException)
        {
            // No browser to ask (gone, or not drawn yet): nothing read, nothing kept
            logger.LogDebug(ex, "The block clipboard's script did not answer ({Function})", function);
            return default;
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        _disposed = true;
        var task = _scriptTask;
        _scriptTask = null;
        if (task == null) return;
        try
        {
            if (task.IsCompletedSuccessfully)
            {
                await DisposeScriptAsync(task.Result);
            }
            else if (!task.IsFaulted && !task.IsCanceled)
            {
                var script = await task;
                await DisposeScriptAsync(script);
            }
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or TaskCanceledException or ObjectDisposedException or InvalidOperationException)
        {
            // The browser is gone with the circuit
        }
    }

    private static async ValueTask DisposeScriptAsync(IJSObjectReference script)
    {
        try
        {
            await script.DisposeAsync();
        }
        catch (Exception ex) when (ex is JSDisconnectedException or TaskCanceledException or ObjectDisposedException)
        {
            // The browser is gone with the circuit
        }
    }

    /// <summary>What is kept in the browser: a version for a later shape, and the entries, newest first.</summary>
    private sealed class StoredClipboard
    {
        public int Version { get; set; } = 1;
        public List<BlockClipboardEntry> Entries { get; set; } = [];
    }
}
