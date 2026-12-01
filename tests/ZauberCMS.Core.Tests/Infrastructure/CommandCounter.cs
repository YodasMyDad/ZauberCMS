using System.Data.Common;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ZauberCMS.Core.Tests.Infrastructure;

/// <summary>
/// Counts the database commands the site's DbContexts run while it is alive (those <paramref name="filter"/> keeps),
/// through EF Core's diagnostic events; the site is told apart from other tests by its connection string.
/// </summary>
internal sealed class CommandCounter : IObserver<DiagnosticListener>, IObserver<KeyValuePair<string, object?>>, IDisposable
{
    private readonly string? _connectionString;
    private readonly Func<DbCommand, bool> _filter;
    private readonly List<IDisposable> _subscriptions = [];
    private readonly List<string> _texts = [];
    private int _count;

    public CommandCounter(TestSite site, Func<DbCommand, bool>? filter = null)
    {
        _connectionString = site.Services.GetRequiredService<IConfiguration>()["Zauber:ConnectionString"];
        _filter = filter ?? (_ => true);
        _subscriptions.Add(DiagnosticListener.AllListeners.Subscribe(this));
    }

    public int Count => _count;

    /// <summary>The text of each command counted.</summary>
    public IReadOnlyList<string> Texts
    {
        get
        {
            lock (_texts)
            {
                return [.. _texts];
            }
        }
    }

    public void OnNext(DiagnosticListener value)
    {
        if (value.Name == DbLoggerCategory.Name)
        {
            lock (_subscriptions)
            {
                _subscriptions.Add(value.Subscribe(this));
            }
        }
    }

    public void OnNext(KeyValuePair<string, object?> value)
    {
        if (value.Key == RelationalEventId.CommandExecuting.Name && value.Value is CommandEventData data &&
            data.Context?.Database.GetConnectionString() == _connectionString && _filter(data.Command))
        {
            Interlocked.Increment(ref _count);
            lock (_texts)
            {
                _texts.Add(data.Command.CommandText);
            }
        }
    }

    public void OnError(Exception error)
    {
    }

    public void OnCompleted()
    {
    }

    public void Dispose()
    {
        lock (_subscriptions)
        {
            _subscriptions.ForEach(s => s.Dispose());
        }
    }
}
