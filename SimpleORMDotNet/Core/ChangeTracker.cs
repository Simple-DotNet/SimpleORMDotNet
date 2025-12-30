using System.Collections.Concurrent;
using System.Collections.Generic;
using SimpleORMDotNet.Core.Infrastructure;
using SimpleORMDotNet;

namespace SimpleORMDotNet.Core;

/// <summary>
/// Tracks changes to entities within the context, enabling automatic detection of modifications.
/// </summary>
public class ChangeTracker
{
    private readonly StaticDbContext _context;
    private readonly SnapshotService _snapshotService;
    private readonly ChangeDetector _changeDetector;
    private readonly ConcurrentDictionary<object, EntityEntry<object>> _trackedEntities = new();

    internal ChangeTracker(StaticDbContext context)
    {
        _context = context;
        _snapshotService = new SnapshotService();
        _changeDetector = new ChangeDetector(_snapshotService);
    }

    internal SnapshotService SnapshotService => _snapshotService;
    internal ChangeDetector ChangeDetector => _changeDetector;

    /// <summary>
    /// Gets all entries currently being tracked.
    /// </summary>
    /// <returns>A collection of entity entries.</returns>
    public IEnumerable<object> Entries()
    {
        foreach (var entry in _trackedEntities.Values)
        {
            yield return entry;
        }
    }

    /// <summary>
    /// Tracks an entity, capturing a snapshot of its current values.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="entity">The entity instance.</param>
    /// <param name="state">The initial entity state (default is Unchanged).</param>
    public void TrackEntity<T>(T entity, EntityState state = EntityState.Unchanged) where T : class
    {
        var originalValues = _snapshotService.CaptureSnapshot(entity);
        var entry = new EntityEntry<object>(entity, state, originalValues, modifiedProperties: null, DateTimeOffset.UtcNow);
        _trackedEntities[entity] = entry;
    }

    /// <summary>
    /// Stops tracking the specified entity.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="entity">The entity instance.</param>
    public void UntrackEntity<T>(T entity) where T : class
    {
        _trackedEntities.TryRemove(entity, out _);
        _snapshotService.RemoveSnapshot(entity);
    }

    /// <summary>
    /// Scans the tracked entities for any changes made since they were queried.
    /// </summary>
    public void DetectChanges()
    {
        foreach (var kvp in _trackedEntities)
        {
            var entity = kvp.Key;
            var entry = kvp.Value;
            if (_changeDetector.HasChanges(entity))
            {
                // Update the entry's state to Modified if it's currently Unchanged
                if (entry.State == EntityState.Unchanged)
                {
                    var modifiedProperties = _changeDetector.DetectChangedProperties(entity);
                    var newEntry = new EntityEntry<object>(
                        entity,
                        EntityState.Modified,
                        entry.OriginalValues,
                        modifiedProperties,
                        entry.SnapshotTime);
                    _trackedEntities[entity] = newEntry;
                }
            }
        }
    }

    /// <summary>
    /// Accepts all changes, resetting the change tracking state.
    /// </summary>
    public void AcceptAllChanges()
    {
        foreach (var kvp in _trackedEntities)
        {
            var entity = kvp.Key;
            var entry = kvp.Value;
            // Capture new snapshot as the new baseline
            var newSnapshot = _snapshotService.CaptureSnapshot(entity);
            var newEntry = new EntityEntry<object>(
                entity,
                EntityState.Unchanged,
                newSnapshot,
                modifiedProperties: null,
                DateTimeOffset.UtcNow);
            _trackedEntities[entity] = newEntry;
        }
    }

    /// <summary>
    /// Checks whether there are any pending changes.
    /// </summary>
    public bool HasChanges()
    {
        foreach (var kvp in _trackedEntities)
        {
            if (kvp.Value.State != EntityState.Unchanged)
                return true;
        }
        return false;
    }

    /// <summary>
    /// Gets the entity state for a specific entity.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="entity">The entity instance.</param>
    /// <returns>The entity state, or Unchanged if not tracked.</returns>
    public EntityState GetEntityState<T>(T entity) where T : class
    {
        if (_trackedEntities.TryGetValue(entity, out var entry))
        {
            return entry.State;
        }
        return EntityState.Unchanged;
    }

    /// <summary>
    /// Gets the original values for a specific entity.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="entity">The entity instance.</param>
    /// <returns>The original values array, or null if not tracked.</returns>
    public object?[]? GetOriginalValues<T>(T entity) where T : class
    {
        if (_trackedEntities.TryGetValue(entity, out var entry))
        {
            return entry.OriginalValues;
        }
        return null;
    }

    /// <summary>
    /// Gets the modified properties for a specific entity.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="entity">The entity instance.</param>
    /// <returns>The modified properties bit array, or null if not tracked or unchanged.</returns>
    public System.Collections.BitArray? GetModifiedProperties<T>(T entity) where T : class
    {
        if (_trackedEntities.TryGetValue(entity, out var entry))
        {
            return entry.ModifiedProperties;
        }
        return null;
    }
}