using System;
using System.Collections;
using System.Collections.Generic;

namespace SimpleORMDotNet.Core.Infrastructure;

/// <summary>
/// Compares current entity property values with previously captured snapshots to detect changes.
/// AOT-safe: Uses source-generated property accessors instead of reflection.
/// </summary>
internal sealed class ChangeDetector
{
    private readonly SnapshotService _snapshotService;

    public ChangeDetector(SnapshotService snapshotService)
    {
        _snapshotService = snapshotService ?? throw new ArgumentNullException(nameof(snapshotService));
    }

    public bool HasChanges<T>(T entity) where T : class
    {
        if (!_snapshotService.TryGetSnapshot(entity, out var snapshot) || snapshot == null)
            return false;

        var accessors = PropertyAccessorRegistry.Get<T>();
        for (int i = 0; i < accessors.Length; i++)
        {
            var currentValue = accessors[i].Getter(entity);
            var originalValue = snapshot[i];
            if (!Equals(currentValue, originalValue))
                return true;
        }
        return false;
    }

    public BitArray DetectChangedProperties<T>(T entity) where T : class
    {
        if (!_snapshotService.TryGetSnapshot(entity, out var snapshot) || snapshot == null)
            return new BitArray(0);

        var accessors = PropertyAccessorRegistry.Get<T>();
        var bitArray = new BitArray(accessors.Length);
        for (int i = 0; i < accessors.Length; i++)
        {
            var currentValue = accessors[i].Getter(entity);
            var originalValue = snapshot[i];
            if (!Equals(currentValue, originalValue))
                bitArray[i] = true;
        }
        return bitArray;
    }

    public object?[] GetCurrentValues<T>(T entity) where T : class
    {
        var accessors = PropertyAccessorRegistry.Get<T>();
        var values = new object?[accessors.Length];
        for (int i = 0; i < accessors.Length; i++)
        {
            values[i] = accessors[i].Getter(entity);
        }
        return values;
    }
}
