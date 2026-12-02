namespace ZauberCMS.Components.Shared;

internal enum CircuitConnectionStatus
{
    Connected,
    Disconnected,
    Closed
}

/// <summary>
/// Tracks whether this Blazor Server circuit currently has a live connection to the browser (ZA-1351).
/// Starts <see cref="CircuitConnectionStatus.Connected"/> so unit/component tests without a circuit host behave as
/// connected unless connection transitions are driven explicitly.
/// </summary>
internal sealed class CircuitConnectionState
{
    private readonly Lock _gate = new();
    private CircuitConnectionStatus _status = CircuitConnectionStatus.Connected;
    private long _connectionGeneration;

    /// <summary>Shared lock for atomic coordination between connection transitions and deferred navigation state (ZA-1492).</summary>
    internal Lock Gate => _gate;

    public CircuitConnectionStatus Status
    {
        get
        {
            lock (_gate)
            {
                return _status;
            }
        }
    }

    /// <summary>Monotonic counter bumped on every transition to <see cref="CircuitConnectionStatus.Connected"/>.</summary>
    internal long ConnectionGeneration
    {
        get
        {
            lock (_gate)
            {
                return _connectionGeneration;
            }
        }
    }

    public bool IsConnected => Status == CircuitConnectionStatus.Connected;

    public bool IsClosed => Status == CircuitConnectionStatus.Closed;

    public event Func<Task>? ConnectionUp;

    public event Action? CircuitClosed;

    public Task OnConnectionUpAsync()
    {
        Func<Task>? handlers;
        lock (_gate)
        {
            if (_status == CircuitConnectionStatus.Closed)
            {
                return Task.CompletedTask;
            }

            _status = CircuitConnectionStatus.Connected;
            _connectionGeneration++;
            handlers = ConnectionUp;
        }

        return InvokeHandlersAsync(handlers);
    }

    public void OnConnectionDown()
    {
        lock (_gate)
        {
            if (_status != CircuitConnectionStatus.Closed)
            {
                _status = CircuitConnectionStatus.Disconnected;
            }
        }
    }

    public void OnCircuitClosed()
    {
        Action? handlers;
        lock (_gate)
        {
            _status = CircuitConnectionStatus.Closed;
            handlers = CircuitClosed;
        }

        handlers?.Invoke();
    }

    private static async Task InvokeHandlersAsync(Func<Task>? handlers)
    {
        if (handlers == null)
        {
            return;
        }

        foreach (Func<Task> handler in handlers.GetInvocationList())
        {
            await handler();
        }
    }
}
