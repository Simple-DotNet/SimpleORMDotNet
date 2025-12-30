using SimpleORMDotNet.Core.Infrastructure;

namespace SimpleORMDotNet.Core.Migrations;

/// <summary>
/// Scans database to introspect existing schema.
/// </summary>
internal static class SchemaScanner
{
    /// <summary>
    /// Scans database and returns current schema.
    /// </summary>
    public static async Task<DatabaseSchema> ScanAsync(IDatabaseConnection connection, DatabaseType dbType, CancellationToken ct = default)
    {
        return dbType switch
        {
            DatabaseType.Sqlite => await ScanSqliteAsync(connection, ct),
            DatabaseType.Postgres => await ScanPostgreSqlAsync(connection, ct),
            DatabaseType.MySql => await ScanMySqlAsync(connection, ct),
            DatabaseType.SqlServer => await ScanSqlServerAsync(connection, ct),
            _ => throw new NotSupportedException($"Schema scanning not supported for {dbType}")
        };
    }

    private static async Task<DatabaseSchema> ScanSqliteAsync(IDatabaseConnection connection, CancellationToken ct)
    {
        var schema = new DatabaseSchema();

        // Get all tables
        var reader = await connection.ExecuteReaderAsync(
            "SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%' AND name != '__MigrationHistory'",
            [],
            ct);

        var tableNames = new List<string>();
        while (await reader.ReadAsync(ct))
        {
            tableNames.Add(reader.GetValue<string>(0));
        }

        // Get columns for each table
        foreach (var tableName in tableNames)
        {
            var table = new TableSchema { Name = tableName };

            var colReader = await connection.ExecuteReaderAsync($"PRAGMA table_info({tableName})", [], ct);
            while (await colReader.ReadAsync(ct))
            {
                var column = new ColumnSchema
                {
                    Name = colReader.GetValue<string>(1),
                    DataType = colReader.GetValue<string>(2),
                    IsNullable = colReader.GetValue<long>(3) == 0,
                    IsPrimaryKey = colReader.GetValue<long>(5) == 1
                };
                table.Columns.Add(column);
            }

            // Get indexes
            var idxReader = await connection.ExecuteReaderAsync($"PRAGMA index_list({tableName})", [], ct);
            while (await idxReader.ReadAsync(ct))
            {
                var indexName = idxReader.GetValue<string>(1);
                var isUnique = idxReader.GetValue<long>(2) == 1;

                var idxInfoReader = await connection.ExecuteReaderAsync($"PRAGMA index_info({indexName})", [], ct);
                var columns = new List<string>();
                while (await idxInfoReader.ReadAsync(ct))
                {
                    columns.Add(idxInfoReader.GetValue<string>(2));
                }

                table.Indexes.Add(new IndexSchema
                {
                    Name = indexName,
                    Columns = columns,
                    IsUnique = isUnique
                });
            }

            schema.Tables.Add(table);
        }

        return schema;
    }

    private static async Task<DatabaseSchema> ScanPostgreSqlAsync(IDatabaseConnection connection, CancellationToken ct)
    {
        var schema = new DatabaseSchema();

        // Get all tables in public schema
        var reader = await connection.ExecuteReaderAsync(@"
            SELECT table_name
            FROM information_schema.tables
            WHERE table_schema = 'public'
            AND table_type = 'BASE TABLE'
            AND table_name != '__MigrationHistory'",
            [],
            ct);

        var tableNames = new List<string>();
        while (await reader.ReadAsync(ct))
        {
            tableNames.Add(reader.GetValue<string>(0));
        }

        // Get columns for each table
        foreach (var tableName in tableNames)
        {
            var table = new TableSchema { Name = tableName };

            var colReader = await connection.ExecuteReaderAsync(@"
                SELECT column_name, data_type, is_nullable, column_default
                FROM information_schema.columns
                WHERE table_schema = 'public' AND table_name = $1
                ORDER BY ordinal_position",
                [tableName],
                ct);

            while (await colReader.ReadAsync(ct))
            {
                table.Columns.Add(new ColumnSchema
                {
                    Name = colReader.GetValue<string>(0),
                    DataType = colReader.GetValue<string>(1),
                    IsNullable = colReader.GetValue<string>(2) == "YES",
                    IsPrimaryKey = false // Will be set below
                });
            }

            // Get primary key
            var pkReader = await connection.ExecuteReaderAsync(@"
                SELECT a.attname
                FROM pg_index i
                JOIN pg_attribute a ON a.attrelid = i.indrelid AND a.attnum = ANY(i.indkey)
                WHERE i.indrelid = $1::regclass AND i.indisprimary",
                [tableName],
                ct);

            var pkColumns = new List<string>();
            while (await pkReader.ReadAsync(ct))
            {
                pkColumns.Add(pkReader.GetValue<string>(0));
            }

            foreach (var col in table.Columns.Where(c => pkColumns.Contains(c.Name)))
            {
                col.IsPrimaryKey = true;
            }

            schema.Tables.Add(table);
        }

        return schema;
    }

    private static async Task<DatabaseSchema> ScanMySqlAsync(IDatabaseConnection connection, CancellationToken ct)
    {
        var schema = new DatabaseSchema();

        // Get database name
        var dbNameReader = await connection.ExecuteReaderAsync("SELECT DATABASE()", [], ct);
        await dbNameReader.ReadAsync(ct);
        var dbName = dbNameReader.GetValue<string>(0);

        // Get all tables
        var reader = await connection.ExecuteReaderAsync(@"
            SELECT TABLE_NAME
            FROM information_schema.TABLES
            WHERE TABLE_SCHEMA = ?
            AND TABLE_TYPE = 'BASE TABLE'
            AND TABLE_NAME != '__MigrationHistory'",
            [dbName],
            ct);

        var tableNames = new List<string>();
        while (await reader.ReadAsync(ct))
        {
            tableNames.Add(reader.GetValue<string>(0));
        }

        // Get columns for each table
        foreach (var tableName in tableNames)
        {
            var table = new TableSchema { Name = tableName };

            var colReader = await connection.ExecuteReaderAsync(@"
                SELECT COLUMN_NAME, DATA_TYPE, IS_NULLABLE, COLUMN_KEY
                FROM information_schema.COLUMNS
                WHERE TABLE_SCHEMA = ? AND TABLE_NAME = ?
                ORDER BY ORDINAL_POSITION",
                [dbName, tableName],
                ct);

            while (await colReader.ReadAsync(ct))
            {
                table.Columns.Add(new ColumnSchema
                {
                    Name = colReader.GetValue<string>(0),
                    DataType = colReader.GetValue<string>(1),
                    IsNullable = colReader.GetValue<string>(2) == "YES",
                    IsPrimaryKey = colReader.GetValue<string>(3) == "PRI"
                });
            }

            schema.Tables.Add(table);
        }

        return schema;
    }

    private static async Task<DatabaseSchema> ScanSqlServerAsync(IDatabaseConnection connection, CancellationToken ct)
    {
        var schema = new DatabaseSchema();

        // Get all tables
        var reader = await connection.ExecuteReaderAsync(@"
            SELECT TABLE_NAME
            FROM INFORMATION_SCHEMA.TABLES
            WHERE TABLE_TYPE = 'BASE TABLE'
            AND TABLE_NAME != '__MigrationHistory'",
            [],
            ct);

        var tableNames = new List<string>();
        while (await reader.ReadAsync(ct))
        {
            tableNames.Add(reader.GetValue<string>(0));
        }

        // Get columns for each table
        foreach (var tableName in tableNames)
        {
            var table = new TableSchema { Name = tableName };

            var colReader = await connection.ExecuteReaderAsync(@"
                SELECT c.COLUMN_NAME, c.DATA_TYPE, c.IS_NULLABLE,
                       CASE WHEN pk.COLUMN_NAME IS NOT NULL THEN 1 ELSE 0 END AS IS_PRIMARY_KEY
                FROM INFORMATION_SCHEMA.COLUMNS c
                LEFT JOIN INFORMATION_SCHEMA.TABLE_CONSTRAINTS tc
                    ON tc.TABLE_NAME = c.TABLE_NAME AND tc.CONSTRAINT_TYPE = 'PRIMARY KEY'
                LEFT JOIN INFORMATION_SCHEMA.KEY_COLUMN_USAGE pk
                    ON pk.TABLE_NAME = c.TABLE_NAME AND pk.COLUMN_NAME = c.COLUMN_NAME
                    AND pk.CONSTRAINT_NAME = tc.CONSTRAINT_NAME
                WHERE c.TABLE_NAME = @p0
                ORDER BY c.ORDINAL_POSITION",
                [tableName],
                ct);

            while (await colReader.ReadAsync(ct))
            {
                table.Columns.Add(new ColumnSchema
                {
                    Name = colReader.GetValue<string>(0),
                    DataType = colReader.GetValue<string>(1),
                    IsNullable = colReader.GetValue<string>(2) == "YES",
                    IsPrimaryKey = colReader.GetValue<int>(3) == 1
                });
            }

            schema.Tables.Add(table);
        }

        return schema;
    }
}

/// <summary>
/// Represents database schema.
/// </summary>
internal sealed class DatabaseSchema
{
    public List<TableSchema> Tables { get; } = new();
}

/// <summary>
/// Represents a table in the database.
/// </summary>
internal sealed class TableSchema
{
    public string Name { get; set; } = string.Empty;
    public List<ColumnSchema> Columns { get; } = new();
    public List<IndexSchema> Indexes { get; } = new();
}

/// <summary>
/// Represents a column in a table.
/// </summary>
internal sealed class ColumnSchema
{
    public string Name { get; set; } = string.Empty;
    public string DataType { get; set; } = string.Empty;
    public bool IsNullable { get; set; }
    public bool IsPrimaryKey { get; set; }
}

/// <summary>
/// Represents an index on a table.
/// </summary>
internal sealed class IndexSchema
{
    public string Name { get; set; } = string.Empty;
    public List<string> Columns { get; set; } = new();
    public bool IsUnique { get; set; }
}
