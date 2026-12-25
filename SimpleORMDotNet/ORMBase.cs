using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimpleORMDotNet.Core;
using SimpleORMDotNet.Core.Events;

using SimpleORMDotNet.Core.Infrastructure;
using System;
using System.Collections;
using System.Linq;
using System.Linq.Expressions;

namespace SimpleORMDotNet;

/// <summary>
/// Non-generic interface to allow the Context to hold a list of Sets 
/// without knowing their specific entity type.
/// </summary>
internal interface IStaticSet
{
    Task<int> CommitChangesAsync(IDatabaseConnection connection, CancellationToken ct);
}

/// <summary>
/// The base class for a specific table (e.g. UserStaticSet).
/// </summary>
/// <typeparam name="TEntity">The user's entity class.</typeparam>
public abstract class StaticSet<TEntity> : IStaticSet, IQueryable<TEntity> where TEntity : class
{
    protected readonly StaticDbContext _context;

    // We keep a simple queue of actions to perform during SaveChanges.
    protected readonly Queue<EntityEntry<TEntity>> _pendingChanges = new Queue<EntityEntry<TEntity>>();
    private readonly Dictionary<TEntity, EntityEntry<TEntity>> _trackedEntities = new Dictionary<TEntity, EntityEntry<TEntity>>();
    private readonly object _lock = new();

    // L1 Cache
    private LruCache<object, TEntity>? _cache;

    private bool IsCachingEnabled => _context.Options.UseCaching && _context.Options.CacheMaxSize > 0;

    private LruCache<object, TEntity>? Cache => IsCachingEnabled ? _cache ??= new LruCache<object, TEntity>(_context.Options.CacheMaxSize) : null;

    /// <summary>
    /// Indicates whether this query should track entities. When false, entities won't be tracked by the ChangeTracker.
    /// Set to false via AsNoTracking() extension method.
    /// </summary>
    public bool IsTrackingEnabled { get; internal set; } = true;

    protected StaticSet(StaticDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Gets the database type identifier used for dialect-specific SQL generation.
    /// </summary>
    public int DatabaseType => _context.Options.DatabaseType;

    /// <summary>
    /// Gets the table name associated with this entity set.
    /// </summary>
    public abstract string TableName { get; }

    protected abstract object GetPrimaryKey(TEntity entity);

    protected TEntity? GetFromCache(object key)
    {
        if (Cache?.TryGet(key, out var cached) == true)
        {
            DatabaseEvents.OnCacheHit(typeof(TEntity).Name, key, Cache.Count);
            return cached;
        }
        DatabaseEvents.OnCacheMiss(typeof(TEntity).Name, key, Cache?.Count ?? 0);
        return null;
    }

    protected void SetInCache(object key, TEntity entity)
    {
        Cache?.Add(key, entity);
    }

    protected void RemoveFromCache(object key)
    {
        if (Cache?.Remove(key) == true)
        {
            DatabaseEvents.OnCacheEviction(typeof(TEntity).Name, key, Cache.Count);
        }
    }

    protected void ClearCache()
    {
        Cache?.Clear();
    }

    protected void InvalidateCache(TEntity entity)
    {
        var key = GetPrimaryKey(entity);
        RemoveFromCache(key);
    }

    public void Add(TEntity entity)
    {
        lock (_lock) _pendingChanges.Enqueue(new EntityEntry<TEntity>(entity, EntityState.Added));
        InvalidateCache(entity);
        _context.MarkAsDirty(this);
    }

    /// <summary>
    /// Adds an entity to the set asynchronously. This is provided for EF Core API compatibility.
    /// The actual insert happens during SaveChangesAsync().
    /// </summary>
    public Task AddAsync(TEntity entity, CancellationToken ct = default)
    {
        Add(entity);
        return Task.CompletedTask;
    }

    public void Remove(TEntity entity)
    {
        lock (_lock) _pendingChanges.Enqueue(new EntityEntry<TEntity>(entity, EntityState.Deleted));
        InvalidateCache(entity);
        _context.MarkAsDirty(this);
    }

    public void Update(TEntity entity)
    {
        lock (_lock) _pendingChanges.Enqueue(new EntityEntry<TEntity>(entity, EntityState.Modified));
        InvalidateCache(entity);
        _context.MarkAsDirty(this);
    }

    protected void TrackEntity(TEntity entity, EntityState initialState = EntityState.Unchanged)
    {
        // Skip tracking if IsTrackingEnabled is false (AsNoTracking was called)
        if (!IsTrackingEnabled)
        {
            return;
        }

        lock (_lock)
        {
            if (!_trackedEntities.ContainsKey(entity))
            {
                var originalValues = _context.ChangeTracker.SnapshotService.CaptureSnapshot(entity);
                var entry = new EntityEntry<TEntity>(entity, initialState, originalValues);
                _trackedEntities[entity] = entry;
                _context.ChangeTracker.TrackEntity(entity, initialState);
            }
        }
    }

    public void DetectChanges()
    {
        lock (_lock)
        {
            // Copy keys to avoid modification during iteration
            var keys = new List<TEntity>(_trackedEntities.Keys);
            foreach (var entity in keys)
            {
                var entry = _trackedEntities[entity];
                if (entry.State == EntityState.Unchanged && _context.ChangeTracker.ChangeDetector.HasChanges(entity))
                {
                    // Entity has changed, call Update to enqueue a modification
                    Update(entity);
                    // Update the tracked entry with modified state
                    var modifiedProperties = _context.ChangeTracker.ChangeDetector.DetectChangedProperties(entity);
                    var newEntry = new EntityEntry<TEntity>(entity, EntityState.Modified, entry.OriginalValues, modifiedProperties, entry.SnapshotTime);
                    _trackedEntities[entity] = newEntry;
                }
            }
        }
    }

    public abstract Task<List<TEntity>> FromSqlRawAsync(string sql, object?[] parameters, CancellationToken ct = default);

    /// <summary>
    /// Executes a raw SQL query and returns entities synchronously.
    /// Provided for synchronous scenarios - prefer FromSqlRawAsync when possible.
    /// </summary>
    public List<TEntity> FromSqlRaw(string sql, object?[] parameters)
    {
        return FromSqlRawAsync(sql, parameters).GetAwaiter().GetResult();
    }

    public async Task<List<TEntity>> FromSqlInterpolatedAsync(FormattableString query, CancellationToken ct = default)
    {
        return await FromSqlRawAsync(query.Format, query.GetArguments(), ct);
    }

    /// <summary>
    /// Implemented by source generator - retrieves all entities from the table.
    /// </summary>
    public abstract Task<List<TEntity>> ToListAsync(CancellationToken ct = default);

    /// <summary>
    /// Implemented by source generator - filters entities using a LINQ expression.
    /// </summary>
    public abstract Task<List<TEntity>> WhereAsync(System.Linq.Expressions.Expression<Func<TEntity, bool>> predicate, CancellationToken ct = default);

    /// <summary>
    /// Implemented by source generator - finds an entity by its primary key.
    /// </summary>
    public abstract Task<TEntity?> FindAsync(object id, CancellationToken ct = default);

    /// <summary>
    /// Deletes all entities matching the predicate without loading them into memory.
    /// Returns the number of rows deleted.
    /// </summary>
    public abstract Task<int> ExecuteDeleteAsync(System.Linq.Expressions.Expression<Func<TEntity, bool>> predicate, CancellationToken ct = default);

    /// <summary>
    /// This method is implemented by the Source Generator to perform the actual SQL.
    /// </summary>
    async Task<int> IStaticSet.CommitChangesAsync(IDatabaseConnection connection, CancellationToken ct)
    {
        EntityEntry<TEntity>[] changes;
        lock (_lock)
        {
            if (_pendingChanges.Count == 0) return 0;
            changes = _pendingChanges.ToArray();
            _pendingChanges.Clear();
        }

        int rowsAffected = 0;
        foreach (var entry in changes)
        {
            rowsAffected += await ExecuteOperationAsync(connection, entry, ct);
        }

        return rowsAffected;
    }

    // The Generator will override this to run "INSERT INTO...", "DELETE FROM...", etc.
    protected abstract Task<int> ExecuteOperationAsync(IDatabaseConnection connection, EntityEntry<TEntity> entry, CancellationToken ct);

    // IQueryable<TEntity> implementation - provides compatibility with code expecting IQueryable
    Type IQueryable.ElementType => typeof(TEntity);
    Expression IQueryable.Expression => Expression.Constant(this);
    IQueryProvider IQueryable.Provider => throw new NotSupportedException(
        "SimpleORM does not support IQueryProvider. " +
        "Use StaticSet methods directly (WhereAsync, ToListAsync, FirstOrDefaultAsync, etc.) " +
        "instead of LINQ query operators.");

    IEnumerator<TEntity> IEnumerable<TEntity>.GetEnumerator() => throw new NotSupportedException(
        "SimpleORM StaticSet does not support synchronous enumeration. " +
        "Use ToListAsync() to retrieve entities asynchronously.");

    IEnumerator IEnumerable.GetEnumerator() => throw new NotSupportedException(
        "SimpleORM StaticSet does not support synchronous enumeration. " +
        "Use ToListAsync() to retrieve entities asynchronously.");
}

// Simple state tracker (struct for zero allocation overhead)
public readonly struct EntityEntry<T>(T entity, EntityState state, object?[]? originalValues = null, BitArray? modifiedProperties = null, DateTimeOffset snapshotTime = default) where T : class
{
    public T Entity { get; } = entity;
    public EntityState State { get; } = state;
    public object?[]? OriginalValues { get; } = originalValues;
    public BitArray? ModifiedProperties { get; } = modifiedProperties;
    public DateTimeOffset SnapshotTime { get; } = snapshotTime;

    /// <summary>
    /// Gets the current values of the entity. This is the entity itself.
    /// Provided for EF Core API compatibility.
    /// </summary>
    public T CurrentValues => Entity;
}

public enum EntityState { Unchanged, Added, Modified, Deleted }