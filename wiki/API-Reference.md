# API Reference

This document provides a comprehensive overview of all public APIs in SimpleORMDotNet.

## StaticDbContext

The base class for all database contexts.

### Constructors

```csharp
public StaticDbContext(DbContextOptions options)
public StaticDbContext(string connectionString)
```

### Properties

- `DbSet<T> Set<T>()` – Returns a `StaticSet<T>` for the specified entity type.
- `DbContextOptions Options` – Configuration options for this context.
- `ModelBuilder ModelBuilder` – Fluent API for configuring the model.
- `ChangeTracker ChangeTracker` – Tracks changes to entities.

### Methods

- `Task<int> SaveChangesAsync(CancellationToken ct = default)` – Persists all pending changes to the database.
- `Task<IDbTransaction> BeginTransactionAsync(CancellationToken ct = default)` – Starts a new database transaction.
- `void Dispose()` – Releases resources.

## StaticSet\<TEntity>

Represents a collection of entities of a given type.

### Properties

- `string TableName` – The database table name.

### Methods

- `Task<List<TEntity>> ToListAsync(CancellationToken ct = default)` – Retrieves all entities from the table.
- `Task<List<TEntity>> WhereAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken ct = default)` – Filters entities using a LINQ expression.
- `Task<TEntity?> FindAsync(object id, CancellationToken ct = default)` – Finds an entity by its primary key.
- `Task<List<TEntity>> FromSqlRawAsync(string sql, object?[] parameters, CancellationToken ct = default)` – Executes a raw SQL query and maps results.
- `void Add(TEntity entity)` – Marks an entity for insertion.
- `void Update(TEntity entity)` – Marks an entity for update.
- `void Remove(TEntity entity)` – Marks an entity for deletion.

## ModelBuilder

Used in `OnModelCreating` to configure the entity model.

### Methods

- `EntityTypeBuilder<TEntity> Entity<TEntity>()` – Returns a builder for configuring the entity `TEntity`.
- `SeedDataModel GetSeedData()` – Retrieves seed data configured via `HasData`.

## EntityTypeBuilder\<TEntity>

Fluent API for configuring an entity.

### Methods

- `EntityTypeBuilder<TEntity> HasTableName(string tableName)` – Specifies the database table name.
- `EntityTypeBuilder<TEntity> HasPrimaryKey(Expression<Func<TEntity, object>> keySelector)` – Configures the primary key.
- `EntityTypeBuilder<TEntity> HasData(params TEntity[] data)` – Defines seed data for the entity.
- `EntityTypeBuilder<TEntity> HasData(IEnumerable<TEntity> data)` – Defines seed data from a collection.

## DbContextOptions

Configuration options for a `StaticDbContext`.

### Properties

- `string ConnectionString`
- `int DatabaseType` (0 = SQLite, 1 = PostgreSQL, …)
- `string Host`, `int Port`, `string Database`, `string User`, `string Password`
- `bool UseCaching`, `int CacheMaxSize`, `TimeSpan CacheSlidingExpiration`
- `int MaxRetryAttempts`, `TimeSpan RetryDelay`
- `ChangeTrackingOptions ChangeTracking`

## DbContextOptionsBuilder

Fluent builder for `DbContextOptions`.

### Methods

- `UseConnectionString(string connectionString)`
- `UseHost(string host)`, `UsePort(int port)`
- `UseUser(string user)`, `UsePassword(string password)`, `UseDatabase(string database)`
- `UseDatabaseType(int databaseType)`
- `EnableCaching(bool enable = true)`
- `WithCacheMaxSize(int maxSize)`
- `WithCacheSlidingExpiration(TimeSpan expiration)`
- `ConfigureRetries(int maxAttempts, TimeSpan delay)`
- `ConfigureChangeTracking(Action<ChangeTrackingOptions> configure)`
- `DbContextOptions Build()`

## DatabaseFacade

Provides database migration and maintenance operations.

### Methods

- `Task MigrateAsync(CancellationToken ct = default)` – Applies pending migrations and seeds data.
- `Task SeedDataAsync(CancellationToken ct = default)` – Seeds the database with configured data.
- `Task EnsureCreatedAsync(CancellationToken ct = default)` – Ensures the database exists (creates if needed).
- `Task EnsureDeletedAsync(CancellationToken ct = default)` – **Not yet implemented**.
- `Task<string> GenerateMigrationScriptAsync(string? migrationName = null)` – **Not yet implemented**.
- `Task RollbackAsync(string targetMigration, CancellationToken ct = default)` – Rolls back migrations to a specific target.

## Migration Classes

### Migration

Base class for manual migrations.

```csharp
public abstract class Migration
{
    public string Id { get; }
    public string Description { get; }
    public abstract Task UpAsync(CancellationToken ct);
    public abstract Task DownAsync(CancellationToken ct);
}
```

### MigrationHistoryService

Manages a JSON‑based migration history file.

### MigrationScanner

Discovers migration classes in the assembly.

### AutoMigrationGenerator

Generates SQL diff scripts for automatic migrations.

## Attributes

### Data‑Model Attributes

- `[Table("TableName")]` – Specifies the database table name.
- `[Column("ColumnName")]` – Specifies the column name.
- `[PrimaryKey]` – Marks a property as the primary key.
- `[Required]` – The column is NOT NULL.
- `[MaxLength(100)]` – Maximum string length.
- `[Range(0, 100)]` – Numeric range validation.
- `[Email]` – Validates email format.
- `[Regex(@"pattern")]` – Validates against a regular expression.

### Constraint Attributes

- `[Unique]` – Creates a unique constraint on the column.
- `[Index]` – Creates a database index.
- `[ForeignKey(typeof(RelatedEntity))]` – Defines a foreign‑key relationship.
- `[OneToMany(typeof(RelatedEntity))]` – Configures a one‑to‑many relationship.
- `[ManyToOne(typeof(RelatedEntity))]` – Configures a many‑to‑one relationship.

### Behavioral Attributes

- `[Transaction]` – Wraps a method in a database transaction.
- `[Stats]` – Marks a method that returns database statistics.

## ValidationException

Thrown when entity validation fails.

### Constructors

```csharp
public ValidationException(string message)
public ValidationException(string message, string helpLink)
public ValidationException(string message, string helpLink, Exception inner)
```

## StaticDbContextFactory

Creates `StaticDbContext` instances with proper isolation.

### Methods

- `TContext CreateDbContext<TContext>(DbContextOptions options) where TContext : StaticDbContext`
- `TContext CreateDbContext<TContext>(string connectionString, int databaseType = DatabaseTypes.Sqlite) where TContext : StaticDbContext`
- `TContext CreateDbContext<TContext>(string host, int port, string database, string user, string? password = null, int databaseType = DatabaseTypes.Sqlite) where TContext : StaticDbContext`

## DatabaseErrorCode

Enumeration of database‑related error codes.

```csharp
public enum DatabaseErrorCode
{
    None,
    ConnectionFailed,
    ConnectionPoolExhausted,
    QuerySyntaxError,
    DuplicateKey,
    ForeignKeyViolation,
    NotNullViolation,
    DataTruncation,
    Deadlock,
    Timeout,
    TransactionInProgress,
    NoTransaction,
    ValidationFailed,
    EntityNotFound,
    ConcurrencyConflict,
    SchemaMismatch,
    MigrationFailed,
    MigrationHistoryCorrupted,
    UnsupportedFeature,
    GenericDatabaseError
}
```

## ErrorCodeSuggestions

Provides human‑readable suggestions for each error code.

### Methods

- `string? GetSuggestion(DatabaseErrorCode errorCode)`
- `string GetHelpMessage(DatabaseErrorCode errorCode, string? additionalContext = null)`

## Events & Monitoring

### DatabaseEvents

Static class for logging database operations.

```csharp
public static class DatabaseEvents
{
    public static event EventHandler<LogEventArgs>? Log;
    public static void OnLog(LogLevel level, string message, Exception? exception = null);
    public static void OnLog(LogLevel level, string message, Exception? exception, DatabaseErrorCode errorCode);
}
```

### LogEventArgs

Carries log information.

```csharp
public sealed class LogEventArgs : EventArgs
{
    public LogLevel Level { get; }
    public string Message { get; }
    public Exception? Exception { get; }
    public DatabaseErrorCode ErrorCode { get; }
}
```

## Change Tracking

### ChangeTracker

Tracks entity states and detects modifications.

### ChangeTrackingOptions

Configuration for automatic change detection.

```csharp
public class ChangeTrackingOptions
{
    public bool AutoDetectChanges { get; set; } = true;
    public SnapshotMode SnapshotMode { get; set; } = SnapshotMode.OnAdd;
}
```

### SnapshotService & ChangeDetector

Internal services for snapshot‑based change detection.

---

*This reference covers the public API surface as of version 0.1. For detailed usage examples, refer to the individual topic pages.*