using System.Collections.Generic;

namespace SimpleORMDotNet.Core.Migrations;

/// <summary>
/// Represents the differences between a database model and the actual database schema.
/// </summary>
public sealed class SchemaDiff
{
    /// <summary>
    /// Gets the list of tables that exist in the model but not in the database.
    /// </summary>
    public List<string> AddedTables { get; } = new();

    /// <summary>
    /// Gets the list of tables that exist in the database but not in the model.
    /// </summary>
    public List<string> RemovedTables { get; } = new();

    /// <summary>
    /// Gets the list of columns that have been added to existing tables.
    /// </summary>
    public List<ColumnDiff> AddedColumns { get; } = new();

    /// <summary>
    /// Gets the list of columns that have been removed from existing tables.
    /// </summary>
    public List<ColumnDiff> RemovedColumns { get; } = new();

    /// <summary>
    /// Gets the list of columns whose data type or nullability has changed.
    /// </summary>
    public List<ColumnDiff> ModifiedColumns { get; } = new();

    /// <summary>
    /// Gets the list of indexes that have been added.
    /// </summary>
    public List<IndexDiff> AddedIndexes { get; } = new();

    /// <summary>
    /// Gets the list of indexes that have been removed.
    /// </summary>
    public List<IndexDiff> RemovedIndexes { get; } = new();

    /// <summary>
    /// Gets the list of foreign keys that have been added.
    /// </summary>
    public List<ForeignKeyDiff> AddedForeignKeys { get; } = new();

    /// <summary>
    /// Gets the list of foreign keys that have been removed.
    /// </summary>
    public List<ForeignKeyDiff> RemovedForeignKeys { get; } = new();

    /// <summary>
    /// Indicates whether there are any differences.
    /// </summary>
    public bool HasChanges =>
        AddedTables.Count > 0 ||
        RemovedTables.Count > 0 ||
        AddedColumns.Count > 0 ||
        RemovedColumns.Count > 0 ||
        ModifiedColumns.Count > 0 ||
        AddedIndexes.Count > 0 ||
        RemovedIndexes.Count > 0 ||
        AddedForeignKeys.Count > 0 ||
        RemovedForeignKeys.Count > 0;
}

/// <summary>
/// Represents a column difference.
/// </summary>
public sealed class ColumnDiff
{
    /// <summary>
    /// Gets the name of the table.
    /// </summary>
    public string Table { get; init; } = string.Empty;

    /// <summary>
    /// Gets the name of the column.
    /// </summary>
    public string Column { get; init; } = string.Empty;

    /// <summary>
    /// Gets the new data type (if applicable).
    /// </summary>
    public string? NewDataType { get; init; }

    /// <summary>
    /// Gets whether the column is now nullable.
    /// </summary>
    public bool? IsNullable { get; init; }
}

/// <summary>
/// Represents an index difference.
/// </summary>
public sealed class IndexDiff
{
    /// <summary>
    /// Gets the name of the table.
    /// </summary>
    public string Table { get; init; } = string.Empty;

    /// <summary>
    /// Gets the name of the index.
    /// </summary>
    public string Index { get; init; } = string.Empty;

    /// <summary>
    /// Gets the columns that make up the index.
    /// </summary>
    public List<string> Columns { get; init; } = new();
}

/// <summary>
/// Represents a foreign key difference.
/// </summary>
public sealed class ForeignKeyDiff
{
    /// <summary>
    /// Gets the name of the foreign key constraint.
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// Gets the source table.
    /// </summary>
    public string FromTable { get; init; } = string.Empty;

    /// <summary>
    /// Gets the source columns.
    /// </summary>
    public List<string> FromColumns { get; init; } = new();

    /// <summary>
    /// Gets the target table.
    /// </summary>
    public string ToTable { get; init; } = string.Empty;

    /// <summary>
    /// Gets the target columns.
    /// </summary>
    public List<string> ToColumns { get; init; } = new();
}