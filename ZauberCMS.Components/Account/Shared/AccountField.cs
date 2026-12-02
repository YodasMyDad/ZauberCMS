using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.Localization;
using Radzen.Blazor;
using ZauberCMS.Core.Localization;

namespace ZauberCMS.Components.Account.Shared;

/// <summary>
/// Internal field renderer for static SSR account forms (R8.4): keeps password inputs empty on every render (ZA-1420),
/// reacts directly to <see cref="EditContext.OnValidationStateChanged"/> for field-level messages, and preserves
/// explicit <c>aria-invalid</c> / <c>aria-describedby</c> (s11-c).
/// </summary>
internal sealed class AccountField : ComponentBase, IDisposable
{
    internal static RenderFragment Render(
        string id,
        string name,
        string fieldName,
        string label,
        string type = "text",
        string? value = null,
        string? autocomplete = null,
        string? placeholder = null,
        bool forceInvalid = false,
        string? forceDescribedBy = null) => builder =>
    {
        builder.OpenComponent<AccountField>(0);
        builder.AddComponentParameter(1, nameof(Id), id);
        builder.AddComponentParameter(2, nameof(Name), name);
        builder.AddComponentParameter(3, nameof(FieldName), fieldName);
        builder.AddComponentParameter(4, nameof(Label), label);
        builder.AddComponentParameter(5, nameof(Type), type);
        builder.AddComponentParameter(6, nameof(Value), value);
        builder.AddComponentParameter(7, nameof(Autocomplete), autocomplete);
        builder.AddComponentParameter(8, nameof(Placeholder), placeholder);
        builder.AddComponentParameter(9, nameof(ForceInvalid), forceInvalid);
        builder.AddComponentParameter(10, nameof(ForceDescribedBy), forceDescribedBy);
        builder.CloseComponent();
    };
    [Inject] private IStringLocalizer<ZauberText> L { get; set; } = default!;

    [CascadingParameter] private EditContext? EditContext { get; set; }

    [Parameter, EditorRequired] public string Id { get; set; } = string.Empty;
    [Parameter, EditorRequired] public string Name { get; set; } = string.Empty;
    [Parameter, EditorRequired] public string FieldName { get; set; } = string.Empty;
    [Parameter, EditorRequired] public string Label { get; set; } = string.Empty;
    [Parameter] public string Type { get; set; } = "text";
    [Parameter] public string? Value { get; set; }
    [Parameter] public string? Autocomplete { get; set; }
    [Parameter] public string? Placeholder { get; set; }
    [Parameter] public bool ForceInvalid { get; set; }
    [Parameter] public string? ForceDescribedBy { get; set; }

    private EditContext? _subscribedEditContext;

    private bool IsPassword => string.Equals(Type, "password", StringComparison.OrdinalIgnoreCase);
    private string ErrorId => $"{Id}-error";

    private string? FirstFieldError => EditContext is null
        ? null
        : EditContext.GetValidationMessages(new FieldIdentifier(EditContext.Model, FieldName)).FirstOrDefault();

    protected override void OnParametersSet()
    {
        if (!ReferenceEquals(_subscribedEditContext, EditContext))
        {
            if (_subscribedEditContext is not null)
            {
                _subscribedEditContext.OnValidationStateChanged -= OnValidationStateChanged;
            }

            _subscribedEditContext = EditContext;
            if (_subscribedEditContext is not null)
            {
                _subscribedEditContext.OnValidationStateChanged += OnValidationStateChanged;
            }
        }
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        var firstError = FirstFieldError;
        var hasFieldError = !string.IsNullOrEmpty(firstError);
        var isInvalid = hasFieldError || ForceInvalid;
        var describedBy = hasFieldError ? ErrorId : (ForceInvalid ? ForceDescribedBy : null);

        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "zauber-account-field");

        builder.OpenElement(2, "label");
        builder.AddAttribute(3, "for", Id);
        builder.AddAttribute(4, "class", "zauber-label");
        builder.AddContent(5, Label);
        builder.CloseElement();

        if (IsPassword)
        {
            builder.OpenElement(6, "span");
            builder.AddAttribute(7, "class", "zauber-account-pw");
            builder.AddAttribute(8, "data-zauber-pw", string.Empty);
            builder.AddAttribute(9, "data-show-label", L["account_showPassword"].Value);
            builder.AddAttribute(10, "data-hide-label", L["account_hidePassword"].Value);
            builder.OpenRegion(11);
            RenderInput(builder, "password", string.Empty, isInvalid, describedBy);
            builder.CloseRegion();
            builder.CloseElement();
        }
        else
        {
            builder.OpenRegion(20);
            RenderInput(builder, Type, Value, isInvalid, describedBy);
            builder.CloseRegion();
        }

        if (hasFieldError)
        {
            builder.OpenElement(30, "div");
            builder.AddAttribute(31, "class", "zauber-account-fieldmsg");
            builder.AddAttribute(32, "id", ErrorId);

            builder.OpenComponent<RadzenIcon>(33);
            builder.AddAttribute(34, nameof(RadzenIcon.Icon), "error");
            builder.AddAttribute(35, "aria-hidden", "true");
            builder.CloseComponent();

            builder.OpenElement(36, "span");
            builder.AddContent(37, firstError);
            builder.CloseElement();

            builder.CloseElement();
        }

        builder.CloseElement();
    }

    private void RenderInput(
        RenderTreeBuilder builder,
        string inputType,
        string? inputValue,
        bool isInvalid,
        string? describedBy)
    {
        builder.OpenElement(0, "input");
        builder.AddAttribute(1, "id", Id);
        builder.AddAttribute(2, "name", Name);
        builder.AddAttribute(3, "type", inputType);
        builder.AddAttribute(4, "value", inputValue);
        builder.AddAttribute(5, "class", "rz-textbox");
        if (!string.IsNullOrEmpty(Autocomplete))
        {
            builder.AddAttribute(6, "autocomplete", Autocomplete);
        }
        if (!string.IsNullOrEmpty(Placeholder))
        {
            builder.AddAttribute(7, "placeholder", Placeholder);
        }
        builder.AddAttribute(8, "aria-required", "true");
        if (isInvalid)
        {
            builder.AddAttribute(9, "aria-invalid", "true");
        }
        if (!string.IsNullOrEmpty(describedBy))
        {
            builder.AddAttribute(10, "aria-describedby", describedBy);
        }
        builder.CloseElement();
    }

    private void OnValidationStateChanged(object? sender, ValidationStateChangedEventArgs e) => StateHasChanged();

    public void Dispose()
    {
        if (_subscribedEditContext is not null)
        {
            _subscribedEditContext.OnValidationStateChanged -= OnValidationStateChanged;
        }
    }
}
