using System.Threading;
using System.Threading.Tasks;

namespace SimpleORMDotNet.Core.Migrations;

/// <summary>
/// Base class for code‑first migrations.
/// </summary>
public abstract class Migration
{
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
}