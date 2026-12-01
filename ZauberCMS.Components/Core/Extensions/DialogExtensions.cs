using Blazored.Modal;
using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;

namespace ZauberCMS.Core.Extensions;

public static class DialogExtensions
{
    /// <summary>
    /// The position class that makes a vendored modal a side panel (<see cref="ModalOptions.PositionCustomClass"/>):
    /// the side-panel shell of the UI guide §6.6 (UI redesign R3.1).
    /// </summary>
    internal const string SidePanelClass = "side-panel";

    /// <summary>
    /// Opens <typeparamref name="T"/> in a side panel: the one side-panel shell, at the one width every panel has
    /// (<c>min(size-panel, window − space-10)</c>, UI guide §6.6), stacked over any panel already open. There is no
    /// size to choose (Lee, 1 Dec 2026, L-6).
    /// </summary>
    /// <param name="dialogService">The modal service (a component's cascading <see cref="IModalService"/>).</param>
    /// <param name="title">The panel's title: its h2, which names the dialog.</param>
    /// <param name="parameters">The component's parameters, by name.</param>
    public static IModalReference OpenSidePanel<T>(this IModalService dialogService, string title, Dictionary<string, object>? parameters = null) where T : ComponentBase
        => OpenSidePanel<T>(dialogService, title, subtitle: null, icon: null, parameters);

    /// <summary>
    /// Opens <typeparamref name="T"/> in a side panel, as <see cref="OpenSidePanel{T}(IModalService, string, Dictionary{string, object}?)"/>,
    /// with a sub line under the title and an icon before it (the panel header of the UI guide §6.6).
    /// </summary>
    /// <param name="dialogService">The modal service (a component's cascading <see cref="IModalService"/>).</param>
    /// <param name="title">The panel's title: its h2, which names the dialog.</param>
    /// <param name="subtitle">One line under the title saying what the panel is for, or null for none.</param>
    /// <param name="icon">A Material Symbols name drawn in a tile before the title, or null for none.</param>
    /// <param name="parameters">The component's parameters, by name.</param>
    public static IModalReference OpenSidePanel<T>(this IModalService dialogService, string title, string? subtitle,
        string? icon, Dictionary<string, object>? parameters = null) where T : ComponentBase
    {
        var modalParameters = new ModalParameters();
        if (parameters != null)
        {
            foreach (var p in parameters)
            {
                modalParameters.Add(p.Key, p.Value);
            }
        }

        // No Size: a side panel has the one width (ModalSize does not apply to it)
        var options = new ModalOptions
        {
            Position = ModalPosition.Custom,
            PositionCustomClass = SidePanelClass,
            Subtitle = subtitle,
            Icon = icon
        };
        return dialogService.Show<T>(title, modalParameters, options);
    }
}
