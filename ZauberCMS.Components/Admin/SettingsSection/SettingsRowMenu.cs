using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Radzen;
using ZauberCMS.Components.ContextMenus;

namespace ZauberCMS.Components.Admin.SettingsSection;

/// <summary>
/// A Settings list's row "…" (R7.2, R7.3; guide §6.5; mock-ups <c>admin/p20-c</c>, <c>p03-d</c>; RV-46), as the content list
/// view's (<c>ContentListView</c>): Umbraco's entity actions column, opened below its button whether clicked or pressed
/// with a key, titled with the row's name and named "Actions for {0}". The button stays pressed while its menu is open
/// (guide §6.3). Each row has its button in the table and in the stacked list at 768px and below; the one shown anchors
/// the menu.
/// </summary>
internal sealed class SettingsRowMenu : IAsyncDisposable
{
    private readonly ContextMenuService _menus;
    private readonly IJSRuntime _js;
    private readonly Action _changed;
    private IJSObjectReference? _anchorScript;
    private MouseEventArgs? _openedWith;

    /// <param name="menus">Radzen's context menu service, which draws the menu.</param>
    /// <param name="js">The page's JS runtime, to find where the row's button is.</param>
    /// <param name="changed">Draws the page again (the pressed button), on the page's renderer.</param>
    public SettingsRowMenu(ContextMenuService menus, IJSRuntime js, Action changed)
    {
        _menus = menus;
        _js = js;
        _changed = changed;
        _menus.OnOpen += Opened;
        _menus.OnClose += Closed;
        _menus.OnNavigate += Closed;
    }

    /// <summary>The row whose menu is open: its button is pressed (<c>is-open</c>, <c>aria-expanded</c>).</summary>
    public Guid? OpenFor { get; private set; }

    /// <summary>Each row's "…" in the table, by row.</summary>
    public Dictionary<Guid, ElementReference> WideButtons { get; } = [];

    /// <summary>Each row's "…" in the stacked list (768px and below), by row.</summary>
    public Dictionary<Guid, ElementReference> NarrowButtons { get; } = [];

    /// <summary>
    /// Opens <paramref name="rowId"/>'s menu: <paramref name="title"/> over <paramref name="items"/>, the menu named
    /// <paramref name="label"/>; <paramref name="chosen"/> gets the chosen item's value once the menu has closed.
    /// </summary>
    public async Task OpenAsync(Guid rowId, string? title, string label, IReadOnlyList<ActionMenuItem> items,
        MouseEventArgs click, Func<int, Task> chosen)
    {
        if (OpenFor == rowId)
        {
            _menus.Close();
            return;
        }

        // Where the focus goes once the action has taken the row away: the next row's "…", else the page's Create (ZA-318,
        // D216), remembered while the button still has it, as the recycle bin's rows do
        await ZauberCMS.Components.Shared.RemovalFocus.RememberAsync(_js);
        var at = await AnchorAsync(rowId);
        var args = new MouseEventArgs { ClientX = at?.X ?? click.ClientX, ClientY = at?.Y ?? click.ClientY };
        OpenFor = rowId;
        _openedWith = args;
        _menus.Open(args, ActionMenu.Content(title, label, ActionMenu.Ordered(items), item =>
        {
            _menus.Close();
            if (item.Value is int value)
            {
                _ = chosen(value);
            }
        }));
    }

    private sealed record Anchor(int X, int Y);

    // Under the row's "…", its end on the button's (p20-c; a key's click has no position): the table's, or the stacked
    // list's when the table is hidden
    private async Task<Anchor?> AnchorAsync(Guid rowId)
    {
        try
        {
            _anchorScript ??= await _js.InvokeAsync<IJSObjectReference>("import",
                "./_content/ZauberCMS.Components/Admin/Shared/EntityActionsMenu.razor.js");
            foreach (var buttons in new[] { WideButtons, NarrowButtons })
            {
                if (buttons.TryGetValue(rowId, out var element) &&
                    await _anchorScript.InvokeAsync<Anchor?>("anchorEnd", element) is { } at && (at.X != 0 || at.Y != 0))
                {
                    return at;
                }
            }
        }
        catch (Exception ex) when (ex is JSDisconnectedException or JSException or TaskCanceledException or InvalidOperationException)
        {
            // The browser is gone, or the script could not load: the menu opens where it was clicked
        }

        return null;
    }

    private void Opened(MouseEventArgs args, ContextMenuOptions options)
    {
        if (!ReferenceEquals(args, _openedWith))
        {
            Closed();
        }
    }

    private void Closed()
    {
        if (OpenFor != null)
        {
            OpenFor = null;
            _openedWith = null;
            _changed();
        }
    }

    public async ValueTask DisposeAsync()
    {
        _menus.OnOpen -= Opened;
        _menus.OnClose -= Closed;
        _menus.OnNavigate -= Closed;
        if (_anchorScript != null)
        {
            try
            {
                await _anchorScript.DisposeAsync();
            }
            catch (Exception ex) when (ex is JSDisconnectedException or TaskCanceledException or ObjectDisposedException)
            {
                // The circuit has gone with the page
            }
        }
    }
}
