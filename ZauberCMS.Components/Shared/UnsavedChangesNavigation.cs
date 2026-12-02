using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;

namespace ZauberCMS.Components.Shared;

/// <summary>
/// Leaves for an address without the unsaved-changes question (ZA-351, Roadmap D261): for a page whose item is gone
/// (binned or deleted, from the page, the tree or by someone else), or one whose changes were saved just before a full
/// page load. Every <see cref="UnsavedChangesGuard"/> lets that one navigation go (a page and the panels over it), and
/// with <c>forceLoad</c> the browser does not ask either. As Umbraco's workspace lets itself be left once its entity
/// is saved, deleted or trashed. Scoped, one per circuit: a plugin's page uses it the same way (Docs/AdminUI.md
/// "Unsaved changes").
/// </summary>
public class UnsavedChangesNavigation : IDisposable
{
    private readonly NavigationManager _navigationManager;
    private readonly IJSRuntime _jsRuntime;
    private readonly CircuitConnectionState? _circuitState;
    private readonly Lock _gate;
    private readonly ConditionalWeakTable<object, object?> _cancelledOwners = new();

    // The one address being left for: let through by every guard asked about it, forgotten once it is reached or
    // another navigation is asked about (always accessed under _gate)
    private string? _leavingFor;

    // An out-of-band navigation deferred while the circuit is disconnected (ZA-1351): runs on OnConnectionUpAsync,
    // replaced by any newer one, and dropped on OnCircuitClosedAsync or when its requesting component disposes
    private PendingNavigation? _pending;

    private sealed record PendingNavigation(string Uri, bool ForceLoad, bool Replace, object? Owner);

    public UnsavedChangesNavigation(NavigationManager navigationManager, IJSRuntime jsRuntime)
        : this(navigationManager, jsRuntime, null)
    {
    }

    internal UnsavedChangesNavigation(NavigationManager navigationManager, IJSRuntime jsRuntime,
        CircuitConnectionState? circuitState)
    {
        _navigationManager = navigationManager;
        _jsRuntime = jsRuntime;
        _circuitState = circuitState;
        _gate = circuitState?.Gate ?? new Lock();
        _navigationManager.LocationChanged += OnLocationChanged;
        if (_circuitState != null)
        {
            _circuitState.ConnectionUp += OnConnectionUpAsync;
            _circuitState.CircuitClosed += OnCircuitClosed;
        }
    }

    /// <summary>
    /// Goes to <paramref name="uri"/> without asking "Discard changes?": nothing on the page is left to save (its item
    /// is gone, or it was just saved). <paramref name="forceLoad"/> and <paramref name="replace"/> are
    /// <see cref="NavigationOptions"/>'s. When the circuit is temporarily disconnected, the navigation is deferred until
    /// it reconnects and dropped if the circuit closes (ZA-1351).
    /// </summary>
    public Task NavigateWithoutAskingAsync(string uri, bool forceLoad = false, bool replace = false) =>
        NavigateWithoutAskingCoreAsync(uri, forceLoad, replace, owner: null);

    /// <summary>
    /// Leaves from an out-of-band <c>AppState</c> delete handler owned by <paramref name="owner"/> (ZA-1351):
    /// defers while the circuit is disconnected and is cancelled if <paramref name="owner"/> disposes before reconnect.
    /// </summary>
    internal Task NavigateOutOfBandWithoutAskingAsync(string uri, object owner, bool forceLoad = false, bool replace = false) =>
        NavigateWithoutAskingCoreAsync(uri, forceLoad, replace, owner);

    /// <summary>Drops any deferred or in-flight navigation queued by <paramref name="owner"/> when that component disposes.</summary>
    internal void CancelPendingNavigation(object owner)
    {
        lock (_gate)
        {
            _cancelledOwners.AddOrUpdate(owner, null);
            if (_pending != null && ReferenceEquals(_pending.Owner, owner))
            {
                _pending = null;
            }
        }
    }

    private async Task NavigateWithoutAskingCoreAsync(string uri, bool forceLoad, bool replace, object? owner)
    {
        var absoluteUri = _navigationManager.ToAbsoluteUri(uri).AbsoluteUri;
        if (!TryBeginNavigation(uri, absoluteUri, forceLoad, replace, owner, out var generation))
        {
            return;
        }

        if (forceLoad)
        {
            // The page load that follows is not asked about by the browser's own question either
            await TellBrowserAsync();
            if (!TryBeginNavigation(uri, absoluteUri, forceLoad, replace, owner, out generation))
            {
                return;
            }
        }

        for (var attempt = 0; attempt < 2; attempt++)
        {
            try
            {
                _navigationManager.NavigateTo(uri, new NavigationOptions { ForceLoad = forceLoad, ReplaceHistoryEntry = replace });
                return;
            }
            catch (Exception ex) when (ex is TaskCanceledException or JSDisconnectedException or ObjectDisposedException)
            {
                // The connection dropped in the narrow window before OnConnectionDownAsync ran (ZA-1351):
                // coordinate atomically with CircuitConnectionState under the shared lock (ZA-1492).
                var retryNow = false;
                lock (_gate)
                {
                    if (string.Equals(_leavingFor, absoluteUri, StringComparison.Ordinal))
                    {
                        _leavingFor = null;
                    }

                    if (IsOwnerCancelledLocked(owner) || _circuitState == null)
                    {
                        return;
                    }

                    var status = _circuitState.Status;
                    if (status == CircuitConnectionStatus.Closed)
                    {
                        _pending = null;
                        return;
                    }

                    if (status == CircuitConnectionStatus.Connected && _circuitState.ConnectionGeneration != generation)
                    {
                        // A disconnect+reconnect cycle already completed while NavigateTo was throwing: retry once now
                        // instead of stranding _pending when OnConnectionUpAsync will not fire again.
                        if (attempt == 0)
                        {
                            generation = _circuitState.ConnectionGeneration;
                            _pending = null;
                            _leavingFor = absoluteUri;
                            retryNow = true;
                        }
                        else
                        {
                            _pending = new PendingNavigation(uri, forceLoad, replace, owner);
                        }
                    }
                    else
                    {
                        _pending = new PendingNavigation(uri, forceLoad, replace, owner);
                    }
                }

                if (!retryNow)
                {
                    return;
                }
            }
        }
    }

    private bool TryBeginNavigation(string uri, string absoluteUri, bool forceLoad, bool replace, object? owner, out long generation)
    {
        lock (_gate)
        {
            generation = 0;
            if (IsOwnerCancelledLocked(owner))
            {
                if (string.Equals(_leavingFor, absoluteUri, StringComparison.Ordinal))
                {
                    _leavingFor = null;
                }

                return false;
            }

            if (_circuitState != null)
            {
                var status = _circuitState.Status;
                if (status == CircuitConnectionStatus.Closed)
                {
                    _pending = null;
                    _leavingFor = null;
                    return false;
                }

                if (status == CircuitConnectionStatus.Disconnected)
                {
                    _pending = new PendingNavigation(uri, forceLoad, replace, owner);
                    if (string.Equals(_leavingFor, absoluteUri, StringComparison.Ordinal))
                    {
                        _leavingFor = null;
                    }

                    return false;
                }

                generation = _circuitState.ConnectionGeneration;
            }

            _pending = null;
            _leavingFor = absoluteUri;
            return true;
        }
    }

    private bool IsOwnerCancelledLocked(object? owner) =>
        owner != null && _cancelledOwners.TryGetValue(owner, out _);

    private async Task OnConnectionUpAsync()
    {
        PendingNavigation? pending;
        lock (_gate)
        {
            if (_circuitState?.Status != CircuitConnectionStatus.Connected)
            {
                return;
            }

            pending = _pending;
            _pending = null;
            if (pending != null && IsOwnerCancelledLocked(pending.Owner))
            {
                return;
            }
        }

        if (pending == null)
        {
            return;
        }

        await NavigateWithoutAskingCoreAsync(pending.Uri, pending.ForceLoad, pending.Replace, pending.Owner);
    }

    private void OnCircuitClosed()
    {
        lock (_gate)
        {
            _pending = null;
            _leavingFor = null;
        }
    }

    /// <summary>Whether the navigation to <paramref name="targetLocation"/> is the one being left for without asking.</summary>
    internal bool LetsThrough(string targetLocation)
    {
        lock (_gate)
        {
            if (_leavingFor == null)
            {
                return false;
            }

            if (string.Equals(_navigationManager.ToAbsoluteUri(targetLocation).AbsoluteUri, _leavingFor, StringComparison.Ordinal))
            {
                return true;
            }

            // Another navigation: the one let through did not happen (something else stopped it), and this one asks
            _leavingFor = null;
            return false;
        }
    }

    private void OnLocationChanged(object? sender, LocationChangedEventArgs e)
    {
        lock (_gate)
        {
            _leavingFor = null;
        }
    }

    private async Task TellBrowserAsync()
    {
        try
        {
            await using var module = await _jsRuntime.InvokeAsync<IJSObjectReference>("import",
                "./_content/ZauberCMS.Components/Shared/UnsavedChangesGuard.razor.js");
            if (module != null)
            {
                await module.InvokeVoidAsync("discarded");
            }
        }
        catch (Exception ex) when (ex is JSDisconnectedException or JSException or TaskCanceledException or InvalidOperationException)
        {
            // The browser is gone, or there is none yet (prerendering): nothing would ask
        }
    }

    public void Dispose()
    {
        _navigationManager.LocationChanged -= OnLocationChanged;
        if (_circuitState != null)
        {
            _circuitState.ConnectionUp -= OnConnectionUpAsync;
            _circuitState.CircuitClosed -= OnCircuitClosed;
        }

        lock (_gate)
        {
            _pending = null;
            _leavingFor = null;
        }

        GC.SuppressFinalize(this);
    }
}
