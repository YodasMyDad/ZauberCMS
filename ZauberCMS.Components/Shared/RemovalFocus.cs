using Microsoft.JSInterop;

namespace ZauberCMS.Components.Shared;

/// <summary>
/// Where the focus goes when a list item is removed with the control that had it (ZA-318, WCAG 2.4.3): to the next
/// item's same control, else the previous item's, else the list's add control, never to the page. The control carries
/// <c>data-zauber-remove="kind"</c>, its list <c>data-zauber-list</c> (none: the page) and the add control
/// <c>data-zauber-list-add="kind"</c>; <c>wwwroot/js/admin-accessibility.js</c> does the rest. Call
/// <see cref="RememberAsync"/> before the item goes (before a confirm), and <see cref="RestoreAsync"/> once the change
/// that removes it has been rendered: it moves the focus only when the focus was lost.
/// </summary>
internal static class RemovalFocus
{
    public static Task RememberAsync(IJSRuntime js) => InvokeAsync(js, "zauberRemovalFocus.remember");

    public static Task RestoreAsync(IJSRuntime js) => InvokeAsync(js, "zauberRemovalFocus.restore");

    /// <summary>
    /// After what a control opened has closed and its list has been drawn again (a grid reloaded when its side panel
    /// closes, <see cref="GridRowName"/>): the control with <paramref name="id"/> takes the focus back when the focus
    /// was lost with its old element (Roadmap D432).
    /// </summary>
    public static Task KeepAsync(IJSRuntime js, string id) => InvokeAsync(js, "zauberRemovalFocus.keep", id);

    private static async Task InvokeAsync(IJSRuntime js, string identifier, params object?[] arguments)
    {
        try
        {
            await js.InvokeVoidAsync(identifier, arguments);
        }
        catch (Exception ex) when (ex is JSDisconnectedException or JSException or TaskCanceledException)
        {
            // The browser is gone or the script is not on the page: the removal stands, the focus is the browser's
        }
    }
}
