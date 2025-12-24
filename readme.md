# SimpleORMDotNet

A high-performance, dependency-free ORM for .NET 10+, specifically designed for Native AOT.

## Features

- **Built-in Drivers**: No need for Npgsql or Microsoft.Data.Sqlite.
- **Source Generated**: Zero reflection at runtime.
- **AOT Ready**: Fully compatible with Native AOT trimming.
- **Thread-Safe**: Integrated connection pooling.
- **Simple API**: Use attributes to define your data model.

## Supported Databases

| Database | Type ID | Status |
|----------|---------|--------|
| SQLite   | 0       | ✅ Implemented |
| PostgreSQL | 1     | ✅ Implemented (basic) |
| Oracle   | 2       | 🚧 Planned |
| Cassandra| 3       | 🚧 Planned |
| MongoDB  | 4       | 🚧 Planned |
| CouchDB  | 5       | 🚧 Planned |
| Azure SQL / SQL Server | 6 | 🚧 Planned |
| Amazon Aurora / MySQL | 7 | 🚧 Planned |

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
