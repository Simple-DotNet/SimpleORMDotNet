using Microsoft.Data.Sqlite;
using SimpleORMDotNet.Core;
using SimpleORMDotNet.Core.Infrastructure;
using System.Data;

namespace SimpleORMDotNet.IntegrationTests;

/// <summary>
/// Custom SQLite provider that uses Microsoft.Data.Sqlite for reliable testing.
/// </summary>
public sealed class SqliteTestProvider : IDatabaseProvider
{
    public bool CanHandle(DatabaseType type) => type == DatabaseType.Sqlite;

    public async Task<IDatabaseConnection> CreateConnectionAsync(ConnectionSettings settings, CancellationToken cancellationToken)
    {
        // Convert ConnectionSettings to connection string
        string connectionString = BuildConnectionString(settings);
        var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        return new SqliteTestConnection(connection);
    }

    private static string BuildConnectionString(ConnectionSettings settings)
    {
        // For SQLite, the "Database" field contains the file path or ":memory:"
        return $"Data Source={settings.Database}";
    }
}

/// <summary>
/// SQLite connection wrapper around Microsoft.Data.Sqlite.
/// </summary>
internal sealed class SqliteTestConnection : IDatabaseConnection
{
    private readonly SqliteConnection _connection;
    private SqliteTransaction? _transaction;

    public SqliteTestConnection(SqliteConnection connection)
    {
        _connection = connection;
    }

    public bool IsConnected => _connection.State == ConnectionState.Open;
    public string DatabaseName => _connection.Database;
    public string ServerVersion => _connection.ServerVersion;

    public async Task<int> ExecuteNonQueryAsync(string sql, object?[] parameters, CancellationToken ct)
    {
        using var command = CreateCommand(sql, parameters);
        return await command.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    public async Task<IDataReader> ExecuteReaderAsync(string sql, object?[] parameters, CancellationToken ct)
    {
        var command = CreateCommand(sql, parameters);
        var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false);
        return new SqliteTestDataReader(reader);
    }

    public async Task BeginTransactionAsync(CancellationToken ct)
    {
        _transaction = await Task.Run(() => _connection.BeginTransaction(), ct).ConfigureAwait(false);
    }

    public async Task CommitAsync(CancellationToken ct)
    {
        if (_transaction == null) throw new InvalidOperationException("No transaction active.");
        await Task.Run(() => _transaction.Commit(), ct).ConfigureAwait(false);
        _transaction = null;
    }

    public async Task RollbackAsync(CancellationToken ct)
    {
        if (_transaction == null) throw new InvalidOperationException("No transaction active.");
        await Task.Run(() => _transaction.Rollback(), ct).ConfigureAwait(false);
        _transaction = null;
    }

    private SqliteCommand CreateCommand(string sql, object?[] parameters)
    {
        var command = _connection.CreateCommand();
        command.CommandText = sql;
        // Add parameters
        for (int i = 0; i < parameters.Length; i++)
        {
            var param = parameters[i];
            var sqlParam = command.CreateParameter();
            sqlParam.ParameterName = $"@p{i}";
            sqlParam.Value = param ?? DBNull.Value;
            command.Parameters.Add(sqlParam);
        }
        if (_transaction != null)
            command.Transaction = _transaction;
        return command;
    }

    public void Dispose()
    {
        _transaction?.Dispose();
        _connection.Dispose();
    }

    public async ValueTask DisposeAsync()
    {
        if (_transaction != null)
            await _transaction.DisposeAsync().ConfigureAwait(false);
        await _connection.DisposeAsync().ConfigureAwait(false);
    }
}

/// <summary>
/// Simple wrapper around SqliteDataReader to implement IDataReader.
/// </summary>
internal sealed class SqliteTestDataReader : IDataReader
{
    private readonly SqliteDataReader _reader;

    public SqliteTestDataReader(SqliteDataReader reader)
    {
        _reader = reader;
    }

    public int FieldCount => _reader.FieldCount;

    public string GetName(int ordinal) => _reader.GetName(ordinal);

    public async Task<bool> ReadAsync(CancellationToken ct) => await _reader.ReadAsync(ct).ConfigureAwait(false);

    public T GetValue<T>(int ordinal) => _reader.GetFieldValue<T>(ordinal);

    public void Dispose() => _reader.Dispose();

    public async ValueTask DisposeAsync() => await _reader.DisposeAsync().ConfigureAwait(false);
}

/// <summary>
/// Registration helper for SQLite test provider.
/// </summary>
public static class SqliteTestProviderRegistration
{
    private static bool _registered = false;

    public static void Register()
    {
        if (_registered) return;
        DatabaseProviderRegistry.Register(DatabaseType.Sqlite, new SqliteTestProvider());
        _registered = true;
    }

    public static void Unregister()
    {
        DatabaseProviderRegistry.Unregister(DatabaseType.Sqlite);
        _registered = false;
    }
}