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
    private List<BlazoredModalInstance> _below = [];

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
        _stackRoot = stack[0];
    }

    // The panel's container: the first panel draws the scrim; the ones over it draw none (one scrim, guide §6.6) and
    // let a click beside them through to it. A panel deeper than the peeks is not drawn at all.
    private string StackClass =>
        (_level > 1 ? "zauber-panel-stacked" : "") +
        (_depth > 0 ? " zauber-panel-below" : "") +
        (_depth > MaxPeeks ? " zauber-panel-hidden" : "");

    // A panel under the top one shows its edge, up to the peeks' limit
    private bool ShowsPeek => _depth is > 0 and <= MaxPeeks;

    // ---- ZauberCMS (UI redesign R4.4, R4.12; guide §6.6, §8.6): a stack's levels (a block's panels) ----

    /// <summary>What this panel is in a stack of its own (a block's panel), or null: <see cref="SetLevel"/>.</summary>
    internal ISidePanelLevel? Level { get; private set; }

    /// <summary>The panels' host: the stack this panel is in.</summary>
    internal BlazoredModal Host => Parent;

    /// <summary>The icon in the tile before the title (a level's in the menu of the levels a narrow breadcrumb hides).</summary>
    internal string? PanelIcon => Icon;

    /// <summary>
    /// Makes this panel a level of a stack (a block's panel, R4.4): its breadcrumb starts with the item the stack is on,
    /// a chip shows its level, Back, a peek and a crumb leave it as it says (a block's keep its changes, R4.12), and its
    /// close button is its own (a block's closes every block panel). Null makes it an ordinary panel again.
    /// </summary>
    internal void SetLevel(ISidePanelLevel? level)
    {
        Level = level;
        StateHasChanged();
        // The panels over this one start their breadcrumb with its item
        _ = Parent.RefreshAsync();
    }

    // The item the stack is on, the first crumb: the first panel's, when it is a level of a stack (whitespace ignored, ZA-1366)
    private string? RootName => _stackRoot?.Level?.RootName is { } name && !string.IsNullOrWhiteSpace(name) ? name : null;
    private BlazoredModalInstance? _stackRoot;

    // A slot in the title row after the title (R4.10d's Content | Settings views); nothing is drawn while it is empty
    private RenderFragment? _titleBar;

    /// <summary>The content of the slot in the title row, after the title (R4.10d's views); null for none.</summary>
    internal void SetTitleBar(RenderFragment? content)
    {
        _titleBar = content;
        StateHasChanged();
    }

    // At 768px and below the breadcrumb is "… / parent / current" (bl-24): in a stack of levels (a block's panels)
    // every crumb before the last one before this panel folds into the "…", which lists them (bl-25); any other stack
    // keeps the one under it and itself (its CSS). The crumbs: the item (index -1), then the panels below
    private int CrumbCount => (RootName != null ? 1 : 0) + _below.Count;
    private bool HasLevels => RootName != null || Level != null;
    private bool HasFoldedCrumbs => HasLevels && CrumbCount > 1;

    // Whether the crumb of the panel below at index (-1: the item) folds at 768px and below
    private bool Folds(int index) => HasLevels && (RootName != null ? index + 1 : index) < CrumbCount - 1;

    // The "…" menu's items: the folded levels, the item first ("Visiting the studio · Page", "Our services · Level 1")
    private List<(string Text, string Icon, ZauberCMS.Components.ContextMenus.ContextMenuGroup Group, Func<Task> Run)> FoldedLevels()
    {
        var items = new List<(string, string, ZauberCMS.Components.ContextMenus.ContextMenuGroup, Func<Task>)>();
        if (RootName != null && Folds(-1))
        {
            items.Add((L["editors_blockLevelItem", RootName, L["editors_blockLevelPage"]], "article",
                ZauberCMS.Components.ContextMenus.ContextMenuGroup.General, () => Parent.GoingBackAsync(Parent.GoBackToRootAsync)));
        }

        for (var i = 0; i < _below.Count; i++)
        {
            if (!Folds(i))
            {
                continue;
            }

            var lower = _below[i];
            var name = lower.DisplayTitle ?? string.Empty;
            items.Add((lower.Level?.Level is { } level ? L["editors_blockLevelItem", name, L["editors_blockLevel", level]] : name,
                lower.PanelIcon ?? "web_asset", ZauberCMS.Components.ContextMenus.ContextMenuGroup.General,
                () => Parent.GoingBackAsync(() => Parent.GoBackToAsync(lower.Id))));
        }

        return items;
    }

    /// <summary>
    /// Back, a peek or a crumb leaves this panel: as its level says (a block's keeps its changes, R4.12), else as its
    /// close button closes it, asking first when it has unsaved changes. True when it closed.
    /// </summary>
    internal Task<bool> GoBackAsync()
    {
        if (_closing)
        {
            return Task.FromResult(true);
        }

        if (_goingBack is { IsCompleted: false })
        {
            return _goingBack;
        }

        _goingBack = Level?.GoBackAsync() ?? RequestCloseAsync();
        return _goingBack;
    }

    private Task<bool>? _goingBack;

    // The close button: a level's own (a block's closes every block panel, R4.4), else it closes this panel
    private Task CloseButtonAsync() => _closing ? Task.CompletedTask : Parent.GoingBackAsync(() => Level?.CloseAllAsync() ?? RequestCloseAsync());

    // Back, a crumb, the page's crumb, a peek: one going back at a time in the stack (a second click while the levels
    // close is let go: it would leave a level whose child had not reached it yet, R4.4)
    private Task GoBackOneAsync() => Parent.GoingBackAsync(GoBackAsync);

    private string SubtitleId => $"bm-subtitle-{Id:N}";

    /// <summary>A click beside the panels reached this panel: it closes as a click beside it does, unless told not to.</summary>
    internal async Task CloseFromBackgroundAsync()
    {
        if (DisableBackgroundCancel)
        {
            return;
        }

        await Parent.WaitForSettlingAsync();
        await RequestCloseAsync();
    }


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
    public async Task CloseFromEscapeAsync()
    {
        await Parent.WaitForSettlingAsync();
        await RequestCloseAsync();
    }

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

            // Out of the stack at once, whatever its animation: resolve the result and let its scope settle before
            // the panel below becomes interactive (ZA-1362), so no click or key during the slide-out can race ahead
            // of the child commit or drop child edits.
            _closing = true;
            Parent.ResolveInstance(Id, modalResult);
            var settle = Level?.WaitUntilSettledAsync() ?? Task.CompletedTask;
            Parent.TrackSettling(settle);
            await settle;
            await Parent.SidePanelClosingAsync(Id);
        }

        // Fade out the modal, and after that actually remove it
        if (AnimationType is ModalAnimationType.FadeInOut)
        {
            OverlayAnimationClass += " fade-out";
            StateHasChanged();

            if (!await Parent.WaitForCloseAnimationAsync(Id))
            {
                await Task.Delay(300);
            }
        }
        else if (AnimationType is ModalAnimationType.PopInOut)
        {
            OverlayAnimationClass += " pop-out";
            StateHasChanged();

            if (!await Parent.WaitForCloseAnimationAsync(Id))
            {
                await Task.Delay(300);
            }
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