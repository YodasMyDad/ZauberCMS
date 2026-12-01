using Microsoft.Extensions.Logging;
using ZauberCMS.Core.Sections.Interfaces;

namespace ZauberCMS.Components.Admin.Layout;

/// <summary>
/// The sections the signed-in user may open, as the header's links and the drawer's tiles (<see cref="SectionLinks"/>)
/// show them: read once for the layout and shared, so "Try again" in either reads them again for both (ZA-729).
/// <see cref="SectionLayout"/> cascades one; links on their own read their own.
/// </summary>
internal sealed class SectionList
{
    private Task? _reading;

    /// <summary>The sections read last; none before the first read, or after one that failed.</summary>
    public IReadOnlyList<ISection> Sections { get; private set; } = [];

    /// <summary>Whether the last read failed (the error is in the log).</summary>
    public bool Failed { get; private set; }

    /// <summary>Whether a read has finished.</summary>
    public bool Read { get; private set; }

    /// <summary>Raised when a read has finished, on the circuit's thread.</summary>
    public event Action? Changed;

    /// <summary>Reads the sections unless they have been read (or are being read: that read is awaited).</summary>
    public Task ReadOnceAsync(Func<Task<IReadOnlyList<ISection>>> read, ILogger logger) =>
        Read && _reading == null ? Task.CompletedTask : ReadAsync(read, logger);

    /// <summary>Reads the sections again ("Try again"); while a read runs, that read is awaited.</summary>
    public async Task ReadAsync(Func<Task<IReadOnlyList<ISection>>> read, ILogger logger)
    {
        if (_reading != null)
        {
            await _reading;
            return;
        }

        _reading = RunAsync(read, logger);
        try
        {
            await _reading;
        }
        finally
        {
            _reading = null;
        }

        Changed?.Invoke();
    }

    private async Task RunAsync(Func<Task<IReadOnlyList<ISection>>> read, ILogger logger)
    {
        try
        {
            Sections = await read();
            Failed = false;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The check reads the roles on a cache miss: its error shows in the links' place (ZA-215, D32)
            logger.LogError(ex, "The sections of the admin header could not be loaded");
            Sections = [];
            Failed = true;
        }
        finally
        {
            Read = true;
        }
    }
}
