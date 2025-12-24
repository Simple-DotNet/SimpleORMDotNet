using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace SimpleORMDotNet.Core.Infrastructure;

/// <summary>
/// Compares current entity property values with previously captured snapshots to detect changes.
/// </summary>
internal sealed class ChangeDetector
{
    private readonly SnapshotService _snapshotService;

    public ChangeDetector(SnapshotService snapshotService)
    {
        _snapshotService = snapshotService ?? throw new ArgumentNullException(nameof(snapshotService));
    }

    /// <summary>
    /// Determines whether any property of the given entity has changed since its snapshot was captured.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="entity">The entity instance.</param>
    /// <returns>True if at least one property has changed; otherwise false.</returns>
    public bool HasChanges<T>(T entity) where T : class
    {
        if (!_snapshotService.TryGetSnapshot(entity, out var snapshot) || snapshot == null)
        {
            // No snapshot means the entity hasn't been tracked for change detection.
            return false;
        }

        var type = typeof(T);
        var properties = GetProperties(type);
        for (int i = 0; i < properties.Length; i++)
        {
            var currentValue = properties[i].GetValue(entity);
            var originalValue = snapshot[i];
            if (!Equals(currentValue, originalValue))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Detects which specific properties have changed and returns a bit array where each bit corresponds to a property.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="entity">The entity instance.</param>
    /// <returns>A <see cref="BitArray"/> where true indicates the property at that index has changed.</returns>
    public BitArray DetectChangedProperties<T>(T entity) where T : class
    {
        if (!_snapshotService.TryGetSnapshot(entity, out var snapshot) || snapshot == null)
        {
            return new BitArray(0);
        }

        var type = typeof(T);
        var properties = GetProperties(type);
        var bitArray = new BitArray(properties.Length);
        for (int i = 0; i < properties.Length; i++)
        {
            var currentValue = properties[i].GetValue(entity);
            var originalValue = snapshot[i];
            if (!Equals(currentValue, originalValue))
            {
                bitArray[i] = true;
            }
        }
        return bitArray;
    }

    /// <summary>
    /// Gets the current values of all tracked properties for the entity.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="entity">The entity instance.</param>
    /// <returns>An array of current values in the same order as the snapshot.</returns>
    public object?[] GetCurrentValues<T>(T entity) where T : class
    {
        var type = typeof(T);
        var properties = GetProperties(type);
        var values = new object?[properties.Length];
        for (int i = 0; i < properties.Length; i++)
        {
            values[i] = properties[i].GetValue(entity);
        }
        return values;
    }

    private static PropertyInfo[] GetProperties(Type type)
    {
        // We'll reuse the same logic as SnapshotService; for simplicity we'll just fetch properties each time.
        // In a production scenario this should be cached.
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