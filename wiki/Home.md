# SimpleORMDotNet Wiki

Welcome to the **SimpleORMDotNet** wiki! A high-performance, zero-dependency ORM for .NET 10+ with Native AOT support and 9 built-in database drivers.

---

## 🚀 Key Features

- **Zero External Dependencies**: No Npgsql, no MySqlConnector, no MongoDB.Driver - all protocols implemented natively
- **9 Built-in Databases**: SQLite, PostgreSQL, MySQL, SQL Server, Cassandra, MongoDB, CouchDB, Elasticsearch, Redis
- **100% Native AOT Compatible**: Full trimming support, no reflection at runtime
- **Source Generated**: All mapping and SQL generation happens at compile-time
- **Thread-Safe**: Integrated connection pooling with auto-detection and metrics
- **Modern C#**: Uses latest .NET 10 features, nullable reference types, async/await

---

## 📚 Documentation

### Getting Started
1. [Installation](Installation) - Add to your project
2. [Quick Start](Quick-Start) - Your first SimpleORM app in 5 minutes
3. [Defining Entities](Defining-Entities) - Entity classes and attributes
4. [Creating a DbContext](Creating-a-DbContext) - Set up your database context
5. [Configuration](Configuration) - Connection strings and options

### Core Concepts
- [Basic CRUD Operations](Basic-CRUD) - Create, Read, Update, Delete
- [Querying Data](Querying-Data) - LINQ queries and filtering
- [Raw SQL Queries](Raw-SQL-Queries) - Execute raw SQL when needed
- [Transactions](Transactions) - Managing database transactions
- [Change Tracking](Change-Tracking) - How SimpleORM tracks entity changes
- [Connection Pooling](Connection-Pooling) - Auto-tuning and metrics

### Database Support
- [Supported Databases](Supported-Databases) - All 9 databases with examples
- [Database-Specific Features](Database-Features) - Unique capabilities per database
- [Elasticsearch Guide](Elasticsearch-Guide) - Full-text search integration
- [Redis Guide](Redis-Guide) - Key-value caching with limitations

### Advanced Topics
- [Migrations](Migrations) - Database schema versioning
- [Relationships](Relationships) - Foreign keys and navigation properties
- [Seeding Data](Seeding-Data) - Populate initial data
- [Performance](Performance) - Optimization tips and benchmarks
- [Native AOT](Native-AOT) - Publishing AOT-compiled applications

### Developer Experience
- [DX Attributes](DX-Attributes) - Connection pooling, soft delete, auditing
- [Bulk Operations](Bulk-Operations) - AddRange, RemoveRange, UpdateRange
- [Connection Pool Metrics](Pool-Metrics) - Monitor pool health

### Reference
- [API Reference](API-Reference) - Complete API documentation
- [Attribute Reference](Attribute-Reference) - All available attributes
- [Error Messages](Error-Messages) - Common errors and solutions
- [FAQ](FAQ) - Frequently asked questions

### Examples
- [Sample Applications](Sample-Applications) - Complete example projects
- [Complete App Demo](Complete-App-Demo) - Full CRUD application walkthrough
- [Migration Examples](Migration-Examples) - Real-world migration scenarios

---

## 🗄️ Supported Databases (9)

| Database | Status | Use Case |
|----------|--------|----------|
| SQLite | ✅ Production | Embedded, local storage |
| PostgreSQL | ✅ Production | General-purpose SQL |
| MySQL | ✅ Production | General-purpose SQL |
| SQL Server | ✅ Complete | Enterprise SQL |
| Cassandra | ✅ Complete | Wide-column NoSQL |
| MongoDB | ✅ Complete | Document NoSQL |
| CouchDB | ✅ Complete | Document NoSQL, HTTP |
| Elasticsearch | ✅ Complete | Full-text search, analytics |
| Redis | ✅ Complete* | Key-value cache, sessions |

*Redis: Primary key operations only (see [Redis Guide](Redis-Guide))

---

## ⚡ Quick Example

```csharp
using SimpleORMDotNet;
using SimpleORMDotNet.Attributes;

// 1. Define your entity
public class User
{
    [PrimaryKey]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = "";

    public string Email { get; set; } = "";
}

// 2. Create your DbContext
[StaticDbContext(1)] // 1 = PostgreSQL
public partial class AppDbContext : StaticDbContext
{
    public StaticSet<User> Users { get; set; } = null!;
}

// 3. Use it!
var options = new DbContextOptionsBuilder()
    .UseConnectionString("Host=localhost;Database=mydb;User=postgres")
    .UseDatabaseType(1) // PostgreSQL
    .Build();

await using var db = new AppDbContext(options);

// Create
db.Users.Add(new User { Id = 1, Name = "Alice", Email = "alice@example.com" });
await db.SaveChangesAsync();

// Read
var users = await db.Users.Where(u => u.Name.Contains("Alice")).ToListAsync();

// Update
users[0].Email = "newemail@example.com";
await db.SaveChangesAsync();

// Delete
db.Users.Remove(users[0]);
await db.SaveChangesAsync();
```

---

## 🎯 Why SimpleORMDotNet?

### vs Entity Framework Core
- ✅ **Zero dependencies** (EF Core: 20+ NuGet packages)
- ✅ **True AOT support** (EF Core: Limited AOT)
- ✅ **9 native databases** (EF Core: Requires provider packages)
- ✅ **~2,000 lines** of protocol code (EF Core: Millions of lines)
- ⚠️ Trade-off: Fewer features (no complex migrations, no lazy loading)

### vs Dapper
- ✅ **Type-safe LINQ queries** (Dapper: Raw SQL strings)
- ✅ **Change tracking** (Dapper: Manual updates)
- ✅ **Source generated** (Dapper: Reflection)
- ✅ **Built-in migrations** (Dapper: Manual schema management)
- ⚠️ Trade-off: Less control over SQL

### When to Use SimpleORMDotNet
- ✅ Building AOT-compiled applications
- ✅ Want zero external dependencies
- ✅ Need multiple databases without provider packages
- ✅ Prefer compile-time safety over runtime flexibility
- ✅ Building microservices, CLI tools, or embedded apps

### When NOT to Use
- ❌ Need complex inheritance hierarchies
- ❌ Require lazy loading or change tracking proxies
- ❌ Need database-specific advanced features (spatial types, arrays, etc.)
- ❌ Using Snowflake or Oracle (not supported)

---

## 📖 Architecture

```
SimpleORMDotNet/
├── Core/                      # Core infrastructure
│   ├── StaticDbContext.cs     # Base context class
│   ├── StaticSet.cs           # Dataset abstraction
│   ├── DatabaseTypes.cs       # Database enum
│   ├── Infrastructure/        # Change tracking, pooling
│   ├── Protocol/              # Native database protocols
│   └── Migrations/            # Migration system
├── Attributes/                # Attribute definitions
│   ├── EntityAttributes.cs    # PrimaryKey, Required, etc.
│   └── DXAttributes.cs        # ConnectionPool, SoftDelete, etc.
└── Generator/                 # Roslyn source generator
    ├── GeneratorEntry.cs      # Main generator
    ├── SourceEmitter.cs       # Code generation
    └── Models/                # Generator models
```

---

## 🤝 Contributing

See [Contributing Guidelines](Contributing) for information on:
- Setting up development environment
- Running tests
- Submitting pull requests
- Code style guidelines

---

## 📄 License

Apache 2.0 - See [LICENSE](../LICENSE) for details

---

## 🔗 Links

- [GitHub Repository](https://github.com/Simple-DotNet/SimpleORMDotNet)
- [Project Website](https://simpledotnet.com/)

---

**Version**: 1.0.0 | **Last Updated**: 2025-12-30 | **.NET**: 10+
