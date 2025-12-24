using SimpleORMDotNet.Core;
using SimpleORMDotNet.Core.Infrastructure;
using SimpleORMDotNet.Core.Protocol;
using SimpleORMDotNet.Core.Events;
using System.Collections.Concurrent;
using System.Text;

namespace SimpleORMDotNet; // Moved to root for better UX

internal interface StaticDbContextInternal
{
    Task<IDatabaseConnection> RentConnectionAsync(CancellationToken ct);
    void ReturnConnection(IDatabaseConnection connection);
}

public abstract class StaticDbContext : IDisposable, IAsyncDisposable, StaticDbContextInternal
{
    async Task<IDatabaseConnection> StaticDbContextInternal.RentConnectionAsync(CancellationToken ct) => await _pool.RentAsync(ct);
    void StaticDbContextInternal.ReturnConnection(IDatabaseConnection connection) => _pool.Return(connection);
    private static readonly ConcurrentDictionary<string, ConnectionPool> _pools = new();
    
    private readonly List<IStaticSet> _dirtySets = new List<IStaticSet>();
    private readonly ModelBuilder _modelBuilder;
    private readonly DbContextOptions _options;
    private readonly ConnectionPool _pool;
    private IDatabaseConnection? _currentTransaction;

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
        ConnectionSettings settings;
        if (!string.IsNullOrEmpty(options.ConnectionString))
        {
            settings = ConnectionStringParser.Parse(options.ConnectionString, options.DatabaseType);
        }
        else
        {
            settings = new ConnectionSettings
            {
                Host = options.Host,
                Port = options.Port == 0 ? DatabaseTypes.GetDefaultPort((DatabaseType)options.DatabaseType) : options.Port,
                User = options.User,
                Password = options.Password,
                Database = options.Database
            };
        }

        var dbType = (DatabaseType)options.DatabaseType;

        // 1. Check for registered provider
        var provider = DatabaseProviderRegistry.GetProvider(dbType);
        if (provider != null)
            return await provider.CreateConnectionAsync(settings, ct);

        // 2. Fall back to built-in implementations
        return dbType switch
        {
            DatabaseType.Postgres => await PostgresConnection.OpenAsync(settings, ct),
            DatabaseType.Oracle => await OracleConnection.OpenAsync(settings, ct),
            DatabaseType.Cassandra => await CassandraRawConnection.OpenAsync(settings, ct),
            DatabaseType.MongoDB => await MongoRawConnection.OpenAsync(settings, ct),
            DatabaseType.CouchDB => await CouchRawConnection.OpenAsync(settings, ct),
            DatabaseType.SqlServer => await SqlServerCloudConnection.OpenAsync(settings, ct),
            DatabaseType.MySql => await MySqlRawConnection.OpenAsync(settings, ct),
            DatabaseType.Sqlite => await SqliteConnection.OpenAsync(settings, ct),
            _ => throw new NotSupportedException($"Database type {dbType} is not supported. Consider registering a provider via DatabaseProviderRegistry.")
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

    public void Dispose()
    {
        GC.SuppressFinalize(this);
    }

    public async ValueTask DisposeAsync()
    {
        await ValueTask.CompletedTask;
        GC.SuppressFinalize(this);
    }
}