using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;
using Radzen;
using Radzen.Blazor;
using ZauberCMS.Components.Shared;
using ZauberCMS.Core.Localization;

namespace ZauberCMS.Components.Admin.ContentSection.Dialogs;

internal enum CloseAllBlockPanelsAnswer
{
    Stay,
    Discard,
    Keep
}

/// <summary>
/// "Close all block panels?" confirm (UI redesign R4.4, bl-16, bl-17; ZA-1367): Stay (focused; Escape),
/// Discard changes (danger), or Keep changes (primary). Focus starts on Stay, stays held inside the dialog via
/// <c>AdminConfirm.razor.js</c> plus Tab/Shift+Tab wrapping, and returns to the panel's close button on Stay/Escape.
/// </summary>
internal sealed class CloseAllBlockPanelsConfirm : ComponentBase, IAsyncDisposable
{
    private const string ConfirmScriptPath = "./_content/ZauberCMS.Components/Shared/AdminConfirm.razor.js";
    private const string EditorScriptPath = "./_content/ZauberCMS.Components/Admin/ContentSection/ContentEditor.razor.js";

    [Inject] public DialogService Dialogs { get; set; } = null!;

    [Inject] public IStringLocalizer<ZauberText> L { get; set; } = null!;

    [Inject] public IJSRuntime JsRuntime { get; set; } = null!;

    private RadzenButton? _stay;
    private IJSObjectReference? _confirmScript;
    private IJSObjectReference? _editorScript;

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "zauber-dlg-head");

        builder.OpenElement(2, "span");
        builder.AddAttribute(3, "class", "zauber-dlg-lead is-warning");
        builder.AddAttribute(4, "aria-hidden", "true");
        builder.OpenComponent<RadzenIcon>(5);
        builder.AddComponentParameter(6, nameof(RadzenIcon.Icon), "edit_note");
        builder.CloseComponent();
        builder.CloseElement();

        builder.OpenComponent<AdminHeading>(7);
        builder.AddComponentParameter(8, nameof(AdminHeading.Role), AdminHeadingRole.Page);
        builder.AddComponentParameter(9, nameof(AdminHeading.Level), 2);
        builder.AddComponentParameter(10, nameof(AdminHeading.ChildContent),
            (RenderFragment)(b => b.AddContent(0, L["editors_closeAllBlocksTitle"])));
        builder.CloseComponent();

        builder.CloseElement();

        builder.OpenElement(11, "div");
        builder.AddAttribute(12, "class", "zauber-dlg-body is-inset");
        builder.OpenElement(13, "p");
        builder.AddAttribute(14, "class", "zauber-dlg-text");
        builder.AddContent(15, L["editors_closeAllBlocksText"]);
        builder.CloseElement();
        builder.CloseElement();

        builder.OpenElement(16, "div");
        builder.AddAttribute(17, "class", "zauber-dlg-btns");

        builder.OpenComponent<RadzenButton>(18);
        builder.AddComponentParameter(19, nameof(RadzenButton.ButtonStyle), ButtonStyle.Base);
        builder.AddComponentParameter(20, nameof(RadzenButton.Variant), Variant.Outlined);
        builder.AddComponentParameter(21, nameof(RadzenButton.Text), L["shared_stay"].Value);
        builder.AddComponentParameter(22, nameof(RadzenButton.Click),
            EventCallback.Factory.Create<Microsoft.AspNetCore.Components.Web.MouseEventArgs>(this,
                () => Dialogs.Close(CloseAllBlockPanelsAnswer.Stay)));
        builder.AddComponentReferenceCapture(23, r => _stay = (RadzenButton)r);
        builder.CloseComponent();

        builder.OpenComponent<RadzenButton>(24);
        builder.AddComponentParameter(25, nameof(RadzenButton.ButtonStyle), ButtonStyle.Danger);
        builder.AddComponentParameter(26, nameof(RadzenButton.Variant), Variant.Filled);
        builder.AddComponentParameter(27, nameof(RadzenButton.Text), L["shared_discardChanges"].Value);
        builder.AddComponentParameter(28, nameof(RadzenButton.Click),
            EventCallback.Factory.Create<Microsoft.AspNetCore.Components.Web.MouseEventArgs>(this,
                () => Dialogs.Close(CloseAllBlockPanelsAnswer.Discard)));
        builder.CloseComponent();

        builder.OpenComponent<RadzenButton>(29);
        builder.AddComponentParameter(30, nameof(RadzenButton.ButtonStyle), ButtonStyle.Primary);
        builder.AddComponentParameter(31, nameof(RadzenButton.Variant), Variant.Filled);
        builder.AddComponentParameter(32, nameof(RadzenButton.Text), L["editors_keepChanges"].Value);
        builder.AddComponentParameter(33, nameof(RadzenButton.Click),
            EventCallback.Factory.Create<Microsoft.AspNetCore.Components.Web.MouseEventArgs>(this,
                () => Dialogs.Close(CloseAllBlockPanelsAnswer.Keep)));
        builder.CloseComponent();

        builder.CloseElement();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender || _stay is null)
        {
            return;
        }

        try
        {
            await _stay.Element.FocusAsync();
            _confirmScript = await JsRuntime.InvokeAsync<IJSObjectReference>("import", ConfirmScriptPath);
            if (_confirmScript is not null)
            {
                await _confirmScript.InvokeVoidAsync("hold", _stay.Element);
            }

            _editorScript = await JsRuntime.InvokeAsync<IJSObjectReference>("import", EditorScriptPath);
            if (_editorScript is not null)
            {
                await _editorScript.InvokeVoidAsync("trapCloseAllDialog", _stay.Element);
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
