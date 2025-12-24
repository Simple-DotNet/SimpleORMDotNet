namespace SimpleORMDotNet.Core.Infrastructure;

/// <summary>
/// Provides suggested solutions for common database error codes.
/// </summary>
public static class ErrorCodeSuggestions
{
    private static readonly Dictionary<DatabaseErrorCode, string> Suggestions = new()
    {
        [DatabaseErrorCode.ConnectionFailed] = "Check connection string, network connectivity, and that the database server is running.",
        [DatabaseErrorCode.ConnectionPoolExhausted] = "Increase the maximum pool size in the connection string or reduce connection lifetime.",
        [DatabaseErrorCode.QuerySyntaxError] = "Review the generated SQL for syntax errors. If using raw SQL, verify the statement.",
        [DatabaseErrorCode.DuplicateKey] = "The inserted data violates a unique constraint. Ensure the primary key or unique column values are not duplicated.",
        [DatabaseErrorCode.ForeignKeyViolation] = "Referenced foreign key does not exist. Ensure the related entity exists before inserting.",
        [DatabaseErrorCode.NotNullViolation] = "A required column was not provided. Ensure all NOT NULL columns have values.",
        [DatabaseErrorCode.DataTruncation] = "Value too long for column. Check column size and trim or validate input.",
        [DatabaseErrorCode.Deadlock] = "Transaction deadlock detected. Retry the operation with exponential backoff.",
        [DatabaseErrorCode.Timeout] = "Operation timed out. Consider increasing command timeout or optimizing the query.",
        [DatabaseErrorCode.TransactionInProgress] = "Cannot start a new transaction while one is already active. Commit or rollback the existing transaction first.",
        [DatabaseErrorCode.NoTransaction] = "No transaction is currently active. Call BeginTransactionAsync before committing or rolling back.",
        [DatabaseErrorCode.ValidationFailed] = "Entity validation failed. Check the validation attributes on the entity properties.",
        [DatabaseErrorCode.EntityNotFound] = "The requested entity does not exist. Verify the primary key.",
        [DatabaseErrorCode.ConcurrencyConflict] = "Row version mismatch. The entity was modified by another process. Refresh and retry.",
        [DatabaseErrorCode.SchemaMismatch] = "Database schema does not match the entity model. Run migrations to update the schema.",
        [DatabaseErrorCode.MigrationFailed] = "Migration failed. Check the migration script for errors and review the migration history.",
        [DatabaseErrorCode.MigrationHistoryCorrupted] = "Migration history file is corrupted. Consider resetting or manually repairing the history.",
        [DatabaseErrorCode.UnsupportedFeature] = "The database does not support the requested feature. Consider using a different database or alternative approach.",
        [DatabaseErrorCode.GenericDatabaseError] = "An unspecified database error occurred. Check the database logs for more details.",
    };

    /// <summary>
    /// Gets a human‑readable suggestion for resolving the given error code.
    /// </summary>
    /// <param name="errorCode">The error code.</param>
    /// <returns>A suggestion string, or null if no suggestion is available.</returns>
    public static string? GetSuggestion(DatabaseErrorCode errorCode)
    {
        Suggestions.TryGetValue(errorCode, out var suggestion);
        return suggestion;
    }

    /// <summary>
    /// Gets a formatted help message combining error code and suggestion.
    /// </summary>
    /// <param name="errorCode">The error code.</param>
    /// <param name="additionalContext">Optional additional context to include.</param>
    /// <returns>A formatted help message.</returns>
    public static string GetHelpMessage(DatabaseErrorCode errorCode, string? additionalContext = null)
    {
        var suggestion = GetSuggestion(errorCode);
        var message = $"Error: {errorCode}";
        if (!string.IsNullOrEmpty(additionalContext))
        {
            message += $" ({additionalContext})";
        }
        if (suggestion != null)
        {
            message += $". Suggestion: {suggestion}";
        }
        return message;
    }
}