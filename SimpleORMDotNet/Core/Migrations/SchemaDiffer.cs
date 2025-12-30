namespace SimpleORMDotNet.Core.Migrations;

/// <summary>
/// Compares entity model schema against database schema and generates differences.
/// </summary>
internal static class SchemaDiffer
{
    /// <summary>
    /// Compares model schema against database schema and returns differences.
    /// </summary>
    public static SchemaDiff Compare(ModelSchema modelSchema, DatabaseSchema databaseSchema)
    {
        var diff = new SchemaDiff();

        // Find tables to create (in model but not in database)
        foreach (var modelTable in modelSchema.Tables)
        {
            var dbTable = databaseSchema.Tables.FirstOrDefault(t =>
                t.Name.Equals(modelTable.Name, StringComparison.OrdinalIgnoreCase));

            if (dbTable == null)
            {
                diff.TablesToCreate.Add(modelTable);
            }
            else
            {
                // Table exists - check columns
                CompareColumns(modelTable, dbTable, diff);
                CompareIndexes(modelTable, dbTable, diff);
            }
        }

        // Find tables to drop (in database but not in model)
        foreach (var dbTable in databaseSchema.Tables)
        {
            var modelTable = modelSchema.Tables.FirstOrDefault(t =>
                t.Name.Equals(dbTable.Name, StringComparison.OrdinalIgnoreCase));

            if (modelTable == null)
            {
                diff.TablesToDrop.Add(dbTable.Name);
            }
        }

        return diff;
    }

    private static void CompareColumns(ModelTableSchema modelTable, TableSchema dbTable, SchemaDiff diff)
    {
        // Find columns to add
        foreach (var modelCol in modelTable.Columns)
        {
            var dbCol = dbTable.Columns.FirstOrDefault(c =>
                c.Name.Equals(modelCol.Name, StringComparison.OrdinalIgnoreCase));

            if (dbCol == null)
            {
                diff.ColumnsToAdd.Add(new ColumnToAdd
                {
                    TableName = modelTable.Name,
                    Column = modelCol
                });
            }
            else
            {
                // Column exists - check if type changed
                if (!TypesMatch(modelCol.DataType, dbCol.DataType))
                {
                    diff.ColumnsToAlter.Add(new ColumnToAlter
                    {
                        TableName = modelTable.Name,
                        ColumnName = modelCol.Name,
                        OldType = dbCol.DataType,
                        NewType = modelCol.DataType,
                        IsNullable = modelCol.IsNullable
                    });
                }
            }
        }

        // Find columns to drop
        foreach (var dbCol in dbTable.Columns)
        {
            var modelCol = modelTable.Columns.FirstOrDefault(c =>
                c.Name.Equals(dbCol.Name, StringComparison.OrdinalIgnoreCase));

            if (modelCol == null && !dbCol.IsPrimaryKey) // Don't suggest dropping PK
            {
                diff.ColumnsToDrop.Add(new ColumnToDrop
                {
                    TableName = modelTable.Name,
                    ColumnName = dbCol.Name
                });
            }
        }
    }

    private static void CompareIndexes(ModelTableSchema modelTable, TableSchema dbTable, SchemaDiff diff)
    {
        // Find indexes to create
        foreach (var modelIdx in modelTable.Indexes)
        {
            var dbIdx = dbTable.Indexes.FirstOrDefault(i =>
                i.Name.Equals(modelIdx.Name, StringComparison.OrdinalIgnoreCase));

            if (dbIdx == null)
            {
                diff.IndexesToCreate.Add(new IndexToCreate
                {
                    TableName = modelTable.Name,
                    Index = modelIdx
                });
            }
        }
    }

    private static bool TypesMatch(string modelType, string dbType)
    {
        // Normalize types for comparison
        var normalizedModel = NormalizeType(modelType);
        var normalizedDb = NormalizeType(dbType);

        return normalizedModel.Equals(normalizedDb, StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizeType(string type)
    {
        // Remove size specifications and normalize common aliases
        return type.ToUpperInvariant()
            .Replace("VARCHAR", "TEXT")
            .Replace("NVARCHAR", "TEXT")
            .Replace("CHARACTER VARYING", "TEXT")
            .Replace("INT4", "INTEGER")
            .Replace("INT8", "BIGINT")
            .Replace("FLOAT8", "DOUBLE")
            .Replace("BOOL", "BOOLEAN")
            .Split('(')[0] // Remove size like VARCHAR(255)
            .Trim();
    }
}

/// <summary>
/// Represents differences between model and database schema.
/// </summary>
internal sealed class SchemaDiff
{
    public List<ModelTableSchema> TablesToCreate { get; } = new();
    public List<string> TablesToDrop { get; } = new();
    public List<ColumnToAdd> ColumnsToAdd { get; } = new();
    public List<ColumnToDrop> ColumnsToDrop { get; } = new();
    public List<ColumnToAlter> ColumnsToAlter { get; } = new();
    public List<IndexToCreate> IndexesToCreate { get; } = new();

    public bool HasChanges =>
        TablesToCreate.Count > 0 ||
        TablesToDrop.Count > 0 ||
        ColumnsToAdd.Count > 0 ||
        ColumnsToDrop.Count > 0 ||
        ColumnsToAlter.Count > 0 ||
        IndexesToCreate.Count > 0;
}

internal sealed class ColumnToAdd
{
    public string TableName { get; set; } = string.Empty;
    public ModelColumnSchema Column { get; set; } = null!;
}

internal sealed class ColumnToDrop
{
    public string TableName { get; set; } = string.Empty;
    public string ColumnName { get; set; } = string.Empty;
}

internal sealed class ColumnToAlter
{
    public string TableName { get; set; } = string.Empty;
    public string ColumnName { get; set; } = string.Empty;
    public string OldType { get; set; } = string.Empty;
    public string NewType { get; set; } = string.Empty;
    public bool IsNullable { get; set; }
}

internal sealed class IndexToCreate
{
    public string TableName { get; set; } = string.Empty;
    public ModelIndexSchema Index { get; set; } = null!;
}

/// <summary>
/// Model schema derived from entity classes.
/// </summary>
internal sealed class ModelSchema
{
    public List<ModelTableSchema> Tables { get; } = new();
}

/// <summary>
/// Model table derived from entity class.
/// </summary>
internal sealed class ModelTableSchema
{
    public string Name { get; set; } = string.Empty;
    public List<ModelColumnSchema> Columns { get; } = new();
    public List<ModelIndexSchema> Indexes { get; } = new();
}

/// <summary>
/// Model column derived from entity property.
/// </summary>
internal sealed class ModelColumnSchema
{
    public string Name { get; set; } = string.Empty;
    public string DataType { get; set; } = string.Empty;
    public bool IsNullable { get; set; }
    public bool IsPrimaryKey { get; set; }
    public bool IsUnique { get; set; }
    public string? DefaultValue { get; set; }
    public int? MaxLength { get; set; }
}

/// <summary>
/// Model index derived from entity attributes.
/// </summary>
internal sealed class ModelIndexSchema
{
    public string Name { get; set; } = string.Empty;
    public List<string> Columns { get; set; } = new();
    public bool IsUnique { get; set; }
}
