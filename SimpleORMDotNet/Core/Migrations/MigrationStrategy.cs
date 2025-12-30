namespace SimpleORMDotNet.Core.Migrations;

/// <summary>
/// Defines how the database schema should be managed automatically on connection.
/// </summary>
public enum MigrationStrategy
{
    /// <summary>
    /// No automatic migration. Database must be managed manually.
    /// </summary>
    None = 0,

    /// <summary>
    /// Only create missing tables and columns. Never drop or alter existing schema.
    /// Safe for production - only adds, never removes.
    /// </summary>
    AutoCreate = 1,

    /// <summary>
    /// Automatically migrate schema: create tables, add columns, create indexes.
    /// Drops columns and tables that don't exist in entity models.
    /// WARNING: Data loss possible if entities are removed from code.
    /// </summary>
    AutoMigrate = 2,

    /// <summary>
    /// Safe migration: create tables, add columns, create indexes.
    /// Never drops columns or tables - only adds.
    /// Warns about schema mismatches but doesn't remove anything.
    /// Recommended for production.
    /// </summary>
    SafeMigrate = 3,

    /// <summary>
    /// Validates schema matches entity models but makes no changes.
    /// Throws exception if schema doesn't match.
    /// Use in production to ensure schema is correct.
    /// </summary>
    Validate = 4,

    /// <summary>
    /// Drops and recreates entire database on every connection.
    /// WARNING: ALL DATA LOST ON EVERY RUN.
    /// Only use for development/testing.
    /// </summary>
    DropAndRecreate = 5
}

/// <summary>
/// Options controlling automatic migration behavior.
/// </summary>
public sealed class MigrationOptions
{
    /// <summary>
    /// Migration strategy to use on connection.
    /// Default: None (no automatic migration).
    /// </summary>
    public MigrationStrategy Strategy { get; set; } = MigrationStrategy.None;

    /// <summary>
    /// If true, logs all schema changes to console/logger.
    /// Default: true.
    /// </summary>
    public bool LogSchemaChanges { get; set; } = true;

    /// <summary>
    /// If true, creates indexes automatically based on [Index] attributes.
    /// Default: true.
    /// </summary>
    public bool AutoCreateIndexes { get; set; } = true;

    /// <summary>
    /// If true, creates foreign key constraints based on [ForeignKey] attributes.
    /// Default: true.
    /// </summary>
    public bool AutoCreateForeignKeys { get; set; } = true;

    /// <summary>
    /// If true, allows dropping columns when using AutoMigrate strategy.
    /// Default: false (safer).
    /// </summary>
    public bool AllowColumnDrop { get; set; } = false;

    /// <summary>
    /// If true, allows dropping tables when using AutoMigrate strategy.
    /// Default: false (safer).
    /// </summary>
    public bool AllowTableDrop { get; set; } = false;

    /// <summary>
    /// If true, allows altering column types when using AutoMigrate strategy.
    /// Default: false (safer - requires manual migration for type changes).
    /// </summary>
    public bool AllowColumnTypeChange { get; set; } = false;

    /// <summary>
    /// Timeout in seconds for migration operations.
    /// Default: 300 (5 minutes).
    /// </summary>
    public int MigrationTimeoutSeconds { get; set; } = 300;

    /// <summary>
    /// If true, runs migration in a transaction (if database supports it).
    /// Default: true.
    /// </summary>
    public bool UseTransaction { get; set; } = true;
}
