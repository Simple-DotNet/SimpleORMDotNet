using SimpleORMDotNet.Core.Protocol;

namespace SimpleORMDotNet.Core.Infrastructure;

/// <summary>
/// Provides clear, actionable error messages for common issues.
/// All error messages should be routed through this class for consistency.
/// </summary>
internal static class ErrorMessages
{
    /// <summary>
    /// Error message for unsupported database types.
    /// </summary>
    public static string DatabaseNotSupported(DatabaseType type) =>
        $"Database type '{type}' is not supported.\n" +
        $"Supported databases: SQLite, PostgreSQL, MySQL, SQL Server, Cassandra, MongoDB, CouchDB.\n" +
        $"Consider registering a custom provider via DatabaseProviderRegistry.Register().\n" +
        $"Visit https://docs.simpleormdotnet.com/databases for more information.";

    /// <summary>
    /// Error message for database connection failures with diagnostic guidance.
    /// </summary>
    public static string ConnectionFailed(DatabaseType type, string host, int port, Exception ex) =>
        $"Failed to connect to {type} database at {host}:{port}.\n" +
        $"Error: {ex.Message}\n" +
        $"\n" +
        $"Common causes:\n" +
        $"  • Database server is not running\n" +
        $"  • Incorrect host or port\n" +
        $"  • Firewall blocking connection\n" +
        $"  • Invalid credentials\n" +
        $"  • Database name does not exist\n" +
        $"\n" +
        $"Check your connection settings and try again.";

    /// <summary>
    /// Error message for features not yet implemented for a specific database.
    /// </summary>
    public static string FeatureNotImplementedYet(string featureName, DatabaseType dbType) =>
        $"The feature '{featureName}' is not yet implemented for {dbType}.\n" +
        $"This feature is planned for a future release.\n" +
        $"Track progress at: https://github.com/yourusername/SimpleORMDotNet/issues";

    /// <summary>
    /// Error message for features that are incompatible with Native AOT.
    /// </summary>
    public static string AotIncompatibleFeature(string featureName) =>
        $"The feature '{featureName}' is not compatible with Native AOT compilation.\n" +
        $"This feature uses runtime reflection which cannot be trimmed.\n" +
        $"Consider using an alternative approach or disable AOT for this project.";

    /// <summary>
    /// Error message for invalid connection strings.
    /// </summary>
    public static string InvalidConnectionString(string connectionString, string reason) =>
        $"Invalid connection string: {reason}\n" +
        $"Connection string: {connectionString}\n" +
        $"\n" +
        $"Examples of valid connection strings:\n" +
        $"  SQLite:     Data Source=mydb.db\n" +
        $"  PostgreSQL: Host=localhost;Database=mydb;Username=user;Password=pass\n" +
        $"  MySQL:      Server=localhost;Database=mydb;Uid=user;Pwd=pass\n" +
        $"\n" +
        $"Visit https://docs.simpleormdotnet.com/connection-strings for more examples.";

    /// <summary>
    /// Error message for transaction issues.
    /// </summary>
    public static string TransactionError(string operation, string reason) =>
        $"Transaction {operation} failed: {reason}\n" +
        $"\n" +
        $"Ensure that:\n" +
        $"  • Transaction was properly begun with BeginTransactionAsync()\n" +
        $"  • Connection is still active\n" +
        $"  • No conflicting operations are in progress";

    /// <summary>
    /// Error message for validation failures.
    /// </summary>
    public static string ValidationFailed(string entityName, string propertyName, string rule) =>
        $"Validation failed for {entityName}.{propertyName}: {rule}\n" +
        $"Please correct the data and try again.";

    /// <summary>
    /// Error message for migration failures.
    /// </summary>
    public static string MigrationFailed(string migrationName, string reason) =>
        $"Migration '{migrationName}' failed: {reason}\n" +
        $"\n" +
        $"The database may be in an inconsistent state.\n" +
        $"Consider rolling back the migration or manually fixing the database.";

    /// <summary>
    /// Error message for provider registration issues.
    /// </summary>
    public static string ProviderRegistrationFailed(DatabaseType type, string reason) =>
        $"Failed to register provider for {type}: {reason}\n" +
        $"\n" +
        $"Ensure the provider:\n" +
        $"  • Implements IDatabaseProvider correctly\n" +
        $"  • Is not null\n" +
        $"  • Is registered before creating a DbContext";
}
