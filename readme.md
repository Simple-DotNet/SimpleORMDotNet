# SimpleORMDotNet

A high-performance, dependency-free ORM for .NET 10+, specifically designed for Native AOT.

## Features

- **Built-in Drivers**: No need for Npgsql or Microsoft.Data.Sqlite.
- **Source Generated**: Zero reflection at runtime.
- **AOT Ready**: Fully compatible with Native AOT trimming.
- **Thread-Safe**: Integrated connection pooling.
- **Simple API**: Use attributes to define your data model.
- **Fluent Configuration**: Use EntityModelBuilder attribute for advanced entity configuration.

## Supported Databases

| Database | Type ID | Status | Use Case |
|----------|---------|--------|----------|
| SQLite   | 0       | ✅ Implemented | Embedded, local storage |
| PostgreSQL | 1     | ✅ Implemented | General-purpose SQL |
| Cassandra| 3       | ✅ Implemented | Wide-column NoSQL |
| MongoDB  | 4       | ✅ Implemented | Document NoSQL |
| CouchDB  | 5       | ✅ Implemented | Document NoSQL, HTTP |
| SQL Server | 6 | ✅ Implemented | Enterprise SQL |
| MySQL | 7 | ✅ Implemented | General-purpose SQL |
| Elasticsearch | 8 | ✅ Implemented | Full-text search, analytics |
| Redis | 9 | ✅ Implemented* | Key-value cache, sessions |

*Redis supports primary key operations only (FindAsync, Add, Update, Remove). Complex WHERE queries are not supported due to its key-value architecture.

All database protocols are implemented natively with **zero external dependencies**.

## Installation

Add the SimpleORMDotNet project to your solution and reference it from your application project. The source generator is automatically included.

If you plan to use PostgreSQL or SQLite, ensure you have the appropriate native drivers installed (not required for SQLite as it uses built-in engine).

## Quick Start

### 1. Define your Entity

```csharp
using SimpleORMDotNet.Attributes;

public class User
{
    [PrimaryKey]
    public int Id { get; set; }
    public string Name { get; set; } = "";
}
```

### 2. Define your Context

```csharp
using SimpleORMDotNet;
using SimpleORMDotNet.Attributes;

[StaticDbContext(1)] // 1 = Postgres, 0 = Sqlite
public partial class AppDbContext : StaticDbContext
{
    public StaticSet<User> Users { get; }
}
```

### 3. Usage

```csharp
string connectionString = "Host=localhost;Database=mydb;User=postgres;";
AppDbContext db = new AppDbContext(connectionString);

// Add a user
db.Users.Add(new User { Name = "Alice" });
await db.SaveChangesAsync();

// Query users
List<User> users = await db.Users.ToListAsync();

// Raw SQL
List<User> bob = await db.Users.FromSqlInterpolatedAsync($"SELECT * FROM Users WHERE Name = {"Bob"}");
```

## Documentation

See the [Wiki](/wiki/Home.md) for detailed documentation.
