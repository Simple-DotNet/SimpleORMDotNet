using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;

namespace SimpleORMDotNet.Core.Infrastructure;

/// <summary>
/// Captures and stores original property values of tracked entities for change detection.
/// </summary>
internal sealed class SnapshotService
{
    private readonly ConcurrentDictionary<Type, PropertyInfo[]> _propertyCache = new();
    private readonly ConcurrentDictionary<object, object?[]> _snapshots = new();
    private readonly ConcurrentDictionary<Type, string[]> _propertyNamesCache = new();

    /// <summary>
    /// Captures a snapshot of the entity's current property values.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="entity">The entity instance.</param>
    /// <returns>An array of captured values, in the same order as the entity's properties.</returns>
    public object?[] CaptureSnapshot<T>(T entity) where T : class
    {
        var type = typeof(T);
        var properties = _propertyCache.GetOrAdd(type, t => GetRelevantProperties(t));
        var values = new object?[properties.Length];
        for (int i = 0; i < properties.Length; i++)
        {
            values[i] = properties[i].GetValue(entity);
        }
        _snapshots[entity] = values;
        return values;
    }

    /// <summary>
    /// Attempts to retrieve the previously captured snapshot for an entity.
    /// </summary>
    /// <param name="entity">The entity instance.</param>
    /// <param name="snapshot">The captured snapshot, if found.</param>
    /// <returns>True if a snapshot exists; otherwise false.</returns>
    public bool TryGetSnapshot(object entity, out object?[]? snapshot)
    {
        return _snapshots.TryGetValue(entity, out snapshot);
    }

    /// <summary>
    /// Removes the snapshot for the given entity (e.g., when the entity is no longer tracked).
    /// </summary>
    /// <param name="entity">The entity instance.</param>
    public void RemoveSnapshot(object entity)
    {
        _snapshots.TryRemove(entity, out _);
    }

    /// <summary>
    /// Gets the property names that are captured for a given entity type.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <returns>An array of property names.</returns>
    public string[] GetPropertyNames<T>() where T : class
    {
        var type = typeof(T);
        return _propertyNamesCache.GetOrAdd(type, t =>
        {
            var properties = _propertyCache.GetOrAdd(t, GetRelevantProperties);
            var names = new string[properties.Length];
            for (int i = 0; i < properties.Length; i++)
            {
                names[i] = properties[i].Name;
            }
            return names;
        });
    }

    /// <summary>
    /// Clears all cached property information and snapshots (primarily for testing).
    /// </summary>
    public void Clear()
    {
        _propertyCache.Clear();
        _snapshots.Clear();
        _propertyNamesCache.Clear();
    }

    private static PropertyInfo[] GetRelevantProperties(Type type)
    {
        // For now, capture all public instance properties that have a getter and are not indexed.
        // In the future we may want to exclude navigation properties, computed properties, etc.
        var properties = new List<PropertyInfo>();
        foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (prop.GetIndexParameters().Length == 0 && prop.CanRead)
            {
                properties.Add(prop);
            }
        }
        return properties.ToArray();
    }
}