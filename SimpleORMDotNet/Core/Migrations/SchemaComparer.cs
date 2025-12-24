using System.Threading;
using System.Threading.Tasks;

namespace SimpleORMDotNet.Core.Migrations;

/// <summary>
/// Compares the current database model with the actual database schema and produces a diff.
/// </summary>
public sealed class SchemaComparer
{
    /// <summary>
    /// Compares the model defined in the <paramref name="modelBuilder"/> with the live database
    /// and returns a <see cref="SchemaDiff"/> describing the differences.
    /// </summary>
    /// <param name="modelBuilder">The configured model builder.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that resolves to the schema diff.</returns>
    /// <remarks>
    /// This is a placeholder implementation that always returns an empty diff.
    /// A real implementation would query the database's information schema and compare
    /// tables, columns, indexes, and foreign keys.
    /// </remarks>
    public Task<SchemaDiff> CompareAsync(ModelBuilder modelBuilder, CancellationToken ct = default)
    {
        // Placeholder: no differences detected.
        var diff = new SchemaDiff();
        return Task.FromResult(diff);
    }
}