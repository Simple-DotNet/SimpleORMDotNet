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

SimpleORMDotNet currently does not support automatic relationship mapping (foreign keys). You can manually manage relationships using separate queries and properties.