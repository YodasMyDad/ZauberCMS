using System.Security.Claims;
using Blazored.Modal.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Radzen;
using ZauberCMS.Components.Admin.Shared;
using ZauberCMS.Components.ContextMenus;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Sections.Interfaces;

namespace ZauberCMS.Components.Admin.Layout;

/// <summary>
/// A nav group's actions (<see cref="ISectionNavGroupAction"/>), as the "…" and "+" of its caption or of the section's
/// header (<see cref="SectionNavGroupActions"/>) and the empty state of its tree (<c>TreeEmptyState</c>, ZA-724) use
/// them: found by the group's alias among the discovered ones, those the user may use, in menu order; run with a
/// failure logged and shown; and the place below a button that a menu opened from it goes.
/// </summary>
internal sealed class NavGroupActions(IJSRuntime jsRuntime, ILogger logger) : IAsyncDisposable
{
    private const string AnchorScript = "./_content/ZauberCMS.Components/Admin/Shared/EntityActionsMenu.razor.js";

    private IJSObjectReference? _anchor;
    private bool _disposed;

    /// <summary>
    /// The actions of the nav group <paramref name="groupAlias"/> that <paramref name="user"/> may use (an action that
    /// carries <c>[Authorize]</c> only for users who pass it, Roadmap D67), by part, then <c>SortOrder</c>.
    /// </summary>
    public static async Task<List<ISectionNavGroupAction>> UsableAsync(ExtensionManager extensionManager,
        string? groupAlias, ClaimsPrincipal user, IAuthorizationService authorizationService,
        IAuthorizationPolicyProvider policyProvider)
    {
        var usable = new List<ISectionNavGroupAction>();
        foreach (var action in extensionManager.GetInstances<ISectionNavGroupAction>(true).Values
                     .Where(a => a.SectionNavGroupAlias == groupAlias).OrderBy(a => a.SortOrder))
        {
            if (await AdminExtensionAccess.MayUseAsync(action.GetType(), user, authorizationService, policyProvider))
            {
                usable.Add(action);
            }
        }

        // A stable sort: each part keeps the SortOrder
        return usable.OrderBy(a => a.Group).ToList();
    }

    /// <summary>Runs <paramref name="action"/>; a failure is logged and shown in a notification (ZA-081).</summary>
    public static async Task RunAsync(ISectionNavGroupAction action, MenuItemEventArgs e,
        NavigationManager navigationManager, ContextMenuService contextMenuService, IModalService modalService,
        NotificationService notificationService, ILogger logger, IStringLocalizer<ZauberText> text)
    {
        try
        {
            await action.ContextMenuAction(e, navigationManager, contextMenuService, modalService);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Context menu action {ContextMenu} failed", action.GetType().FullName);
            contextMenuService.Close();
            notificationService.ShowErrorNotification(text["general_actionFailed"], text["trees_actionFailedDetail"]);
        }
    }

    /// <summary>
    /// Where a menu opened from <paramref name="button"/> goes: below it, whether it was clicked or pressed with a key
    /// (a key's click has no position). Null when the button is not on the page, the script is not there, or the
    /// component is gone.
    /// </summary>
    public async Task<(int X, int Y)?> BelowAsync(ElementReference? button)
    {
        if (button is not { } element || _disposed)
        {
            return null;
        }

        try
        {
            if (_anchor == null)
            {
                var module = await jsRuntime.InvokeAsync<IJSObjectReference>("import", AnchorScript);
                if (_disposed)
                {
                    // Disposed while the module loaded: nobody else would dispose it (ZA-728)
                    await DisposeModuleAsync(module);
                    return null;
                }

                _anchor = module;
            }

            var at = await _anchor.InvokeAsync<Anchor?>("anchor", element);
            return at == null ? null : (at.X, at.Y);
        }
        catch (Exception ex) when (ex is JSDisconnectedException or JSException or TaskCanceledException)
        {
            logger.LogDebug(ex, "The button's position was not read");
            return null;
        }
    }

    private sealed record Anchor(int X, int Y);

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        if (_anchor != null)
        {
            await DisposeModuleAsync(_anchor);
            _anchor = null;
        }
    }

    private static async Task DisposeModuleAsync(IJSObjectReference module)
    {
        try
        {
            await module.DisposeAsync();
        }
        catch (Exception ex) when (ex is JSDisconnectedException or JSException or TaskCanceledException)
        {
            // The browser is gone with the page
        }
    }
}
