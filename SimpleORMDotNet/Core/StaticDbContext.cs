using SimpleORMDotNet.Core;
using SimpleORMDotNet.Core.Infrastructure;
using SimpleORMDotNet.Core.Protocol;
using SimpleORMDotNet.Core.Events;
using SimpleORMDotNet.Attributes;
using System.Collections.Concurrent;
using System.Text;

namespace SimpleORMDotNet; // Moved to root for better UX

/// <summary>
/// Internal interface for connection pooling. Do not implement this interface directly.
/// This interface must be public because source-generated code needs to access it from consuming assemblies.
/// </summary>
[System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
public interface StaticDbContextInternal
{
    Task<IDatabaseConnection> RentConnectionAsync(CancellationToken ct);
    void ReturnConnection(IDatabaseConnection connection);
}

public abstract class StaticDbContext : IDisposable, IAsyncDisposable, StaticDbContextInternal
{
    async Task<IDatabaseConnection> StaticDbContextInternal.RentConnectionAsync(CancellationToken ct)
    {
        // If there's a held connection (from OpenConnectionAsync), use it
        if (_heldConnection != null)
        {
            return _heldConnection;
        }
        return await _pool.RentAsync(ct);
    }

    void StaticDbContextInternal.ReturnConnection(IDatabaseConnection connection)
    {
        // Don't return held connections to the pool - they stay held until closed or disposed
        if (_heldConnection != null && ReferenceEquals(connection, _heldConnection))
        {
            return;
        }
        _pool.Return(connection);
    }
    private static readonly ConcurrentDictionary<string, ConnectionPool> _pools = new();
    
    private readonly List<IStaticSet> _dirtySets = new List<IStaticSet>();
    private readonly ModelBuilder _modelBuilder;
    private readonly DbContextOptions _options;
    private readonly ConnectionPool _pool;
    private IDatabaseConnection? _currentTransaction;
    private IDatabaseConnection? _heldConnection;
    private bool _migrationExecuted = false;
    private IAuditProvider? _auditProvider;

    protected StaticDbContext(DbContextOptions options)
    {
        _options = options;
        _pool = _pools.GetOrAdd(GetPoolKey(options), _ => new ConnectionPool(
            ct => CreateConnectionAsync(options, ct),
            maxRetryAttempts: options.MaxRetryAttempts,
            retryDelay: options.RetryDelay));
        ChangeTracker = new ChangeTracker(this);
        _modelBuilder = new ModelBuilder();
        OnModelCreating(_modelBuilder);
        
        // Execute automatic migration on first connection if strategy is set
        if (options.MigrationOptions.Strategy != Core.Migrations.MigrationStrategy.None)
        {
            _ = Task.Run(async () =>
            {
                try
                {
                    await EnsureMigrationExecutedAsync(CancellationToken.None);
                }
                catch (Exception ex)
                {
                    DatabaseEvents.OnLog(LogLevel.Error, $"Automatic migration failed: {ex.Message}");
                }
            });
        }
    }

    public DbContextOptions Options => _options;

    /// <summary>
    /// Provides access to change tracking information and operations.
    /// </summary>
    public ChangeTracker ChangeTracker { get; }

    private DatabaseStats? _stats;

    /// <summary>
    /// Provides access to database statistics.
    /// </summary>
    public DatabaseStats Stats => _stats ??= new DatabaseStats(
        _options.DatabaseType,
        ct => _pool.RentAsync(ct),
        conn => _pool.Return(conn));

    private DatabaseFacade? _database;

    /// <summary>
    /// Provides access to database migration and maintenance operations.
    /// </summary>
    public DatabaseFacade Database => _database ??= new DatabaseFacade(this);

    /// <summary>
    /// Gets the model builder used to configure the database model.
    /// </summary>
    public ModelBuilder ModelBuilder => _modelBuilder;

    /// <summary>
    /// Override this method to configure the database model using the fluent API.
    /// </summary>
    /// <param name="modelBuilder">The builder used to configure the model.</param>
    protected virtual void OnModelCreating(ModelBuilder modelBuilder) { }

    /// <summary>
    /// Sets the audit provider for tracking created/updated by information.
    /// Used by [Auditable] and [SoftDelete] attributes when TrackCreatedBy/TrackUpdatedBy/TrackDeletedBy is enabled.
    /// </summary>
    public void SetAuditProvider(IAuditProvider provider)
    {
        _auditProvider = provider;
    }

    /// <summary>
    /// Gets the current audit provider, or null if not set.
    /// </summary>
    internal IAuditProvider? GetAuditProvider() => _auditProvider;

    private static string GetPoolKey(DbContextOptions options)
    {
        var sb = new StringBuilder();
        if (!string.IsNullOrEmpty(options.ConnectionString))
        {
            sb.Append(options.ConnectionString);
        }
        else
        {
            sb.Append($"{options.DatabaseType}:{options.Host}:{options.Port}:{options.Database}:{options.User}");
        }
        sb.Append($":{options.DatabaseType}:{options.MaxRetryAttempts}:{options.RetryDelay.Ticks}");
        return sb.ToString();
    }

    public bool IsConnected => _currentTransaction?.IsConnected ?? false; // Simple check for active transaction or pool status can be more complex

    public async Task BeginTransactionAsync(CancellationToken ct = default)
    {
        if (_currentTransaction != null) throw new InvalidOperationException("Transaction already in progress.");
        DatabaseEvents.OnLog(LogLevel.Information, "Beginning transaction...");
        _currentTransaction = await _pool.RentAsync(ct);
        await _currentTransaction.BeginTransactionAsync(ct);
    }

    public async Task CommitTransactionAsync(CancellationToken ct = default)
    {
        if (_currentTransaction == null) throw new InvalidOperationException("No transaction in progress.");
        DatabaseEvents.OnLog(LogLevel.Information, "Committing transaction...");
        try
        {
            await _currentTransaction.CommitAsync(ct);
        }
        finally
        {
            _pool.Return(_currentTransaction);
            _currentTransaction = null;
        }
    }

    public async Task RollbackTransactionAsync(CancellationToken ct = default)
    {
        if (_currentTransaction == null) throw new InvalidOperationException("No transaction in progress.");
        DatabaseEvents.OnLog(LogLevel.Information, "Rolling back transaction...");
        try
        {
            await _currentTransaction.RollbackAsync(ct);
        }
        finally
        {
            _pool.Return(_currentTransaction);
            _currentTransaction = null;
        }
    }

    private static async Task<IDatabaseConnection> CreateConnectionAsync(DbContextOptions options, CancellationToken ct)
    {
        var settings = ParseConnectionSettings(options);
        var dbType = (DatabaseType)options.DatabaseType;

        // 1. Try registered external provider first
        var provider = DatabaseProviderRegistry.GetProvider(dbType);
        if (provider != null)
        {
            DatabaseEvents.OnLog(LogLevel.Debug, $"Using registered provider for {dbType}");
            return await provider.CreateConnectionAsync(settings, ct);
        }

        // 2. Use internal implementation
        DatabaseEvents.OnLog(LogLevel.Debug, $"Using internal implementation for {dbType}");
        return await CreateInternalConnectionAsync(dbType, settings, ct);
    }

    private static ConnectionSettings ParseConnectionSettings(DbContextOptions options)
    {
        if (!string.IsNullOrEmpty(options.ConnectionString))
        {
            return ConnectionStringParser.Parse(options.ConnectionString, options.DatabaseType);
        }

        return new ConnectionSettings
        {
            Host = options.Host,
            Port = options.Port == 0
                ? DatabaseTypes.GetDefaultPort((DatabaseType)options.DatabaseType)
                : options.Port,
            User = options.User,
            Password = options.Password,
            Database = options.Database
        };
    }

    private static async Task<IDatabaseConnection> CreateInternalConnectionAsync(
        DatabaseType dbType, ConnectionSettings settings, CancellationToken ct)
    {
        return dbType switch
        {
            DatabaseType.Sqlite => await SqliteConnection.OpenAsync(settings, ct),
            DatabaseType.Postgres => await PostgresConnection.OpenAsync(settings, ct),
            DatabaseType.MySql => await MySqlRawConnection.OpenAsync(settings, ct),
            DatabaseType.Cassandra => await CassandraRawConnection.OpenAsync(settings, ct),
            DatabaseType.MongoDB => await MongoRawConnection.OpenAsync(settings, ct),
            DatabaseType.CouchDB => await CouchRawConnection.OpenAsync(settings, ct),
            DatabaseType.SqlServer => await SqlServerRawConnection.OpenAsync(settings, ct),
            DatabaseType.Elasticsearch => await ElasticsearchConnection.OpenAsync(settings, ct),
            DatabaseType.Redis => await RedisConnection.OpenAsync(settings, ct),
            _ => throw new NotSupportedException(ErrorMessages.DatabaseNotSupported(dbType))
        };
    }



    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        if (_options.ChangeTracking.AutoDetectChanges)
        {
            ChangeTracker.DetectChanges();
        }
        IStaticSet[] dirtyCopy;
        lock (_dirtySets)
        {
            if (_dirtySets.Count == 0) return 0;
            dirtyCopy = _dirtySets.ToArray();
            _dirtySets.Clear();
        }

        DatabaseEvents.OnLog(LogLevel.Information, $"Saving changes for {dirtyCopy.Length} dirty sets...");
        IDatabaseConnection connection = _currentTransaction ?? await _pool.RentAsync(ct);
        try
        {
            int changes = 0;
            foreach (IStaticSet set in dirtyCopy)
            {
                changes += await set.CommitChangesAsync(connection, ct);
            }
            DatabaseEvents.OnLog(LogLevel.Information, $"Successfully saved {changes} changes.");
            return changes;
        }
        catch (Exception ex)
        {
            DatabaseEvents.OnLog(LogLevel.Error, "Failed to save changes.", ex);
            // If failed, we might want to put them back or handle it. 
            // For now, simplicity: if it fails, it fails.
            throw;
        }
        finally
        {
            if (_currentTransaction == null)
            {
                _pool.Return(connection);
            }
        }
    }

    internal void MarkAsDirty(IStaticSet set)
    {
        lock (_dirtySets)
        {
            if (!_dirtySets.Contains(set))
            {
                _dirtySets.Add(set);
            }
        }
    }

    /// <summary>
    /// Ensures automatic migration has been executed on first connection.
    /// </summary>
    private async Task EnsureMigrationExecutedAsync(CancellationToken ct)
    {
        if (_migrationExecuted)
        {
            return;
        }

        lock (_dirtySets) // Reuse lock for simplicity
        {
            if (_migrationExecuted)
            {
                return;
            }
            _migrationExecuted = true;
        }

        // Rent connection to execute migration
        var connection = await _pool.RentAsync(ct);
        try
        {
            var dbType = (DatabaseType)_options.DatabaseType;
            
            // Build model schema from this context using source-generated property accessors
            var modelSchema = Core.Migrations.ModelSchemaBuilder.Build<StaticDbContext>(dbType);
            
            // Execute automatic migration
            await Core.Migrations.AutoMigrationService.ExecuteAsync(
                connection,
                dbType,
                modelSchema,
                _options.MigrationOptions,
                ct);
        }
        finally
        {
            _pool.Return(connection);
        }
    }

    /// <summary>
    /// Provides access to a StaticSet for a given entity type.
    /// Note: This method is overridden by the source generator with a compile-time implementation.
    /// This base implementation is only called if the source generator hasn't run.
    /// </summary>
    /// <typeparam name="TEntity">The entity type</typeparam>
    /// <returns>The StaticSet for the specified entity type</returns>
    /// <exception cref="InvalidOperationException">If no StaticSet property exists for the entity type or source generator hasn't run</exception>
    public virtual StaticSet<TEntity> Set<TEntity>() where TEntity : class
    {
        throw new InvalidOperationException(
            $"Set<{typeof(TEntity).Name}>() cannot be called on the base StaticDbContext. " +
            $"The source generator should have created an override of this method in your DbContext class. " +
            $"Please ensure the source generator is running and your project builds successfully.");
    }

    /// <summary>
    /// Provides access to change tracking information for a specific entity.
    /// Returns an EntityEntry that exposes entity state, original values, and modified properties.
    /// </summary>
    /// <typeparam name="TEntity">The entity type</typeparam>
    /// <param name="entity">The entity instance</param>
    /// <returns>An EntityEntry for the specified entity</returns>
    public EntityEntry<TEntity> Entry<TEntity>(TEntity entity) where TEntity : class
    {
        if (entity == null)
        {
            throw new ArgumentNullException(nameof(entity));
        }

        // Try to find the entity in the ChangeTracker
        var state = ChangeTracker.GetEntityState(entity);
        var originalValues = ChangeTracker.GetOriginalValues(entity);
        var modifiedProperties = ChangeTracker.GetModifiedProperties(entity);

        return new EntityEntry<TEntity>(entity, state, originalValues, modifiedProperties);
    }

    public void Dispose()
    {
        // Return held connection to pool if it exists
        if (_heldConnection != null)
        {
            _pool.Return(_heldConnection);
            _heldConnection = null;
        }

        // Return transaction connection to pool if it exists
        if (_currentTransaction != null)
        {
            _pool.Return(_currentTransaction);
            _currentTransaction = null;
        }

        GC.SuppressFinalize(this);
    }

    public async ValueTask DisposeAsync()
    {
        // Return held connection to pool if it exists
        if (_heldConnection != null)
        {
            _pool.Return(_heldConnection);
            _heldConnection = null;
        }

        // Return transaction connection to pool if it exists
        if (_currentTransaction != null)
        {
            _pool.Return(_currentTransaction);
            _currentTransaction = null;
        }

        await ValueTask.CompletedTask;
        GC.SuppressFinalize(this);
    }
}