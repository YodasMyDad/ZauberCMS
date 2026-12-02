using Microsoft.JSInterop;

namespace ZauberCMS.Components.Seo;

/// <summary>
/// Where the focus goes once a row of the redirects or sitemaps list is deleted with its "…" (guide §9: to the next
/// item): the first of the given controls the window shows, while the focus is lost (<c>SeoRedirects.razor.js</c>).
/// </summary>
internal static class SeoListFocus
{
    private const string ModulePath = "./_content/ZauberCMS.Components/Seo/SeoRedirects.razor.js";

    public static async Task KeepAsync(IJSRuntime js, IEnumerable<string> ids)
    {
        try
        {
            await using var module = await js.InvokeAsync<IJSObjectReference?>("import", ModulePath);
            if (module != null)
            {
                // One argument, the array (a string[] alone would be read as the call's arguments)
                await module.InvokeVoidAsync("keepFocus", (object)ids.ToArray());
            }
        }
        catch (Exception ex) when (ex is JSDisconnectedException or JSException or TaskCanceledException
                                       or InvalidOperationException)
        {
            // The browser is gone or the script could not load: the delete stands, the focus is the browser's
        }
    }
}
