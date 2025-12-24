using SimpleORMDotNet.Core.Events;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SimpleORMDotNet.Core.Infrastructure;

/// <summary>
/// Provides database and server statistics with permission checks.
/// </summary>
public sealed class DatabaseStats
{
    private readonly int _databaseType;
    private readonly Func<CancellationToken, Task<IDatabaseConnection>> _rentConnection;
    private readonly Action<IDatabaseConnection> _returnConnection;
    private readonly Action<LogLevel, string, Exception?> _log;

    /// <summary>
    /// Initializes a new instance of the <see cref="DatabaseStats"/> class.
    /// </summary>
    /// <param name="databaseType">The database type constant from <see cref="DatabaseTypes"/>.</param>
    /// <param name="rentConnection">A function that rents a database connection.</param>
    /// <param name="returnConnection">An action that returns a connection to the pool.</param>
    /// <param name="log">Optional logging action; defaults to <see cref="DatabaseEvents.OnLog"/>.</param>
    public DatabaseStats(
        int databaseType,
        Func<CancellationToken, Task<IDatabaseConnection>> rentConnection,
        Action<IDatabaseConnection> returnConnection,
        Action<LogLevel, string, Exception?>? log = null)
    {
        _databaseType = databaseType;
        _rentConnection = rentConnection ?? throw new ArgumentNullException(nameof(rentConnection));
        _returnConnection = returnConnection ?? throw new ArgumentNullException(nameof(returnConnection));
        _log = log ?? DatabaseEvents.OnLog;
    }

    /// <summary>
    /// Gets the sizes (row count) of all user tables in the current database.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A dictionary mapping table names to row counts.</returns>
    /// <remarks>
    /// Permission errors are logged as warnings and the corresponding table is omitted from the result.
    /// </remarks>
    public async Task<Dictionary<string, long>> GetTableSizesAsync(CancellationToken cancellationToken = default)
    {
        var result = new Dictionary<string, long>();
        var connection = await _rentConnection(cancellationToken);
        try
        {
            var tableNames = await GetTableNamesAsync(connection, cancellationToken);
            foreach (var table in tableNames)
            {
                try
                {
                    var count = await GetRowCountAsync(connection, table, cancellationToken);
                    result[table] = count;
                }
                catch (Exception ex) when (IsPermissionException(ex))
                {
                    _log(LogLevel.Warning, $"Insufficient permissions to read table '{table}'. Skipping.", ex);
                }
                catch (Exception ex)
                {
                    _log(LogLevel.Error, $"Failed to get row count for table '{table}'.", ex);
                    throw;
                }
            }
        }
        finally
        {
            _returnConnection(connection);
        }
        return result;
    }

    private async Task<List<string>> GetTableNamesAsync(IDatabaseConnection connection, CancellationToken ct)
    {
        string sql = _databaseType switch
        {
            (int)DatabaseType.Sqlite => "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%'",
            (int)DatabaseType.Postgres => "SELECT table_name FROM information_schema.tables WHERE table_schema = 'public' AND table_type = 'BASE TABLE'",
            (int)DatabaseType.SqlServer => "SELECT table_name FROM information_schema.tables WHERE table_type = 'BASE TABLE'",
            (int)DatabaseType.MySql => "SELECT table_name FROM information_schema.tables WHERE table_schema = DATABASE()",
            (int)DatabaseType.Oracle => "SELECT table_name FROM user_tables",
            _ => throw new NotImplementedException($"Table enumeration not implemented for database type {_databaseType}.")
        };

        var reader = await connection.ExecuteReaderAsync(sql, parameters: Array.Empty<object?>(), ct);
        var names = new List<string>();
        while (await reader.ReadAsync(ct))
        {
            names.Add(reader.GetValue<string>(0));
        }
        await reader.DisposeAsync();
        return names;
    }

    private async Task<long> GetRowCountAsync(IDatabaseConnection connection, string tableName, CancellationToken ct)
    {
        string sql = _databaseType switch
        {
            (int)DatabaseType.Sqlite => $"SELECT COUNT(*) FROM \"{tableName}\"",
            (int)DatabaseType.Postgres => $"SELECT COUNT(*) FROM \"{tableName}\"",
            (int)DatabaseType.SqlServer => $"SELECT COUNT(*) FROM [{tableName}]",
            (int)DatabaseType.MySql => $"SELECT COUNT(*) FROM `{tableName}`",
            (int)DatabaseType.Oracle => $"SELECT COUNT(*) FROM \"{tableName}\"",
            _ => throw new NotImplementedException($"Row count not implemented for database type {_databaseType}.")
        };

        var reader = await connection.ExecuteReaderAsync(sql, parameters: Array.Empty<object?>(), ct);
        if (await reader.ReadAsync(ct))
        {
            return reader.GetValue<long>(0);
        }
        await reader.DisposeAsync();
        return 0;
    }

    private static bool IsPermissionException(Exception ex)
    {
        // Simplistic detection; in a real implementation we would examine database-specific error codes.
        var message = ex.Message.ToLowerInvariant();
        return message.Contains("permission") || message.Contains("access denied") || message.Contains("insufficient privilege");
    }
}