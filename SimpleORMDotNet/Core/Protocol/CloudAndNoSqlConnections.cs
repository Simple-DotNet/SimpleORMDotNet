using SimpleORMDotNet.Core.Infrastructure;
using SimpleORMDotNet.Core.Events;
using System.Net.Sockets;

namespace SimpleORMDotNet.Core.Protocol;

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

    public abstract Task ExecuteNonQueryAsync(string sql, object?[] parameters, CancellationToken ct);
    public abstract Task<IDataReader> ExecuteReaderAsync(string sql, object?[] parameters, CancellationToken ct);
    public virtual Task BeginTransactionAsync(CancellationToken ct) => Task.CompletedTask;
    public virtual Task CommitAsync(CancellationToken ct) => Task.CompletedTask;
    public virtual Task RollbackAsync(CancellationToken ct) => Task.CompletedTask;
    public abstract void Dispose();
    public abstract ValueTask DisposeAsync();
}

// SQLite Connection (wraps RawDatabaseConnection)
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

    public override Task ExecuteNonQueryAsync(string sql, object?[] parameters, CancellationToken ct)
        => _raw.ExecuteNonQueryAsync(sql, parameters, ct);

    public override Task<IDataReader> ExecuteReaderAsync(string sql, object?[] parameters, CancellationToken ct)
        => _raw.ExecuteReaderAsync(sql, parameters, ct);

    public override Task BeginTransactionAsync(CancellationToken ct) => _raw.BeginTransactionAsync(ct);
    public override Task CommitAsync(CancellationToken ct) => _raw.CommitAsync(ct);
    public override Task RollbackAsync(CancellationToken ct) => _raw.RollbackAsync(ct);

    public override void Dispose() => _raw.DisposeAsync().AsTask().Wait();
    public override ValueTask DisposeAsync() => _raw.DisposeAsync();
}

// PostgreSQL Connection (wraps RawDatabaseConnection)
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

    public override Task ExecuteNonQueryAsync(string sql, object?[] parameters, CancellationToken ct)
        => _raw.ExecuteNonQueryAsync(sql, parameters, ct);

    public override Task<IDataReader> ExecuteReaderAsync(string sql, object?[] parameters, CancellationToken ct)
        => _raw.ExecuteReaderAsync(sql, parameters, ct);

    public override Task BeginTransactionAsync(CancellationToken ct) => _raw.BeginTransactionAsync(ct);
    public override Task CommitAsync(CancellationToken ct) => _raw.CommitAsync(ct);
    public override Task RollbackAsync(CancellationToken ct) => _raw.RollbackAsync(ct);

    public override void Dispose() => _raw.DisposeAsync().AsTask().Wait();
    public override ValueTask DisposeAsync() => _raw.DisposeAsync();
}

// MySQL Raw Protocol Connection (wraps RawDatabaseConnection)
internal sealed class MySqlRawConnection : DatabaseConnection
{
    private readonly RawDatabaseConnection _raw;

    private MySqlRawConnection(RawDatabaseConnection raw) : base(7)
    {
        _raw = raw;
    }

    public static async Task<IDatabaseConnection> OpenAsync(ConnectionSettings settings, CancellationToken ct)
    {
        // Check if a provider is registered for MySQL (e.g., optional provider package)
        var provider = DatabaseProviderRegistry.GetProvider(DatabaseType.MySql);
        if (provider != null)
        {
            DatabaseEvents.OnLog(LogLevel.Debug, "Using registered MySQL provider.");
            return await provider.CreateConnectionAsync(settings, ct);
        }

        // Fall back to raw protocol implementation
        DatabaseEvents.OnLog(LogLevel.Debug, "No MySQL provider registered, using raw protocol.");
        var raw = await RawDatabaseConnection.OpenAsync(settings, 7, ct);
        // MySQL handshake is performed inside RawDatabaseConnection.OpenAsync
        return new MySqlRawConnection(raw);
    }

    public override bool IsConnected => _raw.IsConnected;
    public override string DatabaseName => _raw.DatabaseName;
    public override string ServerVersion => _raw.ServerVersion;

    public override Task ExecuteNonQueryAsync(string sql, object?[] parameters, CancellationToken ct)
        => _raw.ExecuteNonQueryAsync(sql, parameters, ct);

    public override Task<IDataReader> ExecuteReaderAsync(string sql, object?[] parameters, CancellationToken ct)
        => _raw.ExecuteReaderAsync(sql, parameters, ct);

    public override Task BeginTransactionAsync(CancellationToken ct) => _raw.BeginTransactionAsync(ct);
    public override Task CommitAsync(CancellationToken ct) => _raw.CommitAsync(ct);
    public override Task RollbackAsync(CancellationToken ct) => _raw.RollbackAsync(ct);

    public override void Dispose() => _raw.DisposeAsync().AsTask().Wait();
    public override ValueTask DisposeAsync() => _raw.DisposeAsync();
}

// Stub implementations for cloud/NoSQL databases
internal class OracleConnection : DatabaseConnection
{
    public OracleConnection() : base(2) { }

    public static Task<IDatabaseConnection> OpenAsync(ConnectionSettings settings, CancellationToken ct)
    {
        DatabaseEvents.OnLog(LogLevel.Error, "Attempted to open Oracle connection, but it is not yet implemented.");
        throw new NotImplementedException("Oracle support coming soon (Protocol implementation in progress).");
    }

    public override Task ExecuteNonQueryAsync(string sql, object?[] parameters, CancellationToken ct) => throw new NotImplementedException();
    public override Task<IDataReader> ExecuteReaderAsync(string sql, object?[] parameters, CancellationToken ct) => throw new NotImplementedException();
    public override void Dispose() { }
    public override ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

internal class CassandraConnection : DatabaseConnection
{
    public CassandraConnection() : base(3) { }

    public static Task<IDatabaseConnection> OpenAsync(ConnectionSettings settings, CancellationToken ct)
    {
        DatabaseEvents.OnLog(LogLevel.Error, "Attempted to open Cassandra connection, but it is not yet implemented.");
        throw new NotImplementedException("Cassandra support coming soon (Protocol implementation in progress).");
    }

    public override Task ExecuteNonQueryAsync(string sql, object?[] parameters, CancellationToken ct) => throw new NotImplementedException();
    public override Task<IDataReader> ExecuteReaderAsync(string sql, object?[] parameters, CancellationToken ct) => throw new NotImplementedException();
    public override void Dispose() { }
    public override ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

internal class MongoConnection : DatabaseConnection
{
    public MongoConnection() : base(4) { }

    public static Task<IDatabaseConnection> OpenAsync(ConnectionSettings settings, CancellationToken ct)
    {
        DatabaseEvents.OnLog(LogLevel.Error, "Attempted to open MongoDB connection, but it is not yet implemented.");
        throw new NotImplementedException("MongoDB support coming soon (Protocol implementation in progress).");
    }

    public override Task ExecuteNonQueryAsync(string sql, object?[] parameters, CancellationToken ct) => throw new NotImplementedException();
    public override Task<IDataReader> ExecuteReaderAsync(string sql, object?[] parameters, CancellationToken ct) => throw new NotImplementedException();
    public override void Dispose() { }
    public override ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

internal class CouchConnection : DatabaseConnection
{
    public CouchConnection() : base(5) { }

    public static Task<IDatabaseConnection> OpenAsync(ConnectionSettings settings, CancellationToken ct)
    {
        DatabaseEvents.OnLog(LogLevel.Error, "Attempted to open CouchDB connection, but it is not yet implemented.");
        throw new NotImplementedException("CouchDB support coming soon (Protocol implementation in progress).");
    }

    public override Task ExecuteNonQueryAsync(string sql, object?[] parameters, CancellationToken ct) => throw new NotImplementedException();
    public override Task<IDataReader> ExecuteReaderAsync(string sql, object?[] parameters, CancellationToken ct) => throw new NotImplementedException();
    public override void Dispose() { }
    public override ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

internal class SqlServerCloudConnection : DatabaseConnection
{
    public SqlServerCloudConnection() : base(6) { }

    public static Task<IDatabaseConnection> OpenAsync(ConnectionSettings settings, CancellationToken ct)
    {
        DatabaseEvents.OnLog(LogLevel.Error, "Attempted to open Azure SQL connection, but it is not yet implemented.");
        throw new NotImplementedException("Azure SQL / SQL Server support coming soon.");
    }

    public override Task ExecuteNonQueryAsync(string sql, object?[] parameters, CancellationToken ct) => throw new NotImplementedException();
    public override Task<IDataReader> ExecuteReaderAsync(string sql, object?[] parameters, CancellationToken ct) => throw new NotImplementedException();
    public override void Dispose() { }
    public override ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

internal class MySqlCloudConnection : DatabaseConnection
{
    public MySqlCloudConnection() : base(7) { }

    public static Task<IDatabaseConnection> OpenAsync(ConnectionSettings settings, CancellationToken ct)
    {
        DatabaseEvents.OnLog(LogLevel.Error, "Attempted to open Amazon Aurora / MySQL connection, but it is not yet implemented.");
        throw new NotImplementedException("Amazon Aurora / MySQL support coming soon.");
    }

    public override Task ExecuteNonQueryAsync(string sql, object?[] parameters, CancellationToken ct) => throw new NotImplementedException();
    public override Task<IDataReader> ExecuteReaderAsync(string sql, object?[] parameters, CancellationToken ct) => throw new NotImplementedException();
    public override void Dispose() { }
    public override ValueTask DisposeAsync() => ValueTask.CompletedTask;
}