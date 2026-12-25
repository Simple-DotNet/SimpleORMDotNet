using SimpleORMDotNet.Core.Migrations;
using SimpleORMDotNet.Core.Infrastructure;
using SimpleORMDotNet.Core.Events;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SimpleORMDotNet.Core;

public sealed class DatabaseFacade
{
    private readonly StaticDbContext _context;

    internal DatabaseFacade(StaticDbContext context)
    {
        _context = context;
    }

    public async Task<int> ExecuteSqlAsync(string sql, CancellationToken ct = default)
    {
        var connection = await ((StaticDbContextInternal)_context).RentConnectionAsync(ct);
        try
        {
            return await connection.ExecuteNonQueryAsync(sql, Array.Empty<object>(), ct);
        }
        finally
        {
            ((StaticDbContextInternal)_context).ReturnConnection(connection);
        }
    }

    /// <summary>
    /// Executes a raw SQL command (non-query) with optional parameters.
    /// Use this for INSERT, UPDATE, DELETE, or DDL statements.
    /// For queries that return data, use FromSqlRawAsync on the StaticSet instead.
    /// </summary>
    /// <param name="sql">The SQL command to execute</param>
    /// <param name="parameters">Optional parameters for the SQL command</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>Number of rows affected by the command</returns>
    public async Task<int> ExecuteSqlRawAsync(string sql, object?[] parameters, CancellationToken ct = default)
    {
        var connection = await ((StaticDbContextInternal)_context).RentConnectionAsync(ct);
        try
        {
            return await connection.ExecuteNonQueryAsync(sql, parameters ?? Array.Empty<object>(), ct);
        }
        finally
        {
            ((StaticDbContextInternal)_context).ReturnConnection(connection);
        }
    }

    /// <summary>
    /// Executes a raw SQL command (non-query) without parameters.
    /// Provided for EF Core API compatibility.
    /// Use this for INSERT, UPDATE, DELETE, or DDL statements.
    /// </summary>
    /// <param name="sql">The SQL command to execute</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>Number of rows affected by the command</returns>
    public async Task<int> ExecuteSqlRawAsync(string sql, CancellationToken ct = default)
    {
        return await ExecuteSqlRawAsync(sql, Array.Empty<object>(), ct);
    }

    /// <summary>
    /// Executes a raw SQL command (non-query) with FormattableString.
    /// Provided for EF Core API compatibility - use ExecuteSqlInterpolatedAsync instead.
    /// </summary>
    public async Task<int> ExecuteSqlRawAsync(FormattableString sql, CancellationToken ct = default)
    {
        return await ExecuteSqlInterpolatedAsync(sql, ct);
    }

    /// <summary>
    /// Executes a raw SQL command (non-query) with interpolated string parameters.
    /// Use this for INSERT, UPDATE, DELETE, or DDL statements.
    /// For queries that return data, use FromSqlInterpolatedAsync on the StaticSet instead.
    /// </summary>
    /// <param name="sql">The interpolated SQL command to execute</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>Number of rows affected by the command</returns>
    /// <example>
    /// await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM Users WHERE Age > {minAge}");
    /// </example>
    public async Task<int> ExecuteSqlInterpolatedAsync(FormattableString sql, CancellationToken ct = default)
    {
        return await ExecuteSqlRawAsync(sql.Format, sql.GetArguments(), ct);
    }

    /// <summary>
    /// Executes a SQL query and returns a single scalar value.
    /// Useful for COUNT, SUM, MAX, MIN, etc. or metadata queries.
    /// </summary>
    /// <typeparam name="T">The type of the scalar value to return</typeparam>
    /// <param name="sql">The SQL query that returns a single value</param>
    /// <param name="parameters">Optional parameters for the SQL query</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>The scalar value, or default(T) if no result</returns>
    public async Task<T?> ExecuteScalarAsync<T>(string sql, object?[]? parameters = null, CancellationToken ct = default)
    {
        var connection = await ((StaticDbContextInternal)_context).RentConnectionAsync(ct);
        try
        {
            var reader = await connection.ExecuteReaderAsync(sql, parameters ?? Array.Empty<object>(), ct);
            if (await reader.ReadAsync(ct))
            {
                var value = reader.GetValue<T>(0);
                return value;
            }
            return default;
        }
        finally
        {
            ((StaticDbContextInternal)_context).ReturnConnection(connection);
        }
    }

    /// <summary>
    /// Executes a SQL query and returns a list of dynamic objects (no entity mapping required).
    /// Useful for metadata queries, information_schema queries, or ad-hoc reporting.
    /// Each row is returned as a Dictionary&lt;string, object?&gt; with column names as keys.
    /// </summary>
    /// <param name="sql">The SQL query</param>
    /// <param name="parameters">Optional parameters for the SQL query</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>List of dictionaries, each representing a row</returns>
    public async Task<List<Dictionary<string, object?>>> SqlQueryAsync(string sql, object?[]? parameters = null, CancellationToken ct = default)
    {
        var connection = await ((StaticDbContextInternal)_context).RentConnectionAsync(ct);
        try
        {
            var reader = await connection.ExecuteReaderAsync(sql, parameters ?? Array.Empty<object>(), ct);
            var results = new List<Dictionary<string, object?>>();

            while (await reader.ReadAsync(ct))
            {
                var row = new Dictionary<string, object?>();
                for (int i = 0; i < reader.FieldCount; i++)
                {
                    var columnName = reader.GetName(i);
                    var value = reader.GetValue<object>(i);
                    row[columnName] = value;
                }
                results.Add(row);
            }

            return results;
        }
        finally
        {
            ((StaticDbContextInternal)_context).ReturnConnection(connection);
        }
    }

    public async Task MigrateAsync(CancellationToken ct = default)
    {
        if (_context is not IMigrationProvider provider)
            throw new InvalidOperationException("Context does not implement IMigrationProvider. Migrations require source generation.");

        var migrations = provider.GetAllMigrations();
        var historyService = new MigrationHistoryService("migrations.json");
        var history = await historyService.LoadAsync(ct);

        foreach (var migration in migrations)
        {
            if (!history.AppliedMigrations.Any(e => e.Id == migration.Id))
            {
                await provider.ApplyMigrationAsync(migration, ct);
                history.AppliedMigrations.Add(new AppliedMigration
                {
                    Id = migration.Id,
                    Description = migration.Id,
                    AppliedAt = DateTimeOffset.UtcNow
                });
                history.LastApplied = migration.Id;
            }
        }

        await historyService.SaveAsync(history, ct);
    }

    /// <summary>
    /// Tests if the database connection can be established and is functional.
    /// Executes a simple SELECT query to verify the connection works.
    /// </summary>
    /// <param name="ct">Cancellation token</param>
    /// <returns>True if connection succeeds and query executes, false otherwise</returns>
    public async Task<bool> CanConnectAsync(CancellationToken ct = default)
    {
        try
        {
            var connection = await ((StaticDbContextInternal)_context).RentConnectionAsync(ct);
            try
            {
                if (!connection.IsConnected)
                {
                    DatabaseEvents.OnLog(LogLevel.Warning, "CanConnectAsync: Connection IsConnected property returned false");
                    return false;
                }

                // Actually test the connection by executing a simple query
                var dbType = (DatabaseType)_context.Options.DatabaseType;
                string testQuery = dbType switch
                {
                    DatabaseType.Sqlite => "SELECT 1",
                    DatabaseType.Postgres => "SELECT 1",
                    DatabaseType.MySql => "SELECT 1",
                    DatabaseType.SqlServer => "SELECT 1",
                    DatabaseType.Cassandra => "SELECT now() FROM system.local",
                    DatabaseType.MongoDB => "SELECT 1", // Will be translated by connection
                    DatabaseType.CouchDB => "SELECT 1",
                    DatabaseType.Elasticsearch => "SELECT 1",
                    DatabaseType.Redis => "PING",
                    _ => "SELECT 1"
                };

                DatabaseEvents.OnLog(LogLevel.Debug, $"CanConnectAsync: Executing test query: {testQuery}");
                var reader = await connection.ExecuteReaderAsync(testQuery, Array.Empty<object>(), ct);

                // Try to read at least one row to ensure query executed
                bool hasRow = await reader.ReadAsync(ct);
                await reader.DisposeAsync();

                DatabaseEvents.OnLog(LogLevel.Information, $"CanConnectAsync: Connection test successful (query returned {(hasRow ? "data" : "no data")})");
                return true;
            }
            catch (Exception ex)
            {
                DatabaseEvents.OnLog(LogLevel.Error, $"CanConnectAsync: Connection test failed with exception: {ex.GetType().Name}: {ex.Message}", ex);
                return false;
            }
            finally
            {
                ((StaticDbContextInternal)_context).ReturnConnection(connection);
            }
        }
        catch (Exception ex)
        {
            DatabaseEvents.OnLog(LogLevel.Error, $"CanConnectAsync: Failed to rent connection: {ex.GetType().Name}: {ex.Message}", ex);
            return false;
        }
    }

    /// <summary>
    /// Opens a connection to the database and holds it for the duration of the context lifetime.
    /// This is useful when you want to ensure all operations use the same connection.
    /// The connection will be returned to the pool when CloseConnectionAsync() is called or the context is disposed.
    /// </summary>
    /// <param name="ct">Cancellation token</param>
    /// <returns>Task representing the async operation</returns>
    public async Task OpenConnectionAsync(CancellationToken ct = default)
    {
        var heldConnection = typeof(StaticDbContext).GetField("_heldConnection",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        if (heldConnection?.GetValue(_context) != null)
        {
            // Connection already open
            return;
        }

        var connection = await ((StaticDbContextInternal)_context).RentConnectionAsync(ct);
        heldConnection?.SetValue(_context, connection);
    }

    /// <summary>
    /// Closes the held connection and returns it to the pool.
    /// This should be called after OpenConnectionAsync() when you're done with the held connection.
    /// </summary>
    /// <param name="ct">Cancellation token</param>
    /// <returns>Task representing the async operation</returns>
    public Task CloseConnectionAsync(CancellationToken ct = default)
    {
        var heldConnectionField = typeof(StaticDbContext).GetField("_heldConnection",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        var connection = heldConnectionField?.GetValue(_context) as IDatabaseConnection;
        if (connection != null)
        {
            ((StaticDbContextInternal)_context).ReturnConnection(connection);
            heldConnectionField?.SetValue(_context, null);
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Executes a raw SQL command synchronously (non-query).
    /// Provided for synchronous scenarios - prefer ExecuteSqlRawAsync when possible.
    /// </summary>
    /// <returns>Number of rows affected by the command</returns>
    public int ExecuteSqlRaw(string sql, object?[]? parameters = null)
    {
        return ExecuteSqlRawAsync(sql, parameters ?? Array.Empty<object>()).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Rents a connection from the pool. The connection is returned when disposed.
    /// Use this for managing connection lifetime safely with using statement.
    /// </summary>
    /// <example>
    /// await using (var conn = await db.Database.RentConnectionAsync())
    /// {
    ///     // Use connection
    /// }
    /// // Connection automatically returned to pool
    /// </example>
    public async Task<RentedConnection> RentConnectionAsync(CancellationToken ct = default)
    {
        var connection = await ((StaticDbContextInternal)_context).RentConnectionAsync(ct);
        return new RentedConnection(connection, (StaticDbContextInternal)_context);
    }

    /// <summary>
    /// Gets the underlying connection. In SimpleORM, connections are pooled and not exposed directly.
    /// This method throws NotSupportedException as connections should not be accessed directly.
    /// Use RentConnectionAsync() or ExecuteSqlRawAsync() instead.
    /// </summary>
    /// <exception cref="NotSupportedException">Always thrown - use RentConnectionAsync instead</exception>
    public IDatabaseConnection GetConnection()
    {
        throw new NotSupportedException(
            "Direct connection access is not supported in SimpleORM. " +
            "Connections are managed by the connection pool. " +
            "Use Database.RentConnectionAsync() or Database.ExecuteSqlRawAsync() instead.");
    }
}

/// <summary>
/// A rented connection that returns to the pool when disposed.
/// </summary>
public sealed class RentedConnection : IAsyncDisposable, IDisposable
{
    private readonly IDatabaseConnection _connection;
    private readonly StaticDbContextInternal _context;
    private bool _disposed;

    internal RentedConnection(IDatabaseConnection connection, StaticDbContextInternal context)
    {
        _connection = connection;
        _context = context;
    }

    /// <summary>
    /// Gets the underlying database connection.
    /// </summary>
    public IDatabaseConnection Connection => _disposed ? throw new ObjectDisposedException(nameof(RentedConnection)) : _connection;

    public void Dispose()
    {
        if (!_disposed)
        {
            _context.ReturnConnection(_connection);
            _disposed = true;
        }
    }

    public ValueTask DisposeAsync()
    {
        if (!_disposed)
        {
            _context.ReturnConnection(_connection);
            _disposed = true;
        }
        return ValueTask.CompletedTask;
    }
}
