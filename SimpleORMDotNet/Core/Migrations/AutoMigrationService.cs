using SimpleORMDotNet.Core.Infrastructure;
using SimpleORMDotNet.Core.Events;

namespace SimpleORMDotNet.Core.Migrations;

/// <summary>
/// Automatically migrates database schema on connection based on entity models.
/// </summary>
internal static class AutoMigrationService
{
    /// <summary>
    /// Executes automatic migration based on strategy.
    /// Called on first connection to database.
    /// </summary>
    public static async Task ExecuteAsync(
        IDatabaseConnection connection,
        DatabaseType dbType,
        ModelSchema modelSchema,
        MigrationOptions options,
        CancellationToken ct = default)
    {
        if (options.Strategy == MigrationStrategy.None)
        {
            return; // No automatic migration
        }

        try
        {
            // 1. Scan existing database schema
            if (options.LogSchemaChanges)
            {
                DatabaseEvents.OnLog(LogLevel.Information, "Scanning database schema...");
            }

            var databaseSchema = await SchemaScanner.ScanAsync(connection, dbType, ct);

            // 2. Compare model vs database
            var diff = SchemaDiffer.Compare(modelSchema, databaseSchema);

            if (!diff.HasChanges)
            {
                if (options.LogSchemaChanges)
                {
                    DatabaseEvents.OnLog(LogLevel.Information, "Database schema is up to date");
                }
                return;
            }

            // 3. Handle based on strategy
            switch (options.Strategy)
            {
                case MigrationStrategy.AutoCreate:
                    await ExecuteAutoCreateAsync(connection, dbType, diff, options, ct);
                    break;

                case MigrationStrategy.AutoMigrate:
                    await ExecuteAutoMigrateAsync(connection, dbType, diff, options, ct);
                    break;

                case MigrationStrategy.SafeMigrate:
                    await ExecuteSafeMigrateAsync(connection, dbType, diff, options, ct);
                    break;

                case MigrationStrategy.Validate:
                    ValidateSchema(diff);
                    break;

                case MigrationStrategy.DropAndRecreate:
                    await ExecuteDropAndRecreateAsync(connection, dbType, modelSchema, options, ct);
                    break;
            }
        }
        catch (Exception ex)
        {
            DatabaseEvents.OnLog(LogLevel.Error, $"Automatic migration failed: {ex.Message}");
            throw new InvalidOperationException("Automatic schema migration failed. See inner exception for details.", ex);
        }
    }

    private static async Task ExecuteAutoCreateAsync(
        IDatabaseConnection connection,
        DatabaseType dbType,
        SchemaDiff diff,
        MigrationOptions options,
        CancellationToken ct)
    {
        // Only create new tables and columns, never drop anything
        var statements = new List<string>();

        // Create new tables
        foreach (var table in diff.TablesToCreate)
        {
            statements.Add(SchemaGenerator.GenerateMigrationSql(
                new SchemaDiff { TablesToCreate = { table } },
                dbType,
                options)[0]);

            if (options.LogSchemaChanges)
            {
                DatabaseEvents.OnLog(LogLevel.Information, $"Creating table: {table.Name}");
            }
        }

        // Add new columns
        foreach (var col in diff.ColumnsToAdd)
        {
            statements.Add(SchemaGenerator.GenerateMigrationSql(
                new SchemaDiff { ColumnsToAdd = { col } },
                dbType,
                options)[0]);

            if (options.LogSchemaChanges)
            {
                DatabaseEvents.OnLog(LogLevel.Information, $"Adding column: {col.TableName}.{col.Column.Name}");
            }
        }

        // Create indexes
        if (options.AutoCreateIndexes)
        {
            foreach (var idx in diff.IndexesToCreate)
            {
                statements.Add(SchemaGenerator.GenerateMigrationSql(
                    new SchemaDiff { IndexesToCreate = { idx } },
                    dbType,
                    options)[0]);

                if (options.LogSchemaChanges)
                {
                    DatabaseEvents.OnLog(LogLevel.Information, $"Creating index: {idx.Index.Name} on {idx.TableName}");
                }
            }
        }

        // Warn about columns/tables that exist in DB but not in model
        if (diff.ColumnsToDrop.Count > 0 && options.LogSchemaChanges)
        {
            foreach (var col in diff.ColumnsToDrop)
            {
                DatabaseEvents.OnLog(LogLevel.Warning,
                    $"Column {col.TableName}.{col.ColumnName} exists in database but not in model (will not drop with AutoCreate strategy)");
            }
        }

        if (diff.TablesToDrop.Count > 0 && options.LogSchemaChanges)
        {
            foreach (var table in diff.TablesToDrop)
            {
                DatabaseEvents.OnLog(LogLevel.Warning,
                    $"Table {table} exists in database but not in model (will not drop with AutoCreate strategy)");
            }
        }

        // Execute all statements
        await ExecuteStatementsAsync(connection, statements, options, ct);
    }

    private static async Task ExecuteAutoMigrateAsync(
        IDatabaseConnection connection,
        DatabaseType dbType,
        SchemaDiff diff,
        MigrationOptions options,
        CancellationToken ct)
    {
        // Full migration: create, alter, and drop
        var statements = SchemaGenerator.GenerateMigrationSql(diff, dbType, options);

        if (options.LogSchemaChanges)
        {
            DatabaseEvents.OnLog(LogLevel.Information, $"Applying {statements.Count} schema change(s)");

            foreach (var table in diff.TablesToCreate)
            {
                DatabaseEvents.OnLog(LogLevel.Information, $"Creating table: {table.Name}");
            }

            foreach (var col in diff.ColumnsToAdd)
            {
                DatabaseEvents.OnLog(LogLevel.Information, $"Adding column: {col.TableName}.{col.Column.Name}");
            }

            foreach (var col in diff.ColumnsToAlter)
            {
                DatabaseEvents.OnLog(LogLevel.Information, $"Altering column: {col.TableName}.{col.ColumnName} ({col.OldType} → {col.NewType})");
            }

            if (options.AllowColumnDrop)
            {
                foreach (var col in diff.ColumnsToDrop)
                {
                    DatabaseEvents.OnLog(LogLevel.Warning, $"Dropping column: {col.TableName}.{col.ColumnName}");
                }
            }

            if (options.AllowTableDrop)
            {
                foreach (var table in diff.TablesToDrop)
                {
                    DatabaseEvents.OnLog(LogLevel.Warning, $"Dropping table: {table}");
                }
            }
        }

        await ExecuteStatementsAsync(connection, statements, options, ct);
    }

    private static async Task ExecuteSafeMigrateAsync(
        IDatabaseConnection connection,
        DatabaseType dbType,
        SchemaDiff diff,
        MigrationOptions options,
        CancellationToken ct)
    {
        // Safe migration: only add, never drop
        var safeDiff = new SchemaDiff();
        foreach (var table in diff.TablesToCreate)
        {
            safeDiff.TablesToCreate.Add(table);
        }
        foreach (var col in diff.ColumnsToAdd)
        {
            safeDiff.ColumnsToAdd.Add(col);
        }
        foreach (var idx in diff.IndexesToCreate)
        {
            safeDiff.IndexesToCreate.Add(idx);
        }

        var statements = SchemaGenerator.GenerateMigrationSql(safeDiff, dbType, options);

        if (options.LogSchemaChanges)
        {
            DatabaseEvents.OnLog(LogLevel.Information, $"Applying {statements.Count} safe schema change(s)");

            // Warn about unsafe changes
            if (diff.ColumnsToDrop.Count > 0)
            {
                DatabaseEvents.OnLog(LogLevel.Warning,
                    $"{diff.ColumnsToDrop.Count} column(s) exist in database but not in model (not dropping with SafeMigrate strategy)");
            }

            if (diff.TablesToDrop.Count > 0)
            {
                DatabaseEvents.OnLog(LogLevel.Warning,
                    $"{diff.TablesToDrop.Count} table(s) exist in database but not in model (not dropping with SafeMigrate strategy)");
            }

            if (diff.ColumnsToAlter.Count > 0)
            {
                DatabaseEvents.OnLog(LogLevel.Warning,
                    $"{diff.ColumnsToAlter.Count} column(s) have type mismatches (not altering with SafeMigrate strategy)");
            }
        }

        await ExecuteStatementsAsync(connection, statements, options, ct);
    }

    private static void ValidateSchema(SchemaDiff diff)
    {
        if (!diff.HasChanges)
        {
            return; // Schema is valid
        }

        var errors = new List<string>();

        if (diff.TablesToCreate.Count > 0)
        {
            errors.Add($"{diff.TablesToCreate.Count} table(s) missing from database");
        }

        if (diff.TablesToDrop.Count > 0)
        {
            errors.Add($"{diff.TablesToDrop.Count} table(s) exist in database but not in model");
        }

        if (diff.ColumnsToAdd.Count > 0)
        {
            errors.Add($"{diff.ColumnsToAdd.Count} column(s) missing from database");
        }

        if (diff.ColumnsToDrop.Count > 0)
        {
            errors.Add($"{diff.ColumnsToDrop.Count} column(s) exist in database but not in model");
        }

        if (diff.ColumnsToAlter.Count > 0)
        {
            errors.Add($"{diff.ColumnsToAlter.Count} column(s) have type mismatches");
        }

        throw new InvalidOperationException(
            $"Database schema validation failed:\n- {string.Join("\n- ", errors)}\n\n" +
            "Use MigrationStrategy.SafeMigrate or MigrationStrategy.AutoMigrate to automatically fix schema.");
    }

    private static async Task ExecuteDropAndRecreateAsync(
        IDatabaseConnection connection,
        DatabaseType dbType,
        ModelSchema modelSchema,
        MigrationOptions options,
        CancellationToken ct)
    {
        if (options.LogSchemaChanges)
        {
            DatabaseEvents.OnLog(LogLevel.Warning, "Dropping and recreating entire database (ALL DATA WILL BE LOST)");
        }

        // Get all existing tables
        var existingSchema = await SchemaScanner.ScanAsync(connection, dbType, ct);

        // Drop all tables
        foreach (var table in existingSchema.Tables)
        {
            var dropSql = $"DROP TABLE IF EXISTS {table.Name};";
            await connection.ExecuteNonQueryAsync(dropSql, [], ct);

            if (options.LogSchemaChanges)
            {
                DatabaseEvents.OnLog(LogLevel.Information, $"Dropped table: {table.Name}");
            }
        }

        // Create all tables from model
        var createDiff = new SchemaDiff();
        foreach (var table in modelSchema.Tables)
        {
            createDiff.TablesToCreate.Add(table);
        }
        var statements = SchemaGenerator.GenerateMigrationSql(createDiff, dbType, options);

        await ExecuteStatementsAsync(connection, statements, options, ct);

        if (options.LogSchemaChanges)
        {
            DatabaseEvents.OnLog(LogLevel.Information, $"Created {modelSchema.Tables.Count} table(s)");
        }
    }

    private static async Task ExecuteStatementsAsync(
        IDatabaseConnection connection,
        List<string> statements,
        MigrationOptions options,
        CancellationToken ct)
    {
        if (statements.Count == 0)
        {
            return;
        }

        if (options.UseTransaction)
        {
            await connection.BeginTransactionAsync(ct);
            try
            {
                foreach (var sql in statements)
                {
                    await connection.ExecuteNonQueryAsync(sql, [], ct);
                }
                await connection.CommitAsync(ct);
            }
            catch
            {
                await connection.RollbackAsync(ct);
                throw;
            }
        }
        else
        {
            foreach (var sql in statements)
            {
                await connection.ExecuteNonQueryAsync(sql, [], ct);
            }
        }
    }
}
