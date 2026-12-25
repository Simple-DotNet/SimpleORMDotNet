namespace SimpleORMDotNet.Core.Infrastructure;

public interface IDatabaseConnection : IAsyncDisposable, IDisposable
{
    bool IsConnected { get; }
    string DatabaseName { get; }
    string ServerVersion { get; }
    Task<int> ExecuteNonQueryAsync(string sql, object?[] parameters, CancellationToken ct);
    Task<IDataReader> ExecuteReaderAsync(string sql, object?[] parameters, CancellationToken ct);
    Task BeginTransactionAsync(CancellationToken ct);
    Task CommitAsync(CancellationToken ct);
    Task RollbackAsync(CancellationToken ct);
}

// Minimal DataReader interface to avoid external dependencies while remaining familiar
public interface IDataReader : IAsyncDisposable, IDisposable
{
    Task<bool> ReadAsync(CancellationToken ct);
    T GetValue<T>(int ordinal);
    int FieldCount { get; }
    string GetName(int ordinal);
}
