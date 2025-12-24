using System.Diagnostics;
using SimpleORMDotNet.Core.Infrastructure;

namespace SimpleORMDotNet.Core.Events;

public enum LogLevel
{
    Debug,
    Information,
    Warning,
    Error,
    Critical
}

public sealed class LogEventArgs : EventArgs
{
    public LogLevel Level { get; init; }
    public string Message { get; init; } = string.Empty;
    public Exception? Exception { get; init; }
    public DatabaseErrorCode ErrorCode { get; init; } = DatabaseErrorCode.None;
}

public sealed class CacheEventArgs : EventArgs
{
    public string EntityType { get; init; } = string.Empty;
    public object? Key { get; init; }
    public int CacheSize { get; init; }
}

public sealed class DatabaseEventArgs : EventArgs
{
    public string? Sql { get; init; }
    public object?[]? Parameters { get; init; }
    public TimeSpan Duration { get; init; }
    public Exception? Exception { get; init; }
}

public static class DatabaseEvents
{
    public static event EventHandler<LogEventArgs>? Log;
    public static event EventHandler<DatabaseEventArgs>? QueryExecuted;
    public static event EventHandler<DatabaseEventArgs>? ConnectionOpening;
    public static event EventHandler<DatabaseEventArgs>? ConnectionOpened;
    public static event EventHandler<DatabaseEventArgs>? ConnectionClosing;
    public static event EventHandler<DatabaseEventArgs>? ConnectionClosed;
    public static event EventHandler<DatabaseEventArgs>? ConnectionError;
    public static event EventHandler<CacheEventArgs>? CacheHit;
    public static event EventHandler<CacheEventArgs>? CacheMiss;
    public static event EventHandler<CacheEventArgs>? CacheEviction;

    internal static void OnLog(LogLevel level, string message, Exception? exception = null)
    {
        OnLog(level, message, exception, DatabaseErrorCode.None);
    }

    internal static void OnLog(LogLevel level, string message, Exception? exception, DatabaseErrorCode errorCode)
    {
        Log?.Invoke(null, new LogEventArgs { Level = level, Message = message, Exception = exception, ErrorCode = errorCode });
    }

    internal static void OnQueryExecuted(string sql, object?[]? parameters, TimeSpan duration, Exception? exception = null)
    {
        if (exception != null)
        {
            OnLog(LogLevel.Error, $"Query failed: {sql}", exception);
        }
        else
        {
            OnLog(LogLevel.Information, $"Query executed in {duration.TotalMilliseconds}ms: {sql}");
        }

        QueryExecuted?.Invoke(null, new DatabaseEventArgs 
        { 
            Sql = sql, 
            Parameters = parameters, 
            Duration = duration, 
            Exception = exception 
        });
    }

    internal static void OnConnectionOpening()
    {
        OnLog(LogLevel.Debug, "Opening connection...");
        ConnectionOpening?.Invoke(null, new DatabaseEventArgs());
    }

    internal static void OnConnectionOpened(TimeSpan duration)
    {
        OnLog(LogLevel.Information, $"Connection opened in {duration.TotalMilliseconds}ms");
        ConnectionOpened?.Invoke(null, new DatabaseEventArgs { Duration = duration });
    }

    internal static void OnConnectionClosing()
    {
        OnLog(LogLevel.Debug, "Closing connection...");
        ConnectionClosing?.Invoke(null, new DatabaseEventArgs());
    }

    internal static void OnConnectionClosed()
    {
        OnLog(LogLevel.Information, "Connection closed.");
        ConnectionClosed?.Invoke(null, new DatabaseEventArgs());
    }

    internal static void OnConnectionError(Exception exception)
    {
        OnLog(LogLevel.Error, "Connection error", exception);
        ConnectionError?.Invoke(null, new DatabaseEventArgs { Exception = exception });
    }

    internal static void OnCacheHit(string entityType, object? key, int cacheSize)
    {
        CacheHit?.Invoke(null, new CacheEventArgs { EntityType = entityType, Key = key, CacheSize = cacheSize });
    }

    internal static void OnCacheMiss(string entityType, object? key, int cacheSize)
    {
        CacheMiss?.Invoke(null, new CacheEventArgs { EntityType = entityType, Key = key, CacheSize = cacheSize });
    }

    internal static void OnCacheEviction(string entityType, object? key, int cacheSize)
    {
        CacheEviction?.Invoke(null, new CacheEventArgs { EntityType = entityType, Key = key, CacheSize = cacheSize });
    }
}