using SimpleORMDotNet.Core.Infrastructure;
using SimpleORMDotNet.Core.Events;
using System.Net.Sockets;

namespace SimpleORMDotNet.Core.Protocol;

/// <summary>
/// Base class for all database connection implementations.
/// Provides common functionality and abstract methods for database operations.
/// </summary>
/// <remarks>
/// This class serves as the foundation for all database-specific connection implementations
/// including SQLite, PostgreSQL, MySQL, and others. All implementations wrap the low-level
/// RawDatabaseConnection for protocol handling.
/// </remarks>
public abstract class DatabaseConnection : IDatabaseConnection
{
    protected readonly int _dbType;

    protected DatabaseConnection(int dbType)
    {
        _dbType = dbType;
    }

    protected string DbTypeName => _dbType switch
    {
        0 => "SQLite",
        1 => "PostgreSQL",
        2 => "Oracle",
        3 => "Cassandra",
        4 => "MongoDB",
        5 => "CouchDB",
        6 => "Azure SQL",
        7 => "Amazon Aurora",
        _ => "Unknown"
    };

    public virtual bool IsConnected => false;
    public virtual string DatabaseName => "Unknown";
    public virtual string ServerVersion => "Unknown";

    public abstract Task<int> ExecuteNonQueryAsync(string sql, object?[] parameters, CancellationToken ct);
    public abstract Task<IDataReader> ExecuteReaderAsync(string sql, object?[] parameters, CancellationToken ct);
    public virtual Task BeginTransactionAsync(CancellationToken ct) => Task.CompletedTask;
    public virtual Task CommitAsync(CancellationToken ct) => Task.CompletedTask;
    public virtual Task RollbackAsync(CancellationToken ct) => Task.CompletedTask;
    public abstract void Dispose();
    public abstract ValueTask DisposeAsync();
}

/// <summary>
/// SQLite database connection using the internal VFS engine.
/// Fully AOT-compatible with zero external dependencies.
/// </summary>
/// <remarks>
/// Supports:
/// - In-memory databases (:memory:)
/// - File-based databases
/// - Full CRUD operations
/// - Transactions
/// - Connection pooling
/// </remarks>
internal sealed class SqliteConnection : DatabaseConnection
{
    private readonly RawDatabaseConnection _raw;

    private SqliteConnection(RawDatabaseConnection raw) : base(0)
    {
        _raw = raw;
    }

    public static async Task<IDatabaseConnection> OpenAsync(ConnectionSettings settings, CancellationToken ct)
    {
        var raw = await RawDatabaseConnection.OpenAsync(settings, 0, ct);
        return new SqliteConnection(raw);
    }

    public override bool IsConnected => _raw.IsConnected;
    public override string DatabaseName => _raw.DatabaseName;
    public override string ServerVersion => _raw.ServerVersion;

    public override Task<int> ExecuteNonQueryAsync(string sql, object?[] parameters, CancellationToken ct)
        => _raw.ExecuteNonQueryAsync(sql, parameters, ct);

    public override Task<IDataReader> ExecuteReaderAsync(string sql, object?[] parameters, CancellationToken ct)
        => _raw.ExecuteReaderAsync(sql, parameters, ct);

    public override Task BeginTransactionAsync(CancellationToken ct) => _raw.BeginTransactionAsync(ct);
    public override Task CommitAsync(CancellationToken ct) => _raw.CommitAsync(ct);
    public override Task RollbackAsync(CancellationToken ct) => _raw.RollbackAsync(ct);

    public override void Dispose() => _raw.DisposeAsync().AsTask().Wait();
    public override ValueTask DisposeAsync() => _raw.DisposeAsync();
}

/// <summary>
/// PostgreSQL database connection using the native wire protocol.
/// Fully AOT-compatible with zero external dependencies.
/// </summary>
/// <remarks>
/// Implements PostgreSQL Frontend/Backend Protocol 3.0.
/// Supports:
/// - Full CRUD operations
/// - Prepared statements
/// - Transactions
/// - Connection pooling
/// - Parameter binding
/// </remarks>
internal sealed class PostgresConnection : DatabaseConnection
{
    private readonly RawDatabaseConnection _raw;

    private PostgresConnection(RawDatabaseConnection raw) : base(1)
    {
        _raw = raw;
    }

    public static async Task<IDatabaseConnection> OpenAsync(ConnectionSettings settings, CancellationToken ct)
    {
        var raw = await RawDatabaseConnection.OpenAsync(settings, 1, ct);
        return new PostgresConnection(raw);
    }

    public override bool IsConnected => _raw.IsConnected;
    public override string DatabaseName => _raw.DatabaseName;
    public override string ServerVersion => _raw.ServerVersion;

    public override Task<int> ExecuteNonQueryAsync(string sql, object?[] parameters, CancellationToken ct)
        => _raw.ExecuteNonQueryAsync(sql, parameters, ct);

    public override Task<IDataReader> ExecuteReaderAsync(string sql, object?[] parameters, CancellationToken ct)
        => _raw.ExecuteReaderAsync(sql, parameters, ct);

    public override Task BeginTransactionAsync(CancellationToken ct) => _raw.BeginTransactionAsync(ct);
    public override Task CommitAsync(CancellationToken ct) => _raw.CommitAsync(ct);
    public override Task RollbackAsync(CancellationToken ct) => _raw.RollbackAsync(ct);

    public override void Dispose() => _raw.DisposeAsync().AsTask().Wait();
    public override ValueTask DisposeAsync() => _raw.DisposeAsync();
}

/// <summary>
/// MySQL database connection using the native wire protocol.
/// Fully AOT-compatible with zero external dependencies.
/// </summary>
/// <remarks>
/// Implements MySQL Client/Server Protocol.
/// Supports:
/// - Full CRUD operations (in development)
/// - Handshake authentication
/// - Transactions
/// - Connection pooling
/// Note: Query execution is partially implemented. Full support coming in Phase 3.
/// </remarks>
internal sealed class MySqlRawConnection : DatabaseConnection
{
    private readonly RawDatabaseConnection _raw;

    private MySqlRawConnection(RawDatabaseConnection raw) : base(7)
    {
        _raw = raw;
    }

    public static async Task<IDatabaseConnection> OpenAsync(ConnectionSettings settings, CancellationToken ct)
    {
        // MySQL handshake is performed inside RawDatabaseConnection.OpenAsync
        var raw = await RawDatabaseConnection.OpenAsync(settings, 7, ct);
        return new MySqlRawConnection(raw);
    }

    public override bool IsConnected => _raw.IsConnected;
    public override string DatabaseName => _raw.DatabaseName;
    public override string ServerVersion => _raw.ServerVersion;

    public override Task<int> ExecuteNonQueryAsync(string sql, object?[] parameters, CancellationToken ct)
        => _raw.ExecuteNonQueryAsync(sql, parameters, ct);

    public override Task<IDataReader> ExecuteReaderAsync(string sql, object?[] parameters, CancellationToken ct)
        => _raw.ExecuteReaderAsync(sql, parameters, ct);

    public override Task BeginTransactionAsync(CancellationToken ct) => _raw.BeginTransactionAsync(ct);
    public override Task CommitAsync(CancellationToken ct) => _raw.CommitAsync(ct);
    public override Task RollbackAsync(CancellationToken ct) => _raw.RollbackAsync(ct);

    public override void Dispose() => _raw.DisposeAsync().AsTask().Wait();
    public override ValueTask DisposeAsync() => _raw.DisposeAsync();
}
