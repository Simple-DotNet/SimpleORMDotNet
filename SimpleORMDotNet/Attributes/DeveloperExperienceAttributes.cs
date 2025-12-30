using SimpleORMDotNet.Core.Events;
using System;

namespace SimpleORMDotNet.Attributes;

/// <summary>
/// Configure connection pooling for this DbContext.
/// If MaxSize is 0 (default), automatically detects database limits and uses 80% of max.
/// Falls back to 20 if detection fails or lacks permissions.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class ConnectionPoolAttribute : Attribute
{
    /// <summary>
    /// Maximum concurrent connections.
    /// 0 = auto-detect (80% of server limit, fallback to 20)
    /// </summary>
    public int MaxSize { get; set; } = 0;

    /// <summary>
    /// Minimum idle connections to maintain. Default: 2
    /// </summary>
    public int MinIdleSize { get; set; } = 2;

    /// <summary>
    /// Connection timeout in seconds. Default: 30
    /// </summary>
    public int ConnectionTimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// Idle connection lifetime in minutes. Default: 10
    /// Connections idle longer than this will be removed from the pool.
    /// </summary>
    public int IdleTimeoutMinutes { get; set; } = 10;

    /// <summary>
    /// Health check interval in seconds. Default: 60
    /// Periodic health checks to remove stale connections.
    /// </summary>
    public int HealthCheckIntervalSeconds { get; set; } = 60;
}

/// <summary>
/// Automatically wraps the method in a transaction.
/// Commits on success, rolls back on exception.
/// Works with SaveChangesAsync() calls inside the method.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class AutoTransactionAttribute : Attribute
{
    /// <summary>
    /// Isolation level for the transaction. Default: ReadCommitted
    /// </summary>
    public IsolationLevel IsolationLevel { get; set; } = IsolationLevel.ReadCommitted;

    /// <summary>
    /// Automatically retry on deadlock detection. Default: true
    /// </summary>
    public bool RetryOnDeadlock { get; set; } = true;

    /// <summary>
    /// Maximum retry attempts on deadlock. Default: 3
    /// </summary>
    public int MaxRetries { get; set; } = 3;
}

/// <summary>
/// Transaction isolation levels.
/// </summary>
public enum IsolationLevel
{
    ReadUncommitted,
    ReadCommitted,
    RepeatableRead,
    Serializable,
    Snapshot
}

/// <summary>
/// Marks a method that performs bulk operations.
/// Uses database-specific bulk insert/update commands for better performance.
/// Consider using AddRange/UpdateRange/RemoveRange for best results.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class BulkOperationAttribute : Attribute
{
    /// <summary>
    /// Batch size for bulk operations. Default: 1000
    /// Larger batches are faster but use more memory.
    /// </summary>
    public int BatchSize { get; set; } = 1000;

    /// <summary>
    /// Use database-native bulk loader (COPY for Postgres, BULK INSERT for SQL Server).
    /// Default: true. Falls back to batched INSERTs if native not available.
    /// </summary>
    public bool UseNativeBulkLoader { get; set; } = true;
}

/// <summary>
/// Automatically calls SaveChangesAsync() after the method completes successfully.
/// Only saves if no exception is thrown.
/// Useful for simple CRUD operations to eliminate boilerplate.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class AutoSaveAttribute : Attribute
{
    /// <summary>
    /// Save even if no changes are detected. Default: false
    /// </summary>
    public bool Force { get; set; } = false;
}

/// <summary>
/// Caches the query results for the specified duration.
/// Cache key is based on method name + parameter values.
/// Invalidated automatically on relevant table modifications.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class CachedAttribute : Attribute
{
    /// <summary>
    /// Cache duration in seconds. Default: 300 (5 minutes)
    /// </summary>
    public int DurationSeconds { get; set; } = 300;

    /// <summary>
    /// Sliding expiration (resets timer on each access). Default: true
    /// </summary>
    public bool SlidingExpiration { get; set; } = true;

    /// <summary>
    /// Custom cache key. Default: auto-generated from method name + parameters
    /// </summary>
    public string? Key { get; set; }

    /// <summary>
    /// Tables that invalidate this cache when modified.
    /// Default: auto-detected from query.
    /// </summary>
    public string[]? InvalidateOnTables { get; set; }
}

/// <summary>
/// Automatically retries the method on transient database failures.
/// Uses exponential backoff between retries.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class RetryAttribute : Attribute
{
    /// <summary>
    /// Maximum retry attempts. Default: 3
    /// </summary>
    public int MaxAttempts { get; set; } = 3;

    /// <summary>
    /// Initial delay between retries in milliseconds. Default: 1000
    /// </summary>
    public int DelayMilliseconds { get; set; } = 1000;

    /// <summary>
    /// Exponential backoff multiplier. Default: 2.0
    /// Delay doubles on each retry (1s, 2s, 4s, etc.)
    /// </summary>
    public double BackoffMultiplier { get; set; } = 2.0;

    /// <summary>
    /// Only retry on transient errors (connection failures, timeouts).
    /// Default: true. If false, retries all exceptions.
    /// </summary>
    public bool TransientOnly { get; set; } = true;
}

/// <summary>
/// Sets a custom timeout for this query/method.
/// Overrides the default connection timeout.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class TimeoutAttribute : Attribute
{
    /// <summary>
    /// Timeout in seconds. Default: 30
    /// </summary>
    public int Seconds { get; set; } = 30;
}

/// <summary>
/// Enables soft delete for this entity.
/// Delete operations set the IsDeleted flag instead of removing the row.
/// Queries automatically filter deleted records unless explicitly included.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class SoftDeleteAttribute : Attribute
{
    /// <summary>
    /// Name of the deletion flag column. Default: "IsDeleted"
    /// The property must be a bool.
    /// </summary>
    public string ColumnName { get; set; } = "IsDeleted";

    /// <summary>
    /// Also track deletion timestamp. Default: false
    /// Requires a DateTime? property with name specified in DeletedAtColumnName.
    /// </summary>
    public bool TrackDeletedAt { get; set; } = false;

    /// <summary>
    /// Name of the deletion timestamp column. Default: "DeletedAt"
    /// The property must be a DateTime?.
    /// </summary>
    public string DeletedAtColumnName { get; set; } = "DeletedAt";

    /// <summary>
    /// Track who deleted the record. Default: false
    /// Requires IAuditProvider and a string? property with name specified in DeletedByColumnName.
    /// </summary>
    public bool TrackDeletedBy { get; set; } = false;

    /// <summary>
    /// Name of the deleted by column. Default: "DeletedBy"
    /// The property must be a string?.
    /// </summary>
    public string DeletedByColumnName { get; set; } = "DeletedBy";
}

/// <summary>
/// Automatically tracks creation and modification metadata.
/// Fields are set automatically on insert/update operations.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class AuditableAttribute : Attribute
{
    /// <summary>
    /// Track created timestamp. Default: true
    /// Requires a DateTime property named CreatedAt (or custom via CreatedAtColumnName).
    /// </summary>
    public bool TrackCreatedAt { get; set; } = true;

    /// <summary>
    /// Name of the created timestamp column. Default: "CreatedAt"
    /// </summary>
    public string CreatedAtColumnName { get; set; } = "CreatedAt";

    /// <summary>
    /// Track updated timestamp. Default: true
    /// Requires a DateTime property named UpdatedAt (or custom via UpdatedAtColumnName).
    /// </summary>
    public bool TrackUpdatedAt { get; set; } = true;

    /// <summary>
    /// Name of the updated timestamp column. Default: "UpdatedAt"
    /// </summary>
    public string UpdatedAtColumnName { get; set; } = "UpdatedAt";

    /// <summary>
    /// Track created by user. Default: false
    /// Requires IAuditProvider and a string? property named CreatedBy.
    /// </summary>
    public bool TrackCreatedBy { get; set; } = false;

    /// <summary>
    /// Name of the created by column. Default: "CreatedBy"
    /// </summary>
    public string CreatedByColumnName { get; set; } = "CreatedBy";

    /// <summary>
    /// Track updated by user. Default: false
    /// Requires IAuditProvider and a string? property named UpdatedBy.
    /// </summary>
    public bool TrackUpdatedBy { get; set; } = false;

    /// <summary>
    /// Name of the updated by column. Default: "UpdatedBy"
    /// </summary>
    public string UpdatedByColumnName { get; set; } = "UpdatedBy";
}

/// <summary>
/// Enables connection leak detection for this DbContext.
/// Logs warnings if connections are not returned to the pool within the timeout.
/// Helps identify resource leaks caused by missing Dispose/DisposeAsync calls.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class DetectConnectionLeaksAttribute : Attribute
{
    /// <summary>
    /// Timeout before warning in seconds. Default: 30
    /// Connections held longer than this trigger a warning log.
    /// </summary>
    public int WarningTimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// Log level for leak warnings. Default: Warning
    /// </summary>
    public LogLevel LogLevel { get; set; } = LogLevel.Warning;

    /// <summary>
    /// Include stack trace in leak warnings. Default: true
    /// Helps identify where the connection was allocated.
    /// </summary>
    public bool IncludeStackTrace { get; set; } = true;
}

/// <summary>
/// Provides the current user ID for audit tracking.
/// Implement this interface and register it via DbContext.SetAuditProvider().
/// </summary>
public interface IAuditProvider
{
    /// <summary>
    /// Gets the current user ID (username, email, user ID, etc.)
    /// Called automatically when saving changes for auditable entities.
    /// </summary>
    string GetCurrentUserId();
}
