using SimpleORMDotNet.Core.Infrastructure;
using System.Threading;
using System.Threading.Tasks;

namespace SimpleORMDotNet.Core.Protocol;

// Cassandra Raw Protocol Connection (wraps RawDatabaseConnection)
public sealed class CassandraRawConnection : DatabaseConnection
{
    private readonly RawDatabaseConnection _raw;

    private CassandraRawConnection(RawDatabaseConnection raw) : base(3)
    {
        _raw = raw;
    }

    public static async Task<IDatabaseConnection> OpenAsync(ConnectionSettings settings, CancellationToken ct)
    {
        var raw = await RawDatabaseConnection.OpenAsync(settings, 3, ct);
        // TODO: Cassandra handshake
        return new CassandraRawConnection(raw);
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