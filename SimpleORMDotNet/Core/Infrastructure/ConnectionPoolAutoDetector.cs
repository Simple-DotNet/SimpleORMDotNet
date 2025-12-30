using SimpleORMDotNet.Core;
using SimpleORMDotNet.Core.Events;
using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace SimpleORMDotNet.Core.Infrastructure;

/// <summary>
/// Automatically detects database connection limits.
/// Falls back to safe defaults if detection fails or lacks permissions.
/// Results are cached per connection string to avoid repeated queries.
/// </summary>
internal static class ConnectionPoolAutoDetector
{
    private static readonly ConcurrentDictionary<string, int> _detectedLimits = new();
    private const int DefaultFallback = 20;
    private const double SafetyMargin = 0.8; // Use 80% of detected limit

    /// <summary>
    /// Detects the maximum connection pool size for the given database.
    /// Returns 80% of the database's connection limit, or 20 if detection fails.
    /// </summary>
    public static async Task<int> DetectMaxPoolSizeAsync(
        IDatabaseConnection connection,
        DatabaseType dbType,
        string connectionKey,
        CancellationToken ct = default)
    {
        // Return cached result if available
        if (_detectedLimits.TryGetValue(connectionKey, out int cachedLimit))
        {
            DatabaseEvents.OnLog(LogLevel.Debug, $"Using cached pool limit: {cachedLimit}");
            return cachedLimit;
        }

        DatabaseEvents.OnLog(LogLevel.Information, "Auto-detecting database connection limits...");

        try
        {
            int serverLimit = await QueryConnectionLimitAsync(connection, dbType, ct);

            if (serverLimit > 0)
            {
                // Use 80% of server limit as safe pool size
                int poolSize = (int)(serverLimit * SafetyMargin);

                // Ensure minimum of 5, maximum of 1000
                poolSize = Math.Max(5, Math.Min(1000, poolSize));

                _detectedLimits[connectionKey] = poolSize;

                DatabaseEvents.OnLog(LogLevel.Information,
                    $"✓ Detected server limit: {serverLimit} connections. " +
                    $"Using pool size: {poolSize} ({SafetyMargin:P0} of limit)");

                return poolSize;
            }
        }
        catch (Exception ex)
        {
            // Permission denied or query not supported - use safe default
            DatabaseEvents.OnLog(LogLevel.Warning,
                $"Could not auto-detect connection limits: {ex.Message}. " +
                $"Using safe default: {DefaultFallback}");
        }

        // Cache the fallback to avoid repeated failed attempts
        _detectedLimits[connectionKey] = DefaultFallback;
        return DefaultFallback;
    }

    /// <summary>
    /// Queries the database for its connection limit.
    /// Returns -1 if the query is not supported or permissions are insufficient.
    /// </summary>
    private static async Task<int> QueryConnectionLimitAsync(
        IDatabaseConnection connection,
        DatabaseType dbType,
        CancellationToken ct)
    {
        string sql = dbType switch
        {
            DatabaseType.Postgres => "SHOW max_connections",
            DatabaseType.MySql => "SHOW VARIABLES LIKE 'max_connections'",
            DatabaseType.SqlServer => "SELECT @@MAX_CONNECTIONS",
            DatabaseType.Sqlite => "PRAGMA max_page_count", // SQLite has no connection limit
            DatabaseType.MongoDB => "db.serverStatus().connections.available", // Pseudo-query
            DatabaseType.Cassandra => "SELECT * FROM system.local", // No direct limit query
            DatabaseType.CouchDB => "", // HTTP-based, no SQL query
            _ => ""
        };

        if (string.IsNullOrEmpty(sql))
        {
            DatabaseEvents.OnLog(LogLevel.Debug,
                $"Connection limit auto-detection not implemented for {dbType}");
            return -1;
        }

        // Special handling per database type
        return dbType switch
        {
            DatabaseType.Postgres => await QueryPostgresLimitAsync(connection, sql, ct),
            DatabaseType.MySql => await QueryMySqlLimitAsync(connection, sql, ct),
            DatabaseType.SqlServer => await QuerySqlServerLimitAsync(connection, sql, ct),
            DatabaseType.Sqlite => 0, // SQLite has no connection limit (file-based)
            _ => -1
        };
    }

    private static async Task<int> QueryPostgresLimitAsync(
        IDatabaseConnection connection,
        string sql,
        CancellationToken ct)
    {
        try
        {
            using var reader = await connection.ExecuteReaderAsync(sql, Array.Empty<object?>(), ct);
            if (await reader.ReadAsync(ct))
            {
                var value = reader.GetValue<string>(0);
                if (int.TryParse(value, out int limit))
                {
                    DatabaseEvents.OnLog(LogLevel.Debug, $"PostgreSQL max_connections: {limit}");
                    return limit;
                }
            }
        }
        catch (Exception ex)
        {
            DatabaseEvents.OnLog(LogLevel.Debug,
                $"Failed to query PostgreSQL connection limit: {ex.Message}");
        }
        return -1;
    }

    private static async Task<int> QueryMySqlLimitAsync(
        IDatabaseConnection connection,
        string sql,
        CancellationToken ct)
    {
        try
        {
            using var reader = await connection.ExecuteReaderAsync(sql, Array.Empty<object?>(), ct);
            if (await reader.ReadAsync(ct))
            {
                // Result: Variable_name | Value
                var value = reader.GetValue<string>(1); // Second column is the value
                if (int.TryParse(value, out int limit))
                {
                    DatabaseEvents.OnLog(LogLevel.Debug, $"MySQL max_connections: {limit}");
                    return limit;
                }
            }
        }
        catch (Exception ex)
        {
            DatabaseEvents.OnLog(LogLevel.Debug,
                $"Failed to query MySQL connection limit: {ex.Message}");
        }
        return -1;
    }

    private static async Task<int> QuerySqlServerLimitAsync(
        IDatabaseConnection connection,
        string sql,
        CancellationToken ct)
    {
        try
        {
            using var reader = await connection.ExecuteReaderAsync(sql, Array.Empty<object?>(), ct);
            if (await reader.ReadAsync(ct))
            {
                var limit = reader.GetValue<int>(0);
                DatabaseEvents.OnLog(LogLevel.Debug, $"SQL Server max connections: {limit}");
                return limit;
            }
        }
        catch (Exception ex)
        {
            DatabaseEvents.OnLog(LogLevel.Debug,
                $"Failed to query SQL Server connection limit: {ex.Message}");
        }
        return -1;
    }

    /// <summary>
    /// Clears the cached connection limits.
    /// Useful for testing or when database configuration changes.
    /// </summary>
    internal static void ClearCache()
    {
        _detectedLimits.Clear();
        DatabaseEvents.OnLog(LogLevel.Debug, "Connection pool limit cache cleared");
    }

    /// <summary>
    /// Gets the cached limit for a connection key without querying the database.
    /// Returns null if not cached.
    /// </summary>
    internal static int? GetCachedLimit(string connectionKey)
    {
        return _detectedLimits.TryGetValue(connectionKey, out int limit) ? limit : null;
    }
}
