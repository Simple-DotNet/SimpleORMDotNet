using SimpleORMDotNet.Core.Infrastructure;

namespace SimpleORMDotNet.Core.Migrations;

/// <summary>
/// Generates SQL DDL statements from schema differences.
/// </summary>
internal static class SchemaGenerator
{
    /// <summary>
    /// Generates SQL statements to apply schema diff.
    /// </summary>
    public static List<string> GenerateMigrationSql(SchemaDiff diff, DatabaseType dbType, MigrationOptions options)
    {
        var statements = new List<string>();

        // 1. Create new tables
        foreach (var table in diff.TablesToCreate)
        {
            statements.Add(GenerateCreateTable(table, dbType));

            // Create indexes for new table
            foreach (var index in table.Indexes)
            {
                if (options.AutoCreateIndexes)
                {
                    statements.Add(GenerateCreateIndex(table.Name, index, dbType));
                }
            }
        }

        // 2. Add columns to existing tables
        foreach (var col in diff.ColumnsToAdd)
        {
            statements.Add(GenerateAddColumn(col.TableName, col.Column, dbType));
        }

        // 3. Create indexes
        if (options.AutoCreateIndexes)
        {
            foreach (var idx in diff.IndexesToCreate)
            {
                statements.Add(GenerateCreateIndex(idx.TableName, idx.Index, dbType));
            }
        }

        // 4. Alter columns (if allowed)
        if (options.AllowColumnTypeChange)
        {
            foreach (var col in diff.ColumnsToAlter)
            {
                var alterSql = GenerateAlterColumn(col, dbType);
                if (alterSql != null)
                {
                    statements.Add(alterSql);
                }
            }
        }

        // 5. Drop columns (if allowed)
        if (options.AllowColumnDrop)
        {
            foreach (var col in diff.ColumnsToDrop)
            {
                var dropSql = GenerateDropColumn(col.TableName, col.ColumnName, dbType);
                if (dropSql != null)
                {
                    statements.Add(dropSql);
                }
            }
        }

        // 6. Drop tables (if allowed)
        if (options.AllowTableDrop)
        {
            foreach (var tableName in diff.TablesToDrop)
            {
                statements.Add(GenerateDropTable(tableName, dbType));
            }
        }

        return statements;
    }

    private static string GenerateCreateTable(ModelTableSchema table, DatabaseType dbType)
    {
        var sql = new System.Text.StringBuilder();
        sql.AppendLine($"CREATE TABLE {table.Name} (");

        var columnDefs = new List<string>();

        foreach (var col in table.Columns)
        {
            var colDef = $"    {col.Name} {GetSqlType(col, dbType)}";

            if (col.IsPrimaryKey)
            {
                colDef += dbType switch
                {
                    DatabaseType.Sqlite => " PRIMARY KEY AUTOINCREMENT",
                    DatabaseType.Postgres => " PRIMARY KEY",
                    DatabaseType.MySql => " PRIMARY KEY AUTO_INCREMENT",
                    DatabaseType.SqlServer => " PRIMARY KEY IDENTITY(1,1)",
                    _ => " PRIMARY KEY"
                };
            }

            if (!col.IsNullable && !col.IsPrimaryKey)
            {
                colDef += " NOT NULL";
            }

            if (col.IsUnique && !col.IsPrimaryKey)
            {
                colDef += " UNIQUE";
            }

            if (col.DefaultValue != null)
            {
                colDef += $" DEFAULT {col.DefaultValue}";
            }

            columnDefs.Add(colDef);
        }

        sql.Append(string.Join(",\n", columnDefs));
        sql.AppendLine();
        sql.Append(");");

        return sql.ToString();
    }

    private static string GenerateAddColumn(string tableName, ModelColumnSchema column, DatabaseType dbType)
    {
        var colDef = $"{column.Name} {GetSqlType(column, dbType)}";

        if (!column.IsNullable)
        {
            colDef += " NOT NULL";
        }

        if (column.DefaultValue != null)
        {
            colDef += $" DEFAULT {column.DefaultValue}";
        }

        return $"ALTER TABLE {tableName} ADD COLUMN {colDef};";
    }

    private static string GenerateCreateIndex(string tableName, ModelIndexSchema index, DatabaseType dbType)
    {
        var uniqueKeyword = index.IsUnique ? "UNIQUE " : "";
        var columns = string.Join(", ", index.Columns);
        return $"CREATE {uniqueKeyword}INDEX {index.Name} ON {tableName}({columns});";
    }

    private static string? GenerateAlterColumn(ColumnToAlter col, DatabaseType dbType)
    {
        // SQLite doesn't support ALTER COLUMN - requires table recreation
        if (dbType == DatabaseType.Sqlite)
        {
            return null; // Skip for SQLite
        }

        return dbType switch
        {
            DatabaseType.Postgres => $"ALTER TABLE {col.TableName} ALTER COLUMN {col.ColumnName} TYPE {col.NewType};",
            DatabaseType.MySql => $"ALTER TABLE {col.TableName} MODIFY COLUMN {col.ColumnName} {col.NewType};",
            DatabaseType.SqlServer => $"ALTER TABLE {col.TableName} ALTER COLUMN {col.ColumnName} {col.NewType};",
            _ => null
        };
    }

    private static string? GenerateDropColumn(string tableName, string columnName, DatabaseType dbType)
    {
        // SQLite doesn't support DROP COLUMN (before 3.35.0) - requires table recreation
        if (dbType == DatabaseType.Sqlite)
        {
            return null; // Skip for SQLite
        }

        return $"ALTER TABLE {tableName} DROP COLUMN {columnName};";
    }

    private static string GenerateDropTable(string tableName, DatabaseType dbType)
    {
        return $"DROP TABLE IF EXISTS {tableName};";
    }

    private static string GetSqlType(ModelColumnSchema column, DatabaseType dbType)
    {
        // Map common .NET types to SQL types
        var baseType = column.DataType.ToLowerInvariant();

        return dbType switch
        {
            DatabaseType.Sqlite => MapToSqliteType(baseType, column),
            DatabaseType.Postgres => MapToPostgreSqlType(baseType, column),
            DatabaseType.MySql => MapToMySqlType(baseType, column),
            DatabaseType.SqlServer => MapToSqlServerType(baseType, column),
            _ => "TEXT"
        };
    }

    private static string MapToSqliteType(string netType, ModelColumnSchema column)
    {
        return netType switch
        {
            "int" or "int32" => "INTEGER",
            "long" or "int64" => "INTEGER",
            "short" or "int16" => "INTEGER",
            "byte" => "INTEGER",
            "bool" or "boolean" => "INTEGER",
            "float" or "single" => "REAL",
            "double" => "REAL",
            "decimal" => "REAL",
            "string" => column.MaxLength.HasValue ? $"TEXT" : "TEXT",
            "datetime" => "TEXT",
            "guid" => "TEXT",
            "byte[]" => "BLOB",
            _ => "TEXT"
        };
    }

    private static string MapToPostgreSqlType(string netType, ModelColumnSchema column)
    {
        return netType switch
        {
            "int" or "int32" => "INTEGER",
            "long" or "int64" => "BIGINT",
            "short" or "int16" => "SMALLINT",
            "byte" => "SMALLINT",
            "bool" or "boolean" => "BOOLEAN",
            "float" or "single" => "REAL",
            "double" => "DOUBLE PRECISION",
            "decimal" => "NUMERIC",
            "string" => column.MaxLength.HasValue ? $"VARCHAR({column.MaxLength})" : "TEXT",
            "datetime" => "TIMESTAMP",
            "guid" => "UUID",
            "byte[]" => "BYTEA",
            _ => "TEXT"
        };
    }

    private static string MapToMySqlType(string netType, ModelColumnSchema column)
    {
        return netType switch
        {
            "int" or "int32" => "INT",
            "long" or "int64" => "BIGINT",
            "short" or "int16" => "SMALLINT",
            "byte" => "TINYINT",
            "bool" or "boolean" => "TINYINT(1)",
            "float" or "single" => "FLOAT",
            "double" => "DOUBLE",
            "decimal" => "DECIMAL",
            "string" => column.MaxLength.HasValue ? $"VARCHAR({column.MaxLength})" : "TEXT",
            "datetime" => "DATETIME",
            "guid" => "CHAR(36)",
            "byte[]" => "BLOB",
            _ => "TEXT"
        };
    }

    private static string MapToSqlServerType(string netType, ModelColumnSchema column)
    {
        return netType switch
        {
            "int" or "int32" => "INT",
            "long" or "int64" => "BIGINT",
            "short" or "int16" => "SMALLINT",
            "byte" => "TINYINT",
            "bool" or "boolean" => "BIT",
            "float" or "single" => "REAL",
            "double" => "FLOAT",
            "decimal" => "DECIMAL(18,2)",
            "string" => column.MaxLength.HasValue ? $"NVARCHAR({column.MaxLength})" : "NVARCHAR(MAX)",
            "datetime" => "DATETIME2",
            "guid" => "UNIQUEIDENTIFIER",
            "byte[]" => "VARBINARY(MAX)",
            _ => "NVARCHAR(MAX)"
        };
    }
}
