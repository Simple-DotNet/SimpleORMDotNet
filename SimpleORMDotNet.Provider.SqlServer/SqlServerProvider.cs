using SimpleORMDotNet.Core;
using SimpleORMDotNet.Core.Infrastructure;
using SimpleORMDotNet.Core.Protocol;
using System.Data.Common;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;

namespace SimpleORMDotNet.Provider.SqlServer;

/// <summary>
/// A database provider for Microsoft SQL Server and Azure SQL Database.
/// This provider uses System.Data.SqlClient under the hood.
/// </summary>
public sealed class SqlServerProvider : IDatabaseProvider
{
    /// <inheritdoc />
    public bool CanHandle(DatabaseType type) => type == DatabaseType.SqlServer;

    /// <inheritdoc />
    public async Task<IDatabaseConnection> CreateConnectionAsync(
        ConnectionSettings settings,
        CancellationToken cancellationToken)
    {
        var connectionString = BuildConnectionString(settings);
        var sqlConnection = new SqlConnection(connectionString);
        await sqlConnection.OpenAsync(cancellationToken);
        return new SqlServerAdoNetConnection(sqlConnection);
    }

    private static string BuildConnectionString(ConnectionSettings settings)
    {
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = GetDataSource(settings),
            InitialCatalog = settings.Database,
            UserID = settings.User,
            Password = settings.Password,
            IntegratedSecurity = string.IsNullOrEmpty(settings.User) && string.IsNullOrEmpty(settings.Password)
        };
        // Additional options could be added based on settings
        return builder.ConnectionString;
    }

    private static string GetDataSource(ConnectionSettings settings)
    {
        int port = GetPort(settings);
        if (port == 1433)
            return settings.Host;
        return $"{settings.Host},{port}";
    }

    private static int GetPort(ConnectionSettings settings)
    {
        return settings.Port == 0 ? DatabaseTypes.GetDefaultPort(DatabaseType.SqlServer) : settings.Port;
    }
}

/// <summary>
/// ADO.NET-based connection wrapper for SQL Server.
/// </summary>
internal sealed class SqlServerAdoNetConnection : AdoNetDatabaseConnection
{
    public SqlServerAdoNetConnection(SqlConnection connection)
        : base((int)DatabaseType.SqlServer, connection)
    {
    }
}

/// <summary>
/// Static registration helper that automatically registers the provider when the assembly is loaded.
/// </summary>
internal static class SqlServerProviderRegistration
{
    static SqlServerProviderRegistration()
    {
        DatabaseProviderRegistry.Register(DatabaseType.SqlServer, new SqlServerProvider());
    }

    /// <summary>
    /// Force the static constructor to run (call this method if you need explicit registration).
    /// </summary>
    public static void Register() { }
}