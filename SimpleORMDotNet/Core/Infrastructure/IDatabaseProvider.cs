using System.Threading;
using System.Threading.Tasks;
using SimpleORMDotNet.Core;
using SimpleORMDotNet.Core.Protocol;

namespace SimpleORMDotNet.Core.Infrastructure;

/// <summary>
/// Represents a database provider that can create connections for a specific database type.
/// </summary>
public interface IDatabaseProvider
{
    /// <summary>
    /// Determines whether this provider can handle the specified database type.
    /// </summary>
    /// <param name="type">The database type.</param>
    /// <returns><c>true</c> if the provider can handle the type; otherwise, <c>false</c>.</returns>
    bool CanHandle(DatabaseType type);

    /// <summary>
    /// Creates a new database connection using the provided settings.
    /// </summary>
    /// <param name="settings">Connection settings (host, port, user, password, database).</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>A task that represents the asynchronous operation, returning an <see cref="IDatabaseConnection"/>.</returns>
    Task<IDatabaseConnection> CreateConnectionAsync(ConnectionSettings settings, CancellationToken cancellationToken);
}