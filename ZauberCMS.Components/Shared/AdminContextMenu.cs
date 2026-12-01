using Microsoft.JSInterop;
using Radzen.Blazor;

namespace ZauberCMS.Components.Shared;

/// <summary>
/// Radzen's context menu host, as <c>SectionLayout</c> renders it (ZA-782). Radzen's <see cref="RadzenContextMenu"/>
/// closes its menus through JavaScript when it is disposed, which it is when the admin's circuit ends: by then the
/// browser has gone, so the call threw <see cref="JSDisconnectedException"/> and every ended admin circuit logged an
/// "Unhandled exception in circuit" error. Here a closed browser has no menu left to close.
/// </summary>
public sealed class AdminContextMenu : RadzenContextMenu, IAsyncDisposable
{
    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        try
        {
            await DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
            // The browser is gone, and its menus with it
        }
    }
}
