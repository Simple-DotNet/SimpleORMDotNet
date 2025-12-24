# Defining Entities

Entities are plain C# classes that represent database tables. SimpleORMDotNet uses attributes to map properties to columns.

## Example

```csharp
using SimpleORMDotNet.Attributes;

public class User
{
    [PrimaryKey]
    public int Id { get; set; }

    public string Name { get; set; } = "";

    [Column("email_address")]
    public string Email { get; set; } = "";

    public DateTime CreatedAt { get; set; }
}
```

## Attributes

- `[PrimaryKey]`: Marks a property as the primary key. The column name is the property name.
- `[Column("column_name")]`: Overrides the default column name. Useful when database column names differ from property names.
- `[Table("table_name")]`: Can be applied to the class to specify a custom table name. If omitted, the class name is used as the table name.
- `[Required]`: Indicates that the property cannot be null (applies validation).
- `[MaxLength(length)]`: Specifies the maximum length for string properties (validation).
- `[Range(minimum, maximum)]`: Specifies a numeric range for numeric properties (validation).
- `[EmailAddress]`: Validates that the string property contains a valid email format.
- `[RegularExpression(pattern)]`: Validates that the string property matches the given regular expression.
- `[Unique]`: Marks the column as having a unique constraint (may not be enforced by the ORM).
- `[Index("index_name")]`: Creates a database index on the column. Set `IsUnique` for unique indexes.
- `[ForeignKey("table", "column")]`: Specifies a foreign key relationship (not yet fully implemented).
- `[Check("expression")]`: Adds a SQL check constraint (not yet implemented).
- `[DefaultValue("value")]`: Specifies a default value for the column (not yet implemented).
- `[DatabaseGenerated(DatabaseGeneratedOption.Identity)]`: Indicates that the database generates the value (e.g., auto‑increment).
- `[Encrypted]`: Marks the column as encrypted (requires encryption support).
- `[JsonColumn]`: Indicates that the property stores JSON data (serialized/deserialized automatically).
- `[Timestamp]`: Used for concurrency tokens (row version).
- `[OneToMany(typeof(Target))]`, `[ManyToOne(typeof(Target))]`, `[OneToOne(typeof(Target))]`, `[ManyToMany(typeof(Target), "join_table")]`: Relationship attributes (ManyToOne, OneToMany, ManyToMany, and OneToOne are now implemented).

### Entity Model Builder

You can also use the `[EntityModelBuilder]` attribute to define custom entity configuration using the fluent API. This attribute is applied to a method within the `DbContext` class that receives an `EntityTypeBuilder<TEntity>` parameter. The source generator automatically calls these methods during `OnModelCreating`.

Example:

```csharp
public class MyDbContext : StaticDbContext
{
    [EntityModelBuilder("Users")]
    public void ConfigureUser(EntityTypeBuilder<User> builder)
    {
        builder.Property(u => u.Name).HasMaxLength(100).IsRequired();
        builder.HasIndex(u => u.Email).IsUnique();
    }
}
```

The attribute optionally accepts a custom table name and schema as a string argument. If omitted, the table name defaults to the entity's class name.

## Data Types

SimpleORMDotNet supports the following property types (mapped to appropriate database types):

- `int`, `long`, `short`, `byte`
- `float`, `double`, `decimal`
- `string`
- `bool`
- `DateTime`, `DateTimeOffset`
- `Guid`
- `byte[]` (for BLOB)

Nullable versions of these types are also supported (e.g., `int?`, `string?`).

## Example with Custom Table Name

```csharp
[Table("tbl_users")]
public class User
{
    [PrimaryKey]
    public int UserId { get; set; }

    public string Username { get; set; } = "";
}
```

## Inheritance

Entity classes can inherit from other classes, but only properties declared directly on the entity class are mapped. Base class properties are not automatically mapped (this is a limitation of the source generator). Consider using composition instead.

## Relationships

SimpleORMDotNet now supports relationship mapping via attributes. The source generator automatically adds relationship methods to the generated set class.

### Many‑to‑One

Add the `[ManyToOne(typeof(Target))]` attribute to a property (usually a foreign‑key property). The property will be ignored for column mapping; instead a query method is generated on the entity set.

Example:

```csharp
public class Order
{
    [PrimaryKey]
    public int Id { get; set; }

    [ManyToOne(typeof(Customer))]
    public int CustomerId { get; set; }
}
```

The generated `OrderSet_Generated` class will include a method:

```csharp
public async Task<Customer?> GetCustomerByCustomerIdAsync(int foreignKey, CancellationToken ct = default)
{
    return (await FromSqlRawAsync("SELECT * FROM Customer WHERE Id = @p0", new object?[] { foreignKey }, ct)).FirstOrDefault();
}
```

### One‑to‑Many

Add the `[OneToMany(typeof(Target))]` attribute to a navigation property (collection). This will generate a method that returns all related entities where the foreign key matches the current entity's primary key.

### One‑to‑One and Many‑to‑Many

- **Many‑to‑Many** is now implemented: the attribute `[ManyToMany(typeof(Target), "join_table")]` generates a join‑table query that returns all related entities. The join‑table name must be supplied as the second constructor argument.

- **One‑to‑One** is currently a placeholder: the generated method will need to be implemented manually. The attribute `[OneToOne(typeof(Target))]` is recognized, but the query logic is not yet provided.

### Note

- Relationship attributes are automatically marked as `IsIgnored`, meaning they are not mapped to columns.
- Foreign‑key properties must follow naming conventions (TargetEntity + "Id") or be explicitly defined with `[ForeignKey]`.