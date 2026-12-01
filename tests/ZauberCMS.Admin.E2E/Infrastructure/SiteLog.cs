using System.Collections.Concurrent;
using System.Globalization;
using Serilog;
using Serilog.Configuration;
using Serilog.Core;
using Serilog.Events;

namespace ZauberCMS.Admin.E2E.Infrastructure;

/// <summary>
/// The test site's log, kept in memory (a Serilog sink beside the file one, set in <see cref="AdminSite"/>'s
/// configuration), so a test can fail on an error the site logged while it ran: <see cref="Mark"/> before,
/// <see cref="ErrorsSince"/> after. The site is shared by the run, so a line can come from a test running beside it.
/// </summary>
public sealed class SiteLog : ILogEventSink
{
    public static SiteLog Instance { get; } = new();

    private readonly ConcurrentQueue<(long Number, LogEvent Event)> _events = new();
    private long _count;

    public void Emit(LogEvent logEvent) => _events.Enqueue((Interlocked.Increment(ref _count), logEvent));

    /// <summary>Where the log is now.</summary>
    public long Mark() => Interlocked.Read(ref _count);

    /// <summary>The error and fatal lines logged after <paramref name="mark"/>, as <c>[ERR] …</c> / <c>[FTL] …</c>.</summary>
    public List<string> ErrorsSince(long mark) =>
        _events.Where(e => e.Number > mark && e.Event.Level >= LogEventLevel.Error)
            .Select(e => Format(e.Event))
            .ToList();

    private static string Format(LogEvent e)
    {
        var level = e.Level == LogEventLevel.Fatal ? "FTL" : "ERR";
        var source = e.Properties.TryGetValue("SourceContext", out var context) ? $" {context}" : "";
        var exception = e.Exception == null ? "" : $"\n    {e.Exception.GetType().Name}: {e.Exception.Message}";
        return $"[{level}]{source} {e.RenderMessage(CultureInfo.InvariantCulture)}{exception}";
    }
}

/// <summary>The sink's name in configuration (<c>Serilog:WriteTo:n:Name</c> = <c>CaptureSiteLog</c>).</summary>
public static class SiteLogSinkExtensions
{
    public static LoggerConfiguration CaptureSiteLog(this LoggerSinkConfiguration sinks) => sinks.Sink(SiteLog.Instance);
}
