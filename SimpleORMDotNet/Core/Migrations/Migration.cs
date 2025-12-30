using System.Threading;
using System.Threading.Tasks;
using SimpleORMDotNet.Core.Infrastructure;

namespace SimpleORMDotNet.Core.Migrations;

/// <summary>
/// Base class for code‑first migrations.
/// </summary>
public abstract class Migration
{
    /// <summary>
    /// Database context for executing SQL commands. Set by migration system.
    /// </summary>
    protected IDatabaseConnection? Connection { get; set; }

    /// <summary>
    /// Helper method to execute SQL during migration.
    /// </summary>
    protected async Task ExecuteSqlAsync(string sql, CancellationToken ct = default)
    {
        if (Connection == null)
            throw new InvalidOperationException("Migration connection not initialized");
        
        await Connection.ExecuteNonQueryAsync(sql, [], ct);
    }

    /// <summary>
    /// Gets the current database type. Set by migration system.
    /// </summary>
    protected DatabaseType DatabaseType { get; set; }
    /// <summary>
    /// Unique identifier of the migration (e.g., "20250101000000_InitialCreate").
    /// </summary>
    public abstract string Id { get; }

    /// <summary>
    /// Human‑readable description of the migration.
    /// </summary>
    public abstract string Description { get; }

    /// <summary>
    /// Applies the migration to the database.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    public abstract Task UpAsync(CancellationToken ct = default);

    /// <summary>
    /// Reverts the migration.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    public abstract Task DownAsync(CancellationToken ct = default);

    /// <summary>
    /// Internal method for applying migration via IMigrationProvider.
    /// </summary>
    internal Task ApplyAsync(CancellationToken ct) => UpAsync(ct);
}