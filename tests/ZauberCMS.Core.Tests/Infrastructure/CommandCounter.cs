using System.Collections.Concurrent;
using System.Data.Common;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ZauberCMS.Core.Tests.Infrastructure;

/// <summary>
/// Counts the database commands the site's DbContexts run while it is alive (those <paramref name="filter"/> keeps),
/// through EF Core's diagnostic events; the site is told apart from other tests by its connection string. EF Core's
/// SQL Server provider adds an <c>Application Name</c> to it, so the two are compared by their keys without that one:
/// compared as text, nothing matched on SQL Server and a test asserting no such command passed there for nothing
/// (ZA-701). <see cref="Seen"/> lets a test show it counted the site's commands at all.
/// </summary>
internal sealed class CommandCounter : IObserver<DiagnosticListener>, IObserver<KeyValuePair<string, object?>>, IDisposable
{
    private readonly DbConnectionStringBuilder? _connectionString;
    private readonly ConcurrentDictionary<string, bool> _isSite = new(StringComparer.Ordinal);
    private readonly Func<DbCommand, bool> _filter;
    private readonly List<IDisposable> _subscriptions = [];
    private readonly List<string> _texts = [];
    private int _count;
    private int _seen;

    public CommandCounter(TestSite site, Func<DbCommand, bool>? filter = null)
    {
        _connectionString = Keys(site.Services.GetRequiredService<IConfiguration>()["Zauber:ConnectionString"]);
        _filter = filter ?? (_ => true);
        _subscriptions.Add(DiagnosticListener.AllListeners.Subscribe(this));
    }

    public int Count => _count;

    /// <summary>Every command the site ran while counting, whatever the filter says.</summary>
    public int Seen => _seen;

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
        if (value.Key != RelationalEventId.CommandExecuting.Name || value.Value is not CommandEventData data ||
            !IsSite(data.Context?.Database.GetConnectionString()))
        {
            return;
        }

        Interlocked.Increment(ref _seen);
        if (_filter(data.Command))
        {
            Interlocked.Increment(ref _count);
            lock (_texts)
            {
                _texts.Add(data.Command.CommandText);
            }
        }
    }

    private bool IsSite(string? connectionString) =>
        connectionString != null && _connectionString != null &&
        _isSite.GetOrAdd(connectionString, s => Keys(s)!.EquivalentTo(_connectionString));

    private static DbConnectionStringBuilder? Keys(string? connectionString)
    {
        if (connectionString == null)
        {
            return null;
        }

        var keys = new DbConnectionStringBuilder { ConnectionString = connectionString };
        keys.Remove("Application Name");
        return keys;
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
