using SimpleORMDotNet.Core;

namespace SimpleORMDotNet;

/// <summary>
/// Factory for creating instances of <see cref="StaticDbContext"/>.
/// Helps enforce the pattern of using a unique DbContext per unit of work.
/// </summary>
public static class StaticDbContextFactory
{
    /// <summary>
    /// Creates a new instance of the specified DbContext type with the given options.
    /// </summary>
    /// <typeparam name="TContext">The DbContext type, which must inherit from <see cref="StaticDbContext"/>.</typeparam>
    /// <param name="options">The options to configure the DbContext.</param>
    /// <returns>A new instance of <typeparamref name="TContext"/>.</returns>
    /// <exception cref="InvalidOperationException">If the DbContext cannot be instantiated.</exception>
    public static TContext CreateDbContext<TContext>(DbContextOptions options) where TContext : StaticDbContext
    {
        if (options == null)
            throw new ArgumentNullException(nameof(options));

        try
        {
            // Use reflection to find a constructor that matches (DbContextOptions)
            var constructor = typeof(TContext).GetConstructor(new[] { typeof(DbContextOptions) });
            if (constructor == null)
                throw new InvalidOperationException($"Type {typeof(TContext).Name} does not have a public constructor that accepts a single DbContextOptions parameter.");

            return (TContext)constructor.Invoke(new object[] { options });
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to create DbContext instance of type {typeof(TContext).Name}.", ex);
        }
    }

    /// <summary>
    /// Creates a new instance of the specified DbContext type using a connection string and optional database type.
    /// </summary>
    /// <typeparam name="TContext">The DbContext type.</typeparam>
    /// <param name="connectionString">The database connection string.</param>
    /// <param name="databaseType">The database type (defaults to SQLite).</param>
    /// <returns>A new instance of <typeparamref name="TContext"/>.</returns>
    public static TContext CreateDbContext<TContext>(string connectionString, int databaseType = Core.DatabaseTypes.Sqlite) where TContext : StaticDbContext
    {
        var options = new DbContextOptions
        {
            ConnectionString = connectionString,
            DatabaseType = databaseType
        };
        return CreateDbContext<TContext>(options);
    }

    /// <summary>
    /// Creates a new instance of the specified DbContext type using individual connection parameters.
    /// </summary>
    /// <typeparam name="TContext">The DbContext type.</typeparam>
    /// <param name="host">Database host.</param>
    /// <param name="port">Database port (0 for default).</param>
    /// <param name="database">Database name.</param>
    /// <param name="user">User name.</param>
    /// <param name="password">Password.</param>
    /// <param name="databaseType">The database type.</param>
    /// <returns>A new instance of <typeparamref name="TContext"/>.</returns>
    public static TContext CreateDbContext<TContext>(
        string host,
        int port,
        string database,
        string user,
        string? password = null,
        int databaseType = Core.DatabaseTypes.Sqlite) where TContext : StaticDbContext
    {
        var options = new DbContextOptions
        {
            Host = host,
            Port = port,
            Database = database,
            User = user,
            Password = password ?? string.Empty,
            DatabaseType = databaseType
        };
        return CreateDbContext<TContext>(options);
    }
}