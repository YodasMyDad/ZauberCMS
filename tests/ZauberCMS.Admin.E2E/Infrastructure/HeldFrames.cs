using System.Text;
using Microsoft.Playwright;

namespace ZauberCMS.Admin.E2E.Infrastructure;

/// <summary>
/// Holds the circuit's messages to the page, in order, from the first one that contains <paramref name="trigger"/>
/// (a JS interop call's name) until <see cref="Release"/>: a slow connection made as long as a test needs. Route the
/// page's <c>/_blazor</c> web socket through <see cref="Route"/>, then <see cref="Reset"/> to arm it. The page's own
/// messages to the server are never held.
/// </summary>
public sealed class HeldFrames(string trigger)
{
    private readonly Lock _lock = new();
    private readonly List<(IWebSocketRoute Page, IWebSocketFrame Frame)> _queue = [];
    private TaskCompletionSource _holding = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private bool _armed;
    private bool _isHolding;

    /// <summary>Completes once the trigger has come and the messages are held.</summary>
    public Task Holding => _holding.Task;

    /// <summary>Arms it: the next message with the trigger, and every one after it, is held.</summary>
    public void Reset()
    {
        lock (_lock)
        {
            _armed = true;
            _isHolding = false;
            _queue.Clear();
            _holding = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        }
    }

    public void Route(IWebSocketRoute page)
    {
        var server = page.ConnectToServer();
        server.OnMessage(frame =>
        {
            lock (_lock)
            {
                if (_armed && !_isHolding && Text(frame).Contains(trigger, StringComparison.Ordinal))
                {
                    _isHolding = true;
                    _holding.TrySetResult();
                }

                if (_isHolding)
                {
                    _queue.Add((page, frame));
                    return;
                }
            }

            Send(page, frame);
        });
    }

    /// <summary>Sends what was held, in order, and holds nothing more until armed again.</summary>
    public void Release()
    {
        lock (_lock)
        {
            foreach (var (page, frame) in _queue)
            {
                Send(page, frame);
            }

            _queue.Clear();
            _isHolding = false;
            _armed = false;
        }
    }

    private static string Text(IWebSocketFrame frame) => frame.Text ?? Encoding.UTF8.GetString(frame.Binary ?? []);

    private static void Send(IWebSocketRoute page, IWebSocketFrame frame)
    {
        if (frame.Binary != null)
        {
            page.Send(frame.Binary);
        }
        else
        {
            page.Send(frame.Text ?? "");
        }
    }
}
