using SimpleORMDotNet.Core.Migrations;
using SimpleORMDotNet.Core.Protocol;
using System.Reflection;
using System.Collections.Generic;
using System.Linq;

namespace SimpleORMDotNet.Core;

/// <summary>
/// Provides a simple API for database migration and maintenance operations.
/// </summary>
public sealed class DatabaseFacade
{
    private readonly StaticDbContext _context;
    private readonly MigrationHistoryService _historyService;
    private readonly MigrationScanner _scanner;
    private readonly string _migrationsFilePath;

    /// <summary>
    /// Initializes a new instance of the <see cref="DatabaseFacade"/> class.
    /// </summary>
    /// <param name="context">The DbContext that owns this facade.</param>
    public DatabaseFacade(StaticDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _migrationsFilePath = Path.Combine(
            AppContext.BaseDirectory,
            "migrations.json");
        _historyService = new MigrationHistoryService(_migrationsFilePath);
        _scanner = new MigrationScanner();
    }

    /// <summary>
    /// Applies any pending migrations to the database.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    public async Task MigrateAsync(CancellationToken ct = default)
    {
        var migrations = await _scanner.DiscoverMigrationsAsync(ct);
        var appliedIds = await _historyService.GetAppliedMigrationIdsAsync(ct);
        var pending = migrations.Where(m => !appliedIds.Contains(m.Id))
                                .OrderBy(m => m.Id)
                                .ToList();

        if (pending.Count == 0)
        {
            // No pending migrations
            return;
        }

        foreach (var migration in pending)
        {
            await migration.UpAsync(ct);
            await _historyService.AddMigrationAsync(migration, appliedBy: null, checksum: null, ct);
        }

        // Seed data after applying migrations
        await SeedDataAsync(ct);
    }

    /// <summary>
    /// Seeds the database with data configured via <see cref="EntityTypeBuilder{TEntity}.HasData"/>.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    public async Task SeedDataAsync(CancellationToken ct = default)
    {
        var seedData = _context.ModelBuilder.GetSeedData();
        if (seedData.Count == 0)
            return;

        // Use reflection to find the StaticSet<T> property for each entity type
        var contextType = _context.GetType();
        foreach (var kvp in seedData)
        {
            var entityType = kvp.Key;
            var dataList = kvp.Value;

            // Find a property of type StaticSet<T> where T matches entityType
            var setProperty = contextType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(p =>
                {
                    if (!p.PropertyType.IsGenericType)
                        return false;
                    var genericType = p.PropertyType.GetGenericTypeDefinition();
                    if (genericType != typeof(StaticSet<>))
                        return false;
                    var setEntityType = p.PropertyType.GetGenericArguments()[0];
                    return setEntityType == entityType;
                });

            if (setProperty == null)
                throw new InvalidOperationException($"No StaticSet<{entityType.Name}> property found on DbContext. Ensure the entity set is defined.");

            var set = setProperty.GetValue(_context);
            if (set == null)
                throw new InvalidOperationException($"StaticSet<{entityType.Name}> property returned null.");

            // Get the Add method via reflection
            var addMethod = set.GetType().GetMethod("Add", BindingFlags.Public | BindingFlags.Instance, new[] { entityType });
            if (addMethod == null)
                throw new InvalidOperationException($"Add method not found on StaticSet<{entityType.Name}>.");

            // Use dynamic to call FindAsync for idempotency check
            dynamic dynamicSet = set;
            foreach (var entity in dataList)
            {
                bool shouldAdd = true;
                var idProp = entity.GetType().GetProperty("Id");
                if (idProp != null)
                {
                    var idValue = idProp.GetValue(entity);
                    if (idValue != null)
                    {
                        try
                        {
                            // Call FindAsync dynamically
                            var existing = await dynamicSet.FindAsync(idValue, ct);
                            if (existing != null)
                                shouldAdd = false;
                        }
                        catch (Exception ex) when (ex is MissingMethodException || ex is Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
                        {
                            // FindAsync not available, fallback to adding
                        }
                    }
                }
                if (shouldAdd)
                    addMethod.Invoke(set, new[] { entity });
            }
        }

        await _context.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Ensures that the database exists. If it does not exist, it will be created
    /// using the current model.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    public async Task EnsureCreatedAsync(CancellationToken ct = default)
    {
        // For now, we simply call MigrateAsync which will apply any pending migrations,
        // including the initial creation if a migration exists.
        // In the future, we could generate a creation script directly from the model.
        await MigrateAsync(ct);
    }

    /// <summary>
    /// Ensures that the database is deleted. This is primarily useful for testing.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    public async Task EnsureDeletedAsync(CancellationToken ct = default)
    {
        // This is a destructive operation; we need to drop the database.
        // Implementation depends on the database type.
        // For now, we'll throw NotSupportedException.
        throw new NotSupportedException("EnsureDeletedAsync is not yet implemented.");
    }

    /// <summary>
    /// Generates a SQL script that would apply the pending migrations.
    /// </summary>
    /// <param name="migrationName">Optional name for the generated script.</param>
    /// <returns>The SQL script as a string.</returns>
    public Task<string> GenerateMigrationScriptAsync(string? migrationName = null)
    {
        // Placeholder - in a real implementation we would generate SQL diff.
        throw new NotSupportedException("GenerateMigrationScriptAsync is not yet implemented.");
    }

    /// <summary>
    /// Rolls back the database to a previous migration.
    /// </summary>
    /// <param name="targetMigration">The ID of the migration to roll back to.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task RollbackAsync(string targetMigration, CancellationToken ct = default)
    {
        var appliedIds = await _historyService.GetAppliedMigrationIdsAsync(ct);
        var migrations = await _scanner.DiscoverMigrationsAsync(ct);
        var migrationMap = migrations.ToDictionary(m => m.Id);

        // Determine which migrations need to be rolled back (those applied after the target)
        var rollbackList = appliedIds
            .Where(id => StringComparer.OrdinalIgnoreCase.Compare(id, targetMigration) > 0)
            .OrderByDescending(id => id) // Roll back in reverse order
            .ToList();

        foreach (var migrationId in rollbackList)
        {
            if (migrationMap.TryGetValue(migrationId, out var migration))
            {
                await migration.DownAsync(ct);
                await _historyService.RemoveMigrationAsync(migrationId, ct);
            }
        }
    }
}