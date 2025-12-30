using SimpleORMDotNet.Core;

namespace SimpleORMDotNet.Attributes;

[AttributeUsage(AttributeTargets.Class)]
public sealed class StaticDbContextAttribute : Attribute
{
    public DatabaseType DatabaseType { get; }
    public StaticDbContextAttribute(DatabaseType databaseType) => DatabaseType = databaseType;
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class PrimaryKeyAttribute : Attribute { }

[AttributeUsage(AttributeTargets.Class)]
public sealed class TableAttribute : Attribute
{
    public string Name { get; }
    public TableAttribute(string name) => Name = name;
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class ColumnAttribute : Attribute
{
    public string Name { get; }
    public ColumnAttribute(string name) => Name = name;
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class RequiredAttribute : Attribute { }

[AttributeUsage(AttributeTargets.Property)]
public sealed class MaxLengthAttribute : Attribute
{
    public int Length { get; }
    public MaxLengthAttribute(int length) => Length = length;
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class RangeAttribute : Attribute
{
    public double Minimum { get; }
    public double Maximum { get; }
    public RangeAttribute(double minimum, double maximum)
    {
        Minimum = minimum;
        Maximum = maximum;
    }
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class EmailAddressAttribute : Attribute { }

[AttributeUsage(AttributeTargets.Property)]
public sealed class RegularExpressionAttribute : Attribute
{
    public string Pattern { get; }
    public RegularExpressionAttribute(string pattern) => Pattern = pattern;
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class UniqueAttribute : Attribute { }

[AttributeUsage(AttributeTargets.Property)]
public sealed class IndexAttribute : Attribute
{
    public string Name { get; }
    public bool IsUnique { get; set; } = false;
    public IndexAttribute(string name) => Name = name;
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class ForeignKeyAttribute : Attribute
{
    public string Table { get; }
    public string Column { get; }
    public ForeignKeyAttribute(string table, string column)
    {
        Table = table;
        Column = column;
    }
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class CheckAttribute : Attribute
{
    public string Expression { get; }
    public CheckAttribute(string expression) => Expression = expression;
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class DefaultValueAttribute : Attribute
{
    public string Value { get; }
    public DefaultValueAttribute(string value) => Value = value;
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class OneToManyAttribute : Attribute
{
    public Type TargetType { get; }
    public OneToManyAttribute(Type targetType) => TargetType = targetType;
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class ManyToOneAttribute : Attribute
{
    public Type TargetType { get; }
    public ManyToOneAttribute(Type targetType) => TargetType = targetType;
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class OneToOneAttribute : Attribute
{
    public Type TargetType { get; }
    public OneToOneAttribute(Type targetType) => TargetType = targetType;
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class ManyToManyAttribute : Attribute
{
    public Type TargetType { get; }
    public string JoinTable { get; }
    public ManyToManyAttribute(Type targetType, string joinTable)
    {
        TargetType = targetType;
        JoinTable = joinTable;
    }
}

public enum DatabaseGeneratedOption
{
    None,
    Identity,
    Computed
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class DatabaseGeneratedAttribute : Attribute
{
    public DatabaseGeneratedOption Option { get; }
    public DatabaseGeneratedAttribute(DatabaseGeneratedOption option) => Option = option;
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class EncryptedAttribute : Attribute { }

[AttributeUsage(AttributeTargets.Property)]
public sealed class JsonColumnAttribute : Attribute { }

[AttributeUsage(AttributeTargets.Property)]
public sealed class TimestampAttribute : Attribute { }

/// <summary>
/// Indicates that a property should not be mapped to a database column.
/// Use this for computed properties, navigation properties, or any property
/// that should not be persisted to the database.
/// </summary>
/// <example>
/// <code>
/// public class User
/// {
///     [PrimaryKey]
///     public int Id { get; set; }
///
///     public string FirstName { get; set; } = "";
///     public string LastName { get; set; } = "";
///
///     [NotMapped]
///     public string FullName => $"{FirstName} {LastName}";
///
///     [NotMapped]
///     public int Age => DateTime.UtcNow.Year - BirthDate.Year;
/// }
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Property)]
public sealed class NotMappedAttribute : Attribute { }


[AttributeUsage(AttributeTargets.Class)]
public sealed class StatsAttribute : Attribute { }

[AttributeUsage(AttributeTargets.Class)]
public sealed class MigrationAttribute : Attribute
{
    public string Id { get; }
    public string? Description { get; set; }
    public MigrationAttribute(string id) => Id = id;
}
