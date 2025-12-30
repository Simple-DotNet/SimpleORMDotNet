using System;
using System.Collections.Concurrent;

namespace SimpleORMDotNet.Core.Infrastructure;

/// <summary>
/// Captures and stores original property values of tracked entities for change detection.
/// AOT-safe: Uses source-generated property accessors instead of reflection.
/// </summary>
internal sealed class SnapshotService
{
    private readonly ConcurrentDictionary<object, object?[]> _snapshots = new();

    public object?[] CaptureSnapshot<T>(T entity) where T : class
    {
        var accessors = PropertyAccessorRegistry.Get<T>();
        var values = new object?[accessors.Length];
        for (int i = 0; i < accessors.Length; i++)
        {
            values[i] = accessors[i].Getter(entity);
        }
        _snapshots[entity] = values;
        return values;
    }

    public bool TryGetSnapshot(object entity, out object?[]? snapshot)
    {
        return _snapshots.TryGetValue(entity, out snapshot);
    }

    public void RemoveSnapshot(object entity)
    {
        _snapshots.TryRemove(entity, out _);
    }

    public string[] GetPropertyNames<T>() where T : class
    {
        var accessors = PropertyAccessorRegistry.Get<T>();
        var names = new string[accessors.Length];
        for (int i = 0; i < accessors.Length; i++)
        {
            names[i] = accessors[i].Name;
        }
        return names;
    }

    public void Clear()
    {
        _snapshots.Clear();
    }
}
