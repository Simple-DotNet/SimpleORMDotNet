namespace SimpleORMDotNet.Core.Infrastructure;

/// <summary>
/// Standard error codes used throughout the SimpleORMDotNet library.
/// </summary>
public enum DatabaseErrorCode
{
    /// <summary>No error.</summary>
    None = 0,
    
    /// <summary>Could not establish a connection to the database.</summary>
    ConnectionFailed,
    
    /// <summary>Connection pool exhausted.</summary>
    ConnectionPoolExhausted,
    
    /// <summary>SQL syntax error in a generated or user‑provided query.</summary>
    QuerySyntaxError,
    
    /// <summary>Duplicate key violation (unique constraint).</summary>
    DuplicateKey,
    
    /// <summary>Foreign key constraint violation.</summary>
    ForeignKeyViolation,
    
    /// <summary>Null value violates NOT NULL constraint.</summary>
    NotNullViolation,
    
    /// <summary>Data truncated (e.g., string too long for column).</summary>
    DataTruncation,
    
    /// <summary>Deadlock detected.</summary>
    Deadlock,
    
    /// <summary>Timeout while waiting for a lock or connection.</summary>
    Timeout,
    
    /// <summary>Transaction already in progress.</summary>
    TransactionInProgress,
    
    /// <summary>No transaction in progress.</summary>
    NoTransaction,
    
    /// <summary>Entity validation failed.</summary>
    ValidationFailed,
    
    /// <summary>Entity not found.</summary>
    EntityNotFound,
    
    /// <summary>Concurrency conflict (row version mismatch).</summary>
    ConcurrencyConflict,
    
    /// <summary>Database schema mismatch (e.g., missing table).</summary>
    SchemaMismatch,
    
    /// <summary>Migration failed.</summary>
    MigrationFailed,
    
    /// <summary>Migration history corrupted.</summary>
    MigrationHistoryCorrupted,
    
    /// <summary>Unsupported database feature.</summary>
    UnsupportedFeature,
    
    /// <summary>Generic database error not covered by other codes.</summary>
    GenericDatabaseError,
}