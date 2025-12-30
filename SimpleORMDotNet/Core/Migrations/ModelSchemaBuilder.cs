using SimpleORMDotNet.Core.Infrastructure;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace SimpleORMDotNet.Core.Migrations;

/// <summary>
/// Builds model schema from entity types using PropertyAccessor registry.
/// AOT-safe - uses source-generated property accessors instead of reflection.
/// Note: Uses reflection on PropertyAccessor objects (not entities) to extract metadata.
/// </summary>
internal static class ModelSchemaBuilder
{
    /// <summary>
    /// Builds model schema from registered entity types.
    /// </summary>
    public static ModelSchema Build<TContext>(DatabaseType dbType) where TContext : StaticDbContext
    {
        var schema = new ModelSchema();

        // Get all StaticSet<T> properties from context using registered property accessors
        var contextAccessors = PropertyAccessorRegistry.Get<TContext>();

        foreach (var accessor in contextAccessors)
        {
            // Check if property is StaticSet<T>
            if (accessor.PropertyType.IsGenericType &&
                accessor.PropertyType.GetGenericTypeDefinition().Name.Contains("StaticSet"))
            {
                var entityType = accessor.PropertyType.GetGenericArguments()[0];
                var table = BuildTableSchema(entityType, dbType);
                schema.Tables.Add(table);
            }
        }

        return schema;
    }

    private static ModelTableSchema BuildTableSchema(Type entityType, DatabaseType dbType)
    {
        var table = new ModelTableSchema
        {
            Name = entityType.Name
        };

        // Get property accessors for entity type
        try
        {
            var accessorMethod = typeof(PropertyAccessorRegistry)
                .GetMethod(nameof(PropertyAccessorRegistry.Get))!
                .MakeGenericMethod(entityType);

            var accessors = accessorMethod.Invoke(null, null) as Array;

            if (accessors != null)
            {
                foreach (var accessor in accessors)
                {
                    var column = BuildColumnSchema(accessor, dbType);
                    if (column != null && !column.Name.Contains("Navigation")) // Skip navigation properties
                    {
                        table.Columns.Add(column);
                    }
                }
            }
        }
        catch
        {
            // If property accessors not registered yet, fall back to basic schema
            // This can happen if context hasn't been instantiated yet
        }

        return table;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Reflecting on PropertyAccessor metadata, not entity types")]
    private static ModelColumnSchema? BuildColumnSchema(object accessor, DatabaseType dbType)
    {
        // Access PropertyAccessor<T> properties via reflection (on accessor object, not entity)
        var nameProperty = accessor.GetType().GetProperty("Name");
        var propertyTypeProperty = accessor.GetType().GetProperty("PropertyType");

        if (nameProperty == null || propertyTypeProperty == null)
        {
            return null;
        }

        var name = nameProperty.GetValue(accessor) as string;
        var propertyType = propertyTypeProperty.GetValue(accessor) as Type;

        if (name == null || propertyType == null)
        {
            return null;
        }

        var column = new ModelColumnSchema
        {
            Name = name,
            DataType = GetClrTypeName(propertyType),
            IsNullable = IsNullableType(propertyType),
            IsPrimaryKey = name == "Id", // Convention: Id is primary key
        };

        return column;
    }

    private static string GetClrTypeName(Type type)
    {
        // Handle nullable types
        var underlyingType = Nullable.GetUnderlyingType(type) ?? type;

        return Type.GetTypeCode(underlyingType) switch
        {
            TypeCode.Int32 => "int",
            TypeCode.Int64 => "long",
            TypeCode.Int16 => "short",
            TypeCode.Byte => "byte",
            TypeCode.Boolean => "bool",
            TypeCode.Single => "float",
            TypeCode.Double => "double",
            TypeCode.Decimal => "decimal",
            TypeCode.String => "string",
            TypeCode.DateTime => "datetime",
            _ => underlyingType == typeof(Guid) ? "guid" :
                 underlyingType == typeof(byte[]) ? "byte[]" :
                 "string"
        };
    }

    private static bool IsNullableType(Type type)
    {
        if (!type.IsValueType)
        {
            return true; // Reference types are nullable (unless using nullable reference types)
        }

        return Nullable.GetUnderlyingType(type) != null;
    }
}
