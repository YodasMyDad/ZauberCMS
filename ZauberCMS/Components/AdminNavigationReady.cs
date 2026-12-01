using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace ZauberCMS.Components;

/// <summary>
/// Tells the admin's page that the router now takes link clicks, so a click held from before is made through it
/// (admin-navigation.js, ZA-732). Rendered inside the router: the router enables navigation interception in its own
/// after-render, which runs before its content's, and the circuit's calls reach the page in the order they are made.
/// </summary>
internal sealed class AdminNavigationReady : ComponentBase
{
    [Inject] private IJSRuntime Js { get; set; } = null!;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        try
        {
            await Js.InvokeVoidAsync("zauberAdminNavigation.ready");
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or OperationCanceledException)
        {
            // The page has gone, or is not the admin's: a held click falls back to the browser's own navigation
        }
    }
}
