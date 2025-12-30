namespace SimpleORMDotNet.Core.Infrastructure;

public sealed class PropertyAccessor<T>
{
    public string Name { get; }
    public Func<T, object?> Getter { get; }
    public Action<T, object?> Setter { get; }
    public Type PropertyType { get; }

    public PropertyAccessor(string name, Func<T, object?> getter, Action<T, object?> setter, Type propertyType)
    {
        Name = name;
        Getter = getter;
        Setter = setter;
        PropertyType = propertyType;
    }
}

public static class PropertyAccessorRegistry
{
    private static readonly Dictionary<Type, object> _accessors = new();

    public static void Register<T>(PropertyAccessor<T>[] accessors) where T : class
    {
        _accessors[typeof(T)] = accessors;
    }

    public static PropertyAccessor<T>[] Get<T>() where T : class
    {
        return _accessors.TryGetValue(typeof(T), out var accessors)
            ? (PropertyAccessor<T>[])accessors
            : Array.Empty<PropertyAccessor<T>>();
    }
}
