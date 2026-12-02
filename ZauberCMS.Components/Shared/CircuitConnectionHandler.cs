using Microsoft.AspNetCore.Components.Server.Circuits;

namespace ZauberCMS.Components.Shared;

/// <summary>
/// Scoped <see cref="CircuitHandler"/> that records connection and circuit lifecycle transitions on
/// <see cref="CircuitConnectionState"/> so out-of-band <c>AppState</c> delete navigations defer while the circuit is
/// disconnected and drop on close, avoiding unhandled <see cref="TaskCanceledException"/>s from
/// <c>RemoteNavigationManager</c> (ZA-1351).
/// </summary>
internal sealed class CircuitConnectionHandler(CircuitConnectionState state) : CircuitHandler
{
    public override Task OnConnectionUpAsync(Circuit circuit, CancellationToken cancellationToken) =>
        state.OnConnectionUpAsync();

    public override Task OnConnectionDownAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        state.OnConnectionDown();
        return Task.CompletedTask;
    }

    public override Task OnCircuitClosedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        state.OnCircuitClosed();
        return Task.CompletedTask;
    }
}
