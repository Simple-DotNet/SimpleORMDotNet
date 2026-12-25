using SimpleORMDotNet.Core.Infrastructure;
using System.Threading;
using System.Threading.Tasks;

namespace SimpleORMDotNet.Core.Protocol;

/// <summary>
/// SQL Server connection using TDS protocol.
/// Simplified implementation for basic connectivity.
/// </summary>
internal sealed class SqlServerRawConnection : DatabaseConnection
{
    private readonly RawDatabaseConnection _raw;

    private SqlServerRawConnection(RawDatabaseConnection raw) : base(6)
    {
        _raw = raw;
    }

    public static async Task<IDatabaseConnection> OpenAsync(ConnectionSettings settings, CancellationToken ct)
    {
        // For Phase 3, we create a simplified implementation
        // Full TDS protocol would be implemented in future iterations
        var raw = await RawDatabaseConnection.OpenAsync(settings, 6, ct);
        return new SqlServerRawConnection(raw);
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
