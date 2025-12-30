# Creating a DbContext

A `StaticDbContext` represents a session with the database and provides `StaticSet<T>` properties for each entity.

## Defining a Context

Create a partial class that inherits from `StaticDbContext` and apply the `[StaticDbContext]` attribute with the database type.

```csharp
using SimpleORMDotNet;
using SimpleORMDotNet.Attributes;

[StaticDbContext(1)] // 1 = PostgreSQL, 0 = SQLite
public partial class AppDbContext : StaticDbContext
{
    public StaticSet<User> Users { get; }
}
```

**Important**: The context must be `partial` because the source generator will create a companion partial class that implements the properties and constructors.

## Database Type Values

SimpleORMDotNet supports **9 databases**:

| Type ID | Database | Protocol |
|---------|----------|----------|
| 0 | SQLite | Native VFS |
| 1 | PostgreSQL | Wire Protocol |
| 3 | Cassandra | CQL Binary |
| 4 | MongoDB | Wire Protocol |
| 5 | CouchDB | HTTP REST |
| 6 | SQL Server | TDS Protocol |
| 7 | MySQL | Wire Protocol |
| 8 | Elasticsearch | SQL API (HTTP) |
| 9 | Redis* | RESP2 Protocol |

\* **Redis**: Primary key operations only. See [Redis Guide](Redis-Guide) for limitations.

**See**: [Supported Databases](Supported-Databases) for detailed connection examples and capabilities.

## Constructors

The source generator automatically creates two constructors:

- `public AppDbContext(DbContextOptions options)`
- `public AppDbContext(string connectionString)`

You can use either constructor. The connection‑string constructor creates a `DbContextOptions` with the given connection string and the database type specified in the attribute.

## Example Usage

```csharp
// Using a connection string
string conn = "Host=localhost;Database=mydb;User=postgres;";
AppDbContext db = new AppDbContext(conn);

// Using DbContextOptions
var options = new DbContextOptionsBuilder()
    .UseConnectionString(conn)
    .UseDatabaseType(1)
    .Build();
AppDbContext db2 = new AppDbContext(options);
```

## Multiple Contexts

You can define multiple context classes in the same project, each pointing to a different database or schema. Each context must have its own `[StaticDbContext]` attribute.

## StaticSet Properties

Each entity you want to query must be exposed as a `StaticSet<T>` property. The property name determines the default table name (unless overridden by `[Table]`). The property is automatically initialized in the generated constructor.

```csharp
public StaticSet<User> Users { get; }
```

You can add multiple properties:

```csharp
public StaticSet<User> Users { get; }
public StaticSet<Post> Posts { get; }
public StaticSet<Comment> Comments { get; }
```

## Model Configuration (OnModelCreating)

The source generator automatically overrides the `OnModelCreating` method and calls any methods decorated with `[EntityModelBuilder]`. This allows you to use the fluent API to configure entities beyond what attributes can express.

Example:

```csharp
[StaticDbContext(1)]
public partial class AppDbContext : StaticDbContext
{
    public StaticSet<User> Users { get; }

    [EntityModelBuilder("Users")]
    public void ConfigureUser(EntityTypeBuilder<User> builder)
    {
        builder.Property(u => u.Name).HasMaxLength(100).IsRequired();
        builder.HasIndex(u => u.Email).IsUnique();
    }
}
```

The attribute's optional parameter can specify a custom table name and schema. If omitted, the default table name (the entity's class name) is used.

## Custom Configuration

If you need to perform custom initialization (e.g., seeding data), you can add a partial method `OnCreated` that will be called after the context is constructed (if you implement it in the generated part). Currently, the generator does not automatically provide this hook, but you can manually add a partial method and call it from the generated constructor (requires modifying the generator). For simplicity, you can override `SaveChangesAsync` or add your own methods in the hand‑written part of the context.