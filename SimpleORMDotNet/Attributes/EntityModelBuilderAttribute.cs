using System;

namespace SimpleORMDotNet.Attributes;

/// <summary>
/// Applied to a method that configures an entity using the fluent API.
/// The method must have a single parameter of type <see cref="EntityTypeBuilder{TEntity}"/> where TEntity is the entity type being configured.
/// </summary>
[AttributeUsage(AttributeTargets.Method, Inherited = false, AllowMultiple = false)]
public sealed class EntityModelBuilderAttribute : Attribute
{
    /// <summary>
    /// Optional custom table name. If not provided, the entity's class name is used.
    /// </summary>
    public string? TableName { get; }

    /// <summary>
    /// Optional schema name.
    /// </summary>
    public string? Schema { get; set; }

    /// <summary>
    /// Initializes a new instance with a custom table name.
    /// </summary>
    /// <param name="tableName">The name of the database table.</param>
    public EntityModelBuilderAttribute(string tableName)
    {
        TableName = tableName;
    }

    /// <summary>
    /// Initializes a new instance with default table name.
    /// </summary>
    public EntityModelBuilderAttribute()
    {
    }
}