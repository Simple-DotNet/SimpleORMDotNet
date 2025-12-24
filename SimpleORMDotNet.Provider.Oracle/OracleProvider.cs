using SimpleORMDotNet.Core;
using SimpleORMDotNet.Core.Infrastructure;
using SimpleORMDotNet.Core.Protocol;
using System.Data.Common;
using Oracle.ManagedDataAccess.Client;
using System.Threading;
using System.Threading.Tasks;

namespace SimpleORMDotNet.Provider.Oracle;

/// <summary>
/// A database provider for Oracle Database.
/// This provider uses Oracle.ManagedDataAccess under the hood.
/// </summary>
public sealed class OracleProvider : IDatabaseProvider
{
    /// <inheritdoc />
    public bool CanHandle(DatabaseType type) => type == DatabaseType.Oracle;

    /// <inheritdoc />
    public async Task<IDatabaseConnection> CreateConnectionAsync(
        ConnectionSettings settings,
        CancellationToken cancellationToken)
    {
        var connectionString = BuildConnectionString(settings);
        var oracleConnection = new OracleConnection(connectionString);
        await oracleConnection.OpenAsync(cancellationToken);
        return new OracleAdoNetConnection(oracleConnection);
    }

    private static string BuildConnectionString(ConnectionSettings settings)
    {
        var builder = new OracleConnectionStringBuilder
        {
            DataSource = $"{settings.Host}:{GetPort(settings)}/{settings.Database}",
            UserID = settings.User,
            Password = settings.Password
        };
        // Additional options could be added based on settings
        return builder.ConnectionString;
    }

    private static int GetPort(ConnectionSettings settings)
    {
        return settings.Port == 0 ? DatabaseTypes.GetDefaultPort(DatabaseType.Oracle) : settings.Port;
    }
}

/// <summary>
/// ADO.NET-based connection wrapper for Oracle.
/// </summary>
internal sealed class OracleAdoNetConnection : AdoNetDatabaseConnection
{
    public OracleAdoNetConnection(OracleConnection connection)
        : base((int)DatabaseType.Oracle, connection)
    {
    }
}

/// <summary>
/// Static registration helper that automatically registers the provider when the assembly is loaded.
/// </summary>
internal static class OracleProviderRegistration
{
    static OracleProviderRegistration()
    {
        DatabaseProviderRegistry.Register(DatabaseType.Oracle, new OracleProvider());
    }

    /// <summary>
    /// Force the static constructor to run (call this method if you need explicit registration).
    /// </summary>
    public static void Register() { }
}