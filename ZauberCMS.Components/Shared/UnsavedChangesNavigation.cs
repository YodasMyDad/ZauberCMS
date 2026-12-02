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
    private readonly Lock _pendingGate = new();

    // The one address being left for: let through by every guard asked about it, forgotten once it is reached or
    // another navigation is asked about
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

    /// <summary>Drops any deferred navigation queued by <paramref name="owner"/> when that component disposes.</summary>
    internal void CancelPendingNavigation(object owner)
    {
        lock (_pendingGate)
        {
            if (_pending != null && ReferenceEquals(_pending.Owner, owner))
            {
                _pending = null;
            }
        }
    }

    private async Task NavigateWithoutAskingCoreAsync(string uri, bool forceLoad, bool replace, object? owner)
    {
        if (TryDeferOrDrop(uri, forceLoad, replace, owner))
        {
            return;
        }

        ClearPending();
        _leavingFor = _navigationManager.ToAbsoluteUri(uri).AbsoluteUri;
        if (forceLoad)
        {
            // The page load that follows is not asked about by the browser's own question either
            await TellBrowserAsync();
            if (TryDeferOrDrop(uri, forceLoad, replace, owner))
            {
                _leavingFor = null;
                return;
            }
        }

        try
        {
            _navigationManager.NavigateTo(uri, new NavigationOptions { ForceLoad = forceLoad, ReplaceHistoryEntry = replace });
        }
        catch (Exception ex) when (ex is TaskCanceledException or JSDisconnectedException or ObjectDisposedException)
        {
            // The connection dropped in the narrow window before OnConnectionDownAsync ran (ZA-1351): defer if the
            // circuit is still open so it runs on reconnect, and drop if the circuit has already closed.
            _leavingFor = null;
            if (_circuitState is { IsClosed: false })
            {
                SetPending(new PendingNavigation(uri, forceLoad, replace, owner));
            }
        }
    }

    private bool TryDeferOrDrop(string uri, bool forceLoad, bool replace, object? owner)
    {
        if (_circuitState == null)
        {
            return false;
        }

        var status = _circuitState.Status;
        if (status == CircuitConnectionStatus.Closed)
        {
            ClearPending();
            _leavingFor = null;
            return true;
        }

        if (status == CircuitConnectionStatus.Disconnected)
        {
            SetPending(new PendingNavigation(uri, forceLoad, replace, owner));
            return true;
        }

        return false;
    }

    private void SetPending(PendingNavigation pending)
    {
        lock (_pendingGate)
        {
            _pending = pending;
        }
    }

    private void ClearPending()
    {
        lock (_pendingGate)
        {
            _pending = null;
        }
    }

    private async Task OnConnectionUpAsync()
    {
        PendingNavigation? pending;
        lock (_pendingGate)
        {
            pending = _pending;
            _pending = null;
        }

        if (pending == null || _circuitState?.IsConnected != true)
        {
            return;
        }

        await NavigateWithoutAskingCoreAsync(pending.Uri, pending.ForceLoad, pending.Replace, pending.Owner);
    }

    private void OnCircuitClosed()
    {
        ClearPending();
        _leavingFor = null;
    }

    /// <summary>Whether the navigation to <paramref name="targetLocation"/> is the one being left for without asking.</summary>
    internal bool LetsThrough(string targetLocation)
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

    private void OnLocationChanged(object? sender, LocationChangedEventArgs e) => _leavingFor = null;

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

        ClearPending();
        GC.SuppressFinalize(this);
    }
}
