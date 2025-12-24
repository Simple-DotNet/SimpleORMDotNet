using SimpleORMDotNet.Core;
using SimpleORMDotNet.Core.Infrastructure;
using SimpleORMDotNet.Core.Protocol;
using System.Data.Common;
using MySqlConnector;
using System.Threading;
using System.Threading.Tasks;

namespace SimpleORMDotNet.Provider.MySql;

/// <summary>
/// A database provider for MySQL and Amazon Aurora.
/// This provider uses MySqlConnector under the hood.
/// </summary>
public sealed class MySqlProvider : IDatabaseProvider
{
    /// <inheritdoc />
    public bool CanHandle(DatabaseType type) => type == DatabaseType.MySql;

    /// <inheritdoc />
    public async Task<IDatabaseConnection> CreateConnectionAsync(
        ConnectionSettings settings,
        CancellationToken cancellationToken)
    {
        var connectionString = BuildConnectionString(settings);
        var mysqlConnection = new MySqlConnection(connectionString);
        await mysqlConnection.OpenAsync(cancellationToken);
        return new MySqlAdoNetConnection(mysqlConnection);
    }

    private static string BuildConnectionString(ConnectionSettings settings)
    {
        var builder = new MySqlConnectionStringBuilder
        {
            Server = settings.Host,
            Port = (uint)GetPort(settings),
            Database = settings.Database,
            UserID = settings.User,
            Password = settings.Password,
            // SSL Mode can be configured via settings; default to Preferred
            SslMode = MySqlSslMode.Preferred
        };
        // Additional options could be added based on settings
        return builder.ConnectionString;
    }

    private static int GetPort(ConnectionSettings settings)
    {
        return settings.Port == 0 ? DatabaseTypes.GetDefaultPort(DatabaseType.MySql) : settings.Port;
    }
}

/// <summary>
/// ADO.NET-based connection wrapper for MySQL.
/// </summary>
internal sealed class MySqlAdoNetConnection : AdoNetDatabaseConnection
{
    public MySqlAdoNetConnection(MySqlConnection connection)
        : base((int)DatabaseType.MySql, connection)
    {
    }
}

/// <summary>
/// Static registration helper that automatically registers the provider when the assembly is loaded.
/// </summary>
internal static class MySqlProviderRegistration
{
    static MySqlProviderRegistration()
    {
        DatabaseProviderRegistry.Register(DatabaseType.MySql, new MySqlProvider());
    }

    /// <summary>
    /// Force the static constructor to run (call this method if you need explicit registration).
    /// </summary>
    public static void Register() { }
}