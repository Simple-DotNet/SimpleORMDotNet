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
