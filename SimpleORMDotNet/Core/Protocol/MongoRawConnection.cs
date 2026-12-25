using SimpleORMDotNet.Core.Infrastructure;
using System.Threading;
using System.Threading.Tasks;

namespace SimpleORMDotNet.Core.Protocol;

// MongoDB Raw BSON Protocol Connection (wraps RawDatabaseConnection)
internal sealed class MongoRawConnection : DatabaseConnection
{
    private readonly RawDatabaseConnection _raw;

    private MongoRawConnection(RawDatabaseConnection raw) : base(4)
    {
        _raw = raw;
    }

    public static async Task<IDatabaseConnection> OpenAsync(ConnectionSettings settings, CancellationToken ct)
    {
        var raw = await RawDatabaseConnection.OpenAsync(settings, 4, ct);
        // TODO: MongoDB handshake (BSON protocol)
        // Implement OP_MSG, OP_QUERY, OP_REPLY etc.
        return new MongoRawConnection(raw);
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