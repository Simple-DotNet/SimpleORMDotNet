using SimpleORMDotNet.Core.Events;
using SimpleORMDotNet.Core.Infrastructure;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace SimpleORMDotNet.IntegrationTests;

/// <summary>
/// Base class for database integration tests that provides logging and common utilities.
/// </summary>
public abstract class DatabaseTestBase : IDisposable
{
    private static readonly object _lock = new();
    private static bool _loggingInitialized = false;
    private static readonly ConcurrentQueue<LogEntry> _logEntries = new();

    protected DatabaseTestBase()
    {
        EnsureLoggingInitialized();
    }

    private static void EnsureLoggingInitialized()
    {
        if (_loggingInitialized)
            return;

        lock (_lock)
        {
            if (_loggingInitialized)
                return;

            DatabaseEvents.Log += (sender, args) =>
            {
                var entry = new LogEntry(args.Level, args.Message, args.Exception, args.ErrorCode);
                _logEntries.Enqueue(entry);

                // Write to console for immediate visibility in test runners
                Console.WriteLine($"[{args.Level}] {args.Message}");
                if (args.Exception != null)
                {
                    Console.WriteLine($"Exception: {args.Exception.GetType().Name}: {args.Exception.Message}");
                }

                // Also write to debug output for debugging in IDE
                Debug.WriteLine($"[{args.Level}] {args.Message}");
            };

            _loggingInitialized = true;
        }
    }


    /// <summary>
    /// Clears captured log entries.
    /// </summary>
    protected static void ClearLogs()
    {
        _logEntries.Clear();
    }

    /// <summary>
    /// Gets all captured log entries.
    /// </summary>
    protected static LogEntry[] GetLogs()
    {
        return _logEntries.ToArray();
    }

    /// <summary>
    /// Gets logs filtered by minimum log level.
    /// </summary>
    protected static LogEntry[] GetLogs(LogLevel minLevel)
    {
        return _logEntries.Where(entry => entry.Level >= minLevel).ToArray();
    }

    /// <summary>
    /// Asserts that at least one log entry of the specified level contains the given substring.
    /// </summary>
    protected static void AssertLogContains(LogLevel level, string substring)
    {
        var logs = GetLogs(level);
        if (!logs.Any(entry => entry.Message.Contains(substring, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException($"No log entry at level {level} contains '{substring}'. Logs: {string.Join(", ", logs.Select(l => l.Message))}");
        }
    }

    /// <summary>
    /// Asserts that no log entry of the specified level contains the given substring.
    /// </summary>
    protected static void AssertLogDoesNotContain(LogLevel level, string substring)
    {
        var logs = GetLogs(level);
        if (logs.Any(entry => entry.Message.Contains(substring, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException($"Found log entry at level {level} containing '{substring}'.");
        }
    }

    public virtual void Dispose()
    {
        // Optionally clear logs after each test
        // ClearLogs();
    }

    /// <summary>
    /// Represents a captured log entry.
    /// </summary>
    protected sealed record LogEntry(LogLevel Level, string Message, Exception? Exception, DatabaseErrorCode ErrorCode);
}