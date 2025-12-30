using SimpleORMDotNet.Core.Migrations;
using SimpleORMDotNet.Core.Infrastructure;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SimpleORMDotNet.Core;

public sealed class DatabaseFacade
{
    private readonly StaticDbContext _context;

    internal DatabaseFacade(StaticDbContext context)
    {
        _context = context;
    }

    public async Task ExecuteSqlAsync(string sql, CancellationToken ct = default)
    {
        var connection = await ((StaticDbContextInternal)_context).RentConnectionAsync(ct);
        try
        {
            await connection.ExecuteNonQueryAsync(sql, Array.Empty<object>(), ct);
        }
        finally
        {
            ((StaticDbContextInternal)_context).ReturnConnection(connection);
        }
    }

    /// <summary>
    /// Executes a raw SQL command (non-query) with optional parameters.
    /// Use this for INSERT, UPDATE, DELETE, or DDL statements.
    /// For queries that return data, use FromSqlRawAsync on the StaticSet instead.
    /// </summary>
    /// <param name="sql">The SQL command to execute</param>
    /// <param name="parameters">Optional parameters for the SQL command</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>Task representing the async operation</returns>
    public async Task ExecuteSqlRawAsync(string sql, object?[] parameters, CancellationToken ct = default)
    {
        var connection = await ((StaticDbContextInternal)_context).RentConnectionAsync(ct);
        try
        {
            await connection.ExecuteNonQueryAsync(sql, parameters ?? Array.Empty<object>(), ct);
        }
        finally
        {
            ((StaticDbContextInternal)_context).ReturnConnection(connection);
        }
    }

    /// <summary>
    /// Executes a raw SQL command (non-query) with interpolated string parameters.
    /// Use this for INSERT, UPDATE, DELETE, or DDL statements.
    /// For queries that return data, use FromSqlInterpolatedAsync on the StaticSet instead.
    /// </summary>
    /// <param name="sql">The interpolated SQL command to execute</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>Task representing the async operation</returns>
    /// <example>
    /// await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM Users WHERE Age > {minAge}");
    /// </example>
    public async Task ExecuteSqlInterpolatedAsync(FormattableString sql, CancellationToken ct = default)
    {
        await ExecuteSqlRawAsync(sql.Format, sql.GetArguments(), ct);
    }

    public async Task MigrateAsync(CancellationToken ct = default)
    {
        if (_context is not IMigrationProvider provider)
            throw new InvalidOperationException("Context does not implement IMigrationProvider. Migrations require source generation.");

        var migrations = provider.GetAllMigrations();
        var historyService = new MigrationHistoryService("migrations.json");
        var history = await historyService.LoadAsync(ct);

        foreach (var migration in migrations)
        {
            if (!history.AppliedMigrations.Any(e => e.Id == migration.Id))
            {
                await provider.ApplyMigrationAsync(migration, ct);
                history.AppliedMigrations.Add(new AppliedMigration
                {
                    Id = migration.Id,
                    Description = migration.Id,
                    AppliedAt = DateTimeOffset.UtcNow
                });
                history.LastApplied = migration.Id;
            }
        }

        await historyService.SaveAsync(history, ct);
    }
}
