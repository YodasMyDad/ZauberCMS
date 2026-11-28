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

    // The one address being left for: let through by every guard asked about it, forgotten once it is reached or
    // another navigation is asked about
    private string? _leavingFor;

    public UnsavedChangesNavigation(NavigationManager navigationManager, IJSRuntime jsRuntime)
    {
        _navigationManager = navigationManager;
        _jsRuntime = jsRuntime;
        _navigationManager.LocationChanged += OnLocationChanged;
    }

    /// <summary>
    /// Goes to <paramref name="uri"/> without asking "Discard changes?": nothing on the page is left to save (its item
    /// is gone, or it was just saved). <paramref name="forceLoad"/> and <paramref name="replace"/> are
    /// <see cref="NavigationOptions"/>'s.
    /// </summary>
    public async Task NavigateWithoutAskingAsync(string uri, bool forceLoad = false, bool replace = false)
    {
        _leavingFor = _navigationManager.ToAbsoluteUri(uri).AbsoluteUri;
        if (forceLoad)
        {
            // The page load that follows is not asked about by the browser's own question either
            await TellBrowserAsync();
        }

        _navigationManager.NavigateTo(uri, new NavigationOptions { ForceLoad = forceLoad, ReplaceHistoryEntry = replace });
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
        GC.SuppressFinalize(this);
    }
}
