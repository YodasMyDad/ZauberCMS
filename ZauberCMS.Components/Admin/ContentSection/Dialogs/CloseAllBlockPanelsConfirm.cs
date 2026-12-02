using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.JSInterop;
using Radzen.Blazor;

namespace ZauberCMS.Components.Admin.ContentSection.Dialogs;

internal enum CloseAllBlockPanelsAnswer
{
    Stay,
    Discard,
    Keep
}

/// <summary>
/// Focus-containment host for the "Close all block panels?" confirm (UI redesign R4.4, bl-16, bl-17; ZA-1367):
/// focuses Stay on open, holds focus inside the dialog via <c>AdminConfirm.razor.js</c>, traps Tab/Shift+Tab,
/// and returns focus to the top panel's close button on Stay/Escape. Kept internal so it adds no public API.
/// </summary>
internal sealed class CloseAllBlockPanelsConfirm : ComponentBase, IAsyncDisposable
{
    private const string ConfirmScriptPath = "./_content/ZauberCMS.Components/Shared/AdminConfirm.razor.js";
    private const string EditorScriptPath = "./_content/ZauberCMS.Components/Admin/ContentSection/ContentEditor.razor.js";

    [Parameter] public RenderFragment? ChildContent { get; set; }

    [Parameter] public Func<RadzenButton?>? StayButton { get; set; }

    [Inject] public IJSRuntime JsRuntime { get; set; } = null!;

    private IJSObjectReference? _confirmScript;
    private IJSObjectReference? _editorScript;

    protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, ChildContent);

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender || StayButton?.Invoke() is not { } stay)
        {
            return;
        }

        try
        {
            await stay.Element.FocusAsync();
            _confirmScript = await JsRuntime.InvokeAsync<IJSObjectReference>("import", ConfirmScriptPath);
            if (_confirmScript is not null)
            {
                await _confirmScript.InvokeVoidAsync("hold", stay.Element);
            }

            _editorScript = await JsRuntime.InvokeAsync<IJSObjectReference>("import", EditorScriptPath);
            if (_editorScript is not null)
            {
                await _editorScript.InvokeVoidAsync("trapCloseAllDialog", stay.Element);
            }
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or InvalidOperationException
                                       or TaskCanceledException or ObjectDisposedException)
        {
            // Dialog closed before draw, or circuit disconnected
        }
    }

    public async ValueTask DisposeAsync()
    {
        await DisposeQuietlyAsync(_confirmScript);
        await DisposeQuietlyAsync(_editorScript);
    }

    private static async Task DisposeQuietlyAsync(IJSObjectReference? script)
    {
        if (script is null)
        {
            return;
        }

        try
        {
            await script.DisposeAsync();
        }
        catch (Exception ex) when (ex is JSDisconnectedException or TaskCanceledException or ObjectDisposedException)
        {
            // Circuit disconnected
        }
    }
}
