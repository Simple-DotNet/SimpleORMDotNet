using SimpleORMDotNet.Core;
using SimpleORMDotNet.Core.Infrastructure;
using SimpleORMDotNet.Core.Protocol;
using System.Threading;
using System.Threading.Tasks;

namespace SimpleORMDotNet.Provider.Cassandra;

/// <summary>
/// A database provider for Apache Cassandra.
/// This provider uses the raw Cassandra protocol via CassandraRawConnection.
/// </summary>
public sealed class CassandraProvider : IDatabaseProvider
{
    /// <inheritdoc />
    public bool CanHandle(DatabaseType type) => type == DatabaseType.Cassandra;

    /// <inheritdoc />
    public async Task<IDatabaseConnection> CreateConnectionAsync(
        ConnectionSettings settings,
        CancellationToken cancellationToken)
    {
        return await CassandraRawConnection.OpenAsync(settings, cancellationToken);
    }
}

/// <summary>
/// Static registration helper that automatically registers the provider when the assembly is loaded.
/// </summary>
internal static class CassandraProviderRegistration
{
    static CassandraProviderRegistration()
    {
        DatabaseProviderRegistry.Register(DatabaseType.Cassandra, new CassandraProvider());
    }

    /// <summary>
    /// Force the static constructor to run (call this method if you need explicit registration).
    /// </summary>
    public static void Register() { }
}