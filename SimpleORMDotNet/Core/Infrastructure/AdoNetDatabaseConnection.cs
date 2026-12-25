using System;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using SimpleORMDotNet.Core.Protocol;

namespace SimpleORMDotNet.Core.Infrastructure;

/// <summary>
/// A base class for database connections that wrap ADO.Net DbConnection instances.
/// This provides a common implementation for provider packages that rely on existing ADO.Net providers.
/// </summary>
public abstract class AdoNetDatabaseConnection : DatabaseConnection
{
    private readonly DbConnection _connection;
    private DbTransaction? _transaction;

    /// <summary>
    /// Initializes a new instance of the <see cref="AdoNetDatabaseConnection"/> class.
    /// </summary>
    /// <param name="dbType">The database type identifier (from <see cref="DatabaseType"/>).</param>
    /// <param name="connection">The underlying ADO.Net connection. Ownership is transferred to this instance.</param>
    protected AdoNetDatabaseConnection(int dbType, DbConnection connection)
        : base(dbType)
    {
        _connection = connection ?? throw new ArgumentNullException(nameof(connection));
    }

    /// <inheritdoc />
    public override bool IsConnected => _connection.State == System.Data.ConnectionState.Open;

    /// <inheritdoc />
    public override string DatabaseName => _connection.Database;

    /// <inheritdoc />
    public override string ServerVersion => _connection.ServerVersion ?? "Unknown";

    /// <summary>
    /// Gets the underlying ADO.Net connection.
    /// </summary>
    protected DbConnection Connection => _connection;

    /// <inheritdoc />
    public override async Task<int> ExecuteNonQueryAsync(string sql, object?[] parameters, CancellationToken ct)
    {
        using var command = CreateCommand(sql, parameters);
        return await command.ExecuteNonQueryAsync(ct);
    }

    /// <inheritdoc />
    public override async Task<IDataReader> ExecuteReaderAsync(string sql, object?[] parameters, CancellationToken ct)
    {
        var command = CreateCommand(sql, parameters);
        var reader = await command.ExecuteReaderAsync(ct);
        return new AdoNetDataReader(reader, command);
    }

    /// <inheritdoc />
    public override async Task BeginTransactionAsync(CancellationToken ct)
    {
        if (_transaction != null)
            throw new InvalidOperationException("A transaction is already active.");
        _transaction = await _connection.BeginTransactionAsync(ct);
    }

    /// <inheritdoc />
    public override async Task CommitAsync(CancellationToken ct)
    {
        if (_transaction == null)
            throw new InvalidOperationException("No transaction to commit.");
        await _transaction.CommitAsync(ct);
        _transaction = null;
    }

    /// <inheritdoc />
    public override async Task RollbackAsync(CancellationToken ct)
    {
        if (_transaction == null)
            throw new InvalidOperationException("No transaction to rollback.");
        await _transaction.RollbackAsync(ct);
        _transaction = null;
    }

    /// <inheritdoc />
    public override void Dispose()
    {
        _transaction?.Dispose();
        _connection.Dispose();
    }

    /// <inheritdoc />
    public override async ValueTask DisposeAsync()
    {
        if (_transaction != null)
            await _transaction.DisposeAsync();
        await _connection.DisposeAsync();
    }

    /// <summary>
    /// Creates a <see cref="DbCommand"/> with the given SQL and parameters.
    /// </summary>
    protected virtual DbCommand CreateCommand(string sql, object?[] parameters)
    {
        var command = _connection.CreateCommand();
        command.CommandText = sql;
        command.Transaction = _transaction;
        
        for (int i = 0; i < parameters.Length; i++)
        {
            var param = command.CreateParameter();
            param.ParameterName = $"@p{i}";
            param.Value = parameters[i] ?? DBNull.Value;
            command.Parameters.Add(param);
        }
        return command;
    }

    /// <summary>
    /// Simple wrapper that adapts a DbDataReader to IDataReader.
    /// </summary>
    private sealed class AdoNetDataReader : IDataReader
    {
        private readonly DbDataReader _reader;
        private readonly DbCommand _command;

        public AdoNetDataReader(DbDataReader reader, DbCommand command)
        {
            _reader = reader;
            _command = command;
        }

        public int FieldCount => _reader.FieldCount;

        public async Task<bool> ReadAsync(CancellationToken ct) => await _reader.ReadAsync(ct);

        public T GetValue<T>(int ordinal) => (T)_reader.GetValue(ordinal);

        public string GetName(int ordinal) => _reader.GetName(ordinal);

        public void Dispose()
        {
            _reader.Dispose();
            _command.Dispose();
        }

        public async ValueTask DisposeAsync()
        {
            await _reader.DisposeAsync();
            await _command.DisposeAsync();
        }
    }
}