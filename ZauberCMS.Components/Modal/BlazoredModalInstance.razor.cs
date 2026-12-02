using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using System.Diagnostics.CodeAnalysis;
using ZauberCMS.Components.Shared;
using ZauberCMS.Core.Extensions;

namespace Blazored.Modal;

public partial class BlazoredModalInstance : IDisposable
{
    [CascadingParameter] private BlazoredModal Parent { get; set; } = default!;
    [CascadingParameter] private ModalOptions GlobalModalOptions { get; set; } = default!;

    [Parameter, EditorRequired] public RenderFragment Content { get; set; } = default!;
    [Parameter, EditorRequired] public ModalOptions Options { get; set; } = default!;
    [Parameter] public string? Title { get; set; }
    [Parameter] public Guid Id { get; set; }

    private string? Position { get; set; }
    private string? ModalClass { get; set; }
    private bool HideHeader { get; set; }
    private bool HideCloseButton { get; set; }
    private bool DisableBackgroundCancel { get; set; }
    private string? OverlayAnimationClass { get; set; }
    private string? OverlayCustomClass { get; set; }
    private ModalAnimationType? AnimationType { get; set; }
    private bool ActivateFocusTrap { get; set; }
    public bool UseCustomLayout { get; set; }
    public FocusTrap? FocusTrap { get; set; }

    // ---- ZauberCMS (UI redesign R3.1, guide §6.6): the side-panel shell ----

    /// <summary>How many panels below the top one show their edge (a peek) at most; deeper ones are in the breadcrumb.</summary>
    internal const int MaxPeeks = 3;

    /// <summary>True when this modal is a side panel (<c>DialogExtensions.OpenSidePanel</c>): the one side-panel shell.</summary>
    internal bool IsSidePanel { get; private set; }

    /// <summary>The title the panel shows: the one it was opened with, or the one <see cref="SetTitle"/> gave it.</summary>
    internal string? DisplayTitle => _titleOverride ?? Title;

    private string? _titleOverride;
    private string? Subtitle { get; set; }
    private string? Icon { get; set; }
    private bool _closing;

    // Where this side panel is in the stack, read as it draws: its level (1 for the first panel), how many panels
    // are open over it (0 for the top one), and the panels under it, the first one first (its breadcrumb)
    private int _level = 1;
    private int _depth;
    private IReadOnlyList<BlazoredModalInstance> _below = [];

    private void ReadPlaceInStack()
    {
        if (_closing)
        {
            // Sliding away: drawn where it was, the top panel
            return;
        }

        var stack = Parent.SidePanels;
        var index = -1;
        for (var i = 0; i < stack.Count; i++)
        {
            if (ReferenceEquals(stack[i], this))
            {
                index = i;
                break;
            }
        }

        if (index < 0)
        {
            return;
        }

        _level = index + 1;
        _depth = stack.Count - 1 - index;
        _below = stack.Take(index).ToList();
    }

    // The panel's container: the first panel draws the scrim; the ones over it draw none (one scrim, guide §6.6) and
    // let a click beside them through to it. A panel deeper than the peeks is not drawn at all.
    private string StackClass =>
        (_level > 1 ? "zauber-panel-stacked" : "") +
        (_depth > 0 ? " zauber-panel-below" : "") +
        (_depth > MaxPeeks ? " zauber-panel-hidden" : "");

    // A panel under the top one shows its edge, up to the peeks' limit
    private bool ShowsPeek => _depth is > 0 and <= MaxPeeks;

    private string SubtitleId => $"bm-subtitle-{Id:N}";

    /// <summary>A click beside the panels reached this panel: it closes as a click beside it does, unless told not to.</summary>
    internal Task CloseFromBackgroundAsync() => DisableBackgroundCancel ? Task.CompletedTask : RequestCloseAsync();


    [SuppressMessage("Style", "IDE0044:Add readonly modifier", Justification = "This is assigned in Razor code and isn't currently picked up by the tooling.")]
    private ElementReference _modalReference;
    private ElementReference _dialogReference;
    private DotNetObjectReference<BlazoredModalInstance>? _selfReference;
    private bool _disableNextRender;
    private bool _listenToBackgroundClicks;

    protected override bool ShouldRender()
    {
        if (!_disableNextRender)
        {
            return true;
        }
        
        _disableNextRender = false;
        return false;
    }

    protected override void OnInitialized() 
        => ConfigureInstance();

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // The focus moves into the panel, Tab stays in it and Escape closes it; when it closes the focus goes back
        // to what opened it (Roadmap D154, in BlazoredModal.razor.js). A custom layout draws its own panel.
        if (firstRender && !UseCustomLayout)
        {
            _selfReference = DotNetObjectReference.Create(this);
            await Parent.PanelOpenedAsync(Id, _dialogReference, _selfReference);
        }
    }

    // Escape closes the panel as its close button does, so only one that shows it (D154)
    private bool CloseOnEscape => !HideHeader && !HideCloseButton;

    // The title shown, so one given later (SetTitle) to a panel opened without one names it too
    private bool HasTitle => !string.IsNullOrWhiteSpace(DisplayTitle);

    private string TitleId => $"bm-title-{Id:N}";

    /// <summary>Escape in the top panel: closes it as its close button does (Roadmap D154), asking first when it has
    /// unsaved changes (ZA-317).</summary>
    [JSInvokable]
    public Task CloseFromEscapeAsync() => RequestCloseAsync();

    // The editors in this panel that can tell whether they hold unsaved changes (ZA-317)
    private readonly List<UnsavedChangesGuard> _unsavedChangesGuards = [];

    internal void AddUnsavedChangesGuard(UnsavedChangesGuard guard)
    {
        if (!_unsavedChangesGuards.Contains(guard))
        {
            _unsavedChangesGuards.Add(guard);
        }
    }

    internal void RemoveUnsavedChangesGuard(UnsavedChangesGuard guard) => _unsavedChangesGuards.Remove(guard);

    /// <summary>
    /// Someone asked to close the panel: its close button, Escape, a click beside it, or a Cancel button of the
    /// panel's own. When an <see cref="UnsavedChangesGuard"/> in it has unsaved changes, asks "Discard changes?"
    /// first (ZA-317). Closes the panel with a cancelled result and returns true, or returns false when they stay.
    /// <see cref="CancelAsync()"/> and <see cref="CloseAsync()"/> close without asking (a save, or code that is done).
    /// </summary>
    public Task<bool> RequestCloseAsync()
    {
        // Asked again while it asks or closes (Escape, Back, a peek, the scrim, all at once): the same answer, never a
        // second "Discard changes?" (UI redesign R3.1)
        if (_closing)
        {
            return Task.FromResult(true);
        }

        if (_requestingClose is { IsCompleted: false })
        {
            return _requestingClose;
        }

        _requestingClose = AskAndCloseAsync();
        return _requestingClose;
    }

    private Task<bool>? _requestingClose;

    private async Task<bool> AskAndCloseAsync()
    {
        foreach (var guard in _unsavedChangesGuards.ToList())
        {
            if (await guard.HasUnsavedChangesAsync())
            {
                if (!await guard.ConfirmDiscardAsync())
                {
                    return false;
                }

                break;
            }
        }

        await CancelAsync();
        return true;
    }

    /// <summary>
    /// Sets the title for the modal being displayed
    /// </summary>
    /// <param name="title">Text to display as the title of the modal</param>
    public void SetTitle(string title)
    {
        // Kept apart from the Title parameter, which the modal hands in again whenever the panels change: the title
        // given here stays (ZA-712: the panel's frame never drew again, so the new title was never shown)
        _titleOverride = title;
        StateHasChanged();
        // The panels over this one name it in their breadcrumb
        _ = Parent.RefreshAsync();
    }

    /// <summary>
    /// ZauberCMS (UI redesign R2.10): sets a side panel's sub line under its title, or removes it (null or empty). The
    /// panel's own content calls it when what the line says changes (Your account's name, once it is saved).
    /// </summary>
    /// <param name="subtitle">The line to show under the title.</param>
    public void SetSubtitle(string? subtitle)
    {
        Subtitle = string.IsNullOrWhiteSpace(subtitle) ? null : subtitle;
        StateHasChanged();
    }

    /// <summary>
    /// ZauberCMS (UI redesign R5.4, R5.5): sets the icon in the tile before a side panel's title, or removes it (null or
    /// empty), as <see cref="SetSubtitle"/> does for the sub line. A panel whose opener gave none draws its own (the
    /// editor picker's "add", a property's settings' "settings").
    /// </summary>
    /// <param name="icon">A Material Symbols name.</param>
    public void SetIcon(string? icon)
    {
        Icon = string.IsNullOrWhiteSpace(icon) ? null : icon;
        StateHasChanged();
    }

    /// <summary>
    /// Closes the modal with a default Ok result />.
    /// </summary>
    public async Task CloseAsync() 
        => await CloseAsync(ModalResult.Ok());

    /// <summary>
    /// Closes the modal with the specified <paramref name="modalResult"/>.
    /// </summary>
    /// <param name="modalResult"></param>
    public async Task CloseAsync(ModalResult modalResult)
    {
        if (IsSidePanel)
        {
            if (_closing)
            {
                // Already on its way out: closed once, with the first result
                return;
            }

            // Out of the stack at once, whatever its animation: the panel below takes its place (guide §6.6)
            _closing = true;
            await Parent.SidePanelClosingAsync(Id);
        }

        // Fade out the modal, and after that actually remove it
        if (AnimationType is ModalAnimationType.FadeInOut)
        {
            OverlayAnimationClass += " fade-out";
            StateHasChanged();
            
            await Task.Delay(400); // Needs to be a bit more than the animation time because of delays in the animation being applied between server and client (at least when using blazor server side), I think.
        }
        else if (AnimationType is ModalAnimationType.PopInOut)
        {
            OverlayAnimationClass += " pop-out";
            StateHasChanged();

            await Task.Delay(400);
        }

        await Parent.DismissInstance(Id, modalResult);
    }

    /// <summary>
    /// Closes the modal and returns a cancelled ModalResult.
    /// </summary>
    public async Task CancelAsync() 
        => await CloseAsync(ModalResult.Cancel());
    
    /// <summary>
    /// Closes the modal returning the specified <paramref name="payload"/> in a cancelled ModalResult.
    /// </summary>
    public async Task CancelAsync<TPayload>(TPayload payload) 
        => await CloseAsync(ModalResult.Cancel(payload));

    private void ConfigureInstance()
    {
        AnimationType = SetAnimation();
        Position = SetPosition();
        IsSidePanel = string.Equals(Position, DialogExtensions.SidePanelClass, StringComparison.Ordinal);
        Subtitle = string.IsNullOrWhiteSpace(Options.Subtitle) ? null : Options.Subtitle;
        Icon = string.IsNullOrWhiteSpace(Options.Icon) ? null : Options.Icon;
        ModalClass = SetModalClass();
        HideHeader = SetHideHeader();
        HideCloseButton = SetHideCloseButton();
        DisableBackgroundCancel = SetDisableBackgroundCancel();
        UseCustomLayout = SetUseCustomLayout();
        OverlayCustomClass = SetOverlayCustomClass();
        ActivateFocusTrap = SetActivateFocusTrap();
        OverlayAnimationClass = SetAnimationClass();
    }

    private bool SetUseCustomLayout()
    {
        if (Options.UseCustomLayout.HasValue)
        {
            return Options.UseCustomLayout.Value;
        }

        if (GlobalModalOptions.UseCustomLayout.HasValue)
        {
            return GlobalModalOptions.UseCustomLayout.Value;
        }

        return false;
    }

    private string SetPosition()
    {
        ModalPosition position;

        if (Options.Position.HasValue)
        {
            position = Options.Position.Value;
        }
        else if (GlobalModalOptions.Position.HasValue)
        {
            position = GlobalModalOptions.Position.Value;
        }
        else
        {
            position = ModalPosition.TopCenter;
        }

        switch (position)
        {
            case ModalPosition.TopCenter:
                return "";

            case ModalPosition.TopLeft:
                return "position-topleft";

            case ModalPosition.TopRight:
                return "position-topright";
            
            case ModalPosition.Middle:
                return "position-middle";

            case ModalPosition.BottomLeft:
                return "position-bottomleft";

            case ModalPosition.BottomRight:
                return "position-bottomright";

            case ModalPosition.Custom:
                if (!string.IsNullOrWhiteSpace(Options.PositionCustomClass))
                    return Options.PositionCustomClass;
                if (!string.IsNullOrWhiteSpace(GlobalModalOptions.PositionCustomClass))
                    return GlobalModalOptions.PositionCustomClass;

                throw new InvalidOperationException("Position set to Custom without a PositionCustomClass set");

            default:
                return "";
        }
    }
    
    private string SetSize()
    {
        ModalSize size;

        if (Options.Size.HasValue)
        {
            size = Options.Size.Value;
        }
        else if (GlobalModalOptions.Size.HasValue)
        {
            size = GlobalModalOptions.Size.Value;
        }
        else
        {
            size = ModalSize.Medium;
        }

        switch (size)
        {
            case ModalSize.Small:
                return "size-small";

            case ModalSize.Medium:
                return "size-medium";

            case ModalSize.Large:
                return "size-large";
            
            case ModalSize.ExtraLarge:
                return "size-extra-large";

            case ModalSize.Custom:
                if (!string.IsNullOrWhiteSpace(Options.SizeCustomClass))
                    return Options.SizeCustomClass;
                if (!string.IsNullOrWhiteSpace(GlobalModalOptions.SizeCustomClass))
                    return GlobalModalOptions.SizeCustomClass;

                throw new InvalidOperationException("Size set to Custom without a SizeCustomClass set");
            
            case ModalSize.Automatic:
                return "size-automatic";

            default:
                return "size-medium";
        }
    }

    private string SetModalClass()
    {
        var modalClass = string.Empty;

        if (!string.IsNullOrWhiteSpace(Options.Class))
            modalClass = Options.Class;

        if (string.IsNullOrWhiteSpace(modalClass) && !string.IsNullOrWhiteSpace(GlobalModalOptions.Class))
            modalClass = GlobalModalOptions.Class;

        if (string.IsNullOrWhiteSpace(modalClass))
        {
            // A side panel has the one width (guide §6.6): no size class
            modalClass = IsSidePanel ? "blazored-modal zauber-panel" : $"blazored-modal {SetSize()}";
        }

        return modalClass;
    }

    private ModalAnimationType SetAnimation() 
        => Options.AnimationType ?? GlobalModalOptions.AnimationType ?? ModalAnimationType.FadeInOut;

    private string SetAnimationClass() => AnimationType switch
    {
        ModalAnimationType.FadeInOut => "fade-in",
        ModalAnimationType.PopInOut or ModalAnimationType.PopIn => "pop-in",
        _ => string.Empty,
    };

    private bool SetHideHeader()
    {
        if (Options.HideHeader.HasValue)
            return Options.HideHeader.Value;

        if (GlobalModalOptions.HideHeader.HasValue)
            return GlobalModalOptions.HideHeader.Value;

        return false;
    }

    private bool SetHideCloseButton()
    {
        if (Options.HideCloseButton.HasValue)
            return Options.HideCloseButton.Value;

        if (GlobalModalOptions.HideCloseButton.HasValue)
            return GlobalModalOptions.HideCloseButton.Value;

        return false;
    }

    private bool SetDisableBackgroundCancel()
    {
        if (Options.DisableBackgroundCancel.HasValue)
            return Options.DisableBackgroundCancel.Value;

        if (GlobalModalOptions.DisableBackgroundCancel.HasValue)
            return GlobalModalOptions.DisableBackgroundCancel.Value;

        return false;
    }

    private string SetOverlayCustomClass()
    {
        if (!string.IsNullOrWhiteSpace(Options.OverlayCustomClass))
            return Options.OverlayCustomClass;

        if (!string.IsNullOrWhiteSpace(GlobalModalOptions.OverlayCustomClass))
            return GlobalModalOptions.OverlayCustomClass;

        return string.Empty;
    }

    private bool SetActivateFocusTrap()
    {
        if (Options.ActivateFocusTrap.HasValue)
            return Options.ActivateFocusTrap.Value;

        if (GlobalModalOptions.ActivateFocusTrap.HasValue)
            return GlobalModalOptions.ActivateFocusTrap.Value;

        return true;
    }

    private async Task HandleBackgroundClick()
    {
        if (IsSidePanel && _depth > 0)
        {
            // The scrim is the first side panel's, under the panels over it (guide §6.6): a click on it is a click
            // beside the top panel, which closes as its own setting says
            if (_listenToBackgroundClicks)
            {
                _listenToBackgroundClicks = false;
                await Parent.CloseTopSidePanelFromBackgroundAsync();
            }

            return;
        }

        if (DisableBackgroundCancel)
        {
            _disableNextRender = true;
            return;
        }

        if (_listenToBackgroundClicks)
        {
            _listenToBackgroundClicks = false;
            await RequestCloseAsync();
        }
    }

    private void ListenToBackgroundClick()
    => _listenToBackgroundClicks = true;

    private void StopListeningToBackgroundClick()
        => _listenToBackgroundClicks = false;

    void IDisposable.Dispose()
    {
        _selfReference?.Dispose();
        GC.SuppressFinalize(this);
    }
}