# Supported Databases

SimpleORMDotNet supports **9 databases** with native protocol implementations - zero external dependencies required.

---

## Database Overview

| Database | Type ID | Status | Protocol | Lines of Code | Use Case |
|----------|---------|--------|----------|---------------|----------|
| SQLite | 0 | ✅ Production | Native VFS | ~600 | Embedded, local storage |
| PostgreSQL | 1 | ✅ Production | Wire Protocol | ~500 | General-purpose SQL |
| Cassandra | 3 | ✅ Complete | CQL Binary | ~400 | Wide-column NoSQL |
| MongoDB | 4 | ✅ Complete | Wire Protocol | ~450 | Document NoSQL |
| CouchDB | 5 | ✅ Complete | HTTP REST | ~300 | Document NoSQL, HTTP |
| SQL Server | 6 | ✅ Complete | TDS Protocol | ~550 | Enterprise SQL |
| MySQL | 7 | ✅ Complete | Wire Protocol | ~500 | General-purpose SQL |
| Elasticsearch | 8 | ✅ Complete | SQL API (HTTP) | ~430 | Full-text search, analytics |
| Redis | 9 | ✅ Complete* | RESP2 Protocol | ~500 | Key-value cache, sessions |

\* **Redis Limitation**: Primary key operations only (no complex WHERE queries, no JOINs)

---

## SQLite (Type 0)

### Status: ✅ Production Ready

### Overview
- **Protocol**: Native VFS (Virtual File System)
- **Features**: Full SQL support, embedded database, ACID transactions
- **Best For**: Desktop apps, mobile apps, embedded systems, local storage

### Connection String
```csharp
var options = new DbContextOptionsBuilder()
    .UseConnectionString("Data Source=myapp.db")
    .UseDatabaseType(0) // SQLite
    .Build();
```

### Example
```csharp
[StaticDbContext(0)] // SQLite
public partial class AppDbContext : StaticDbContext
{
    public StaticSet<User> Users { get; set; } = null!;
}

await using var db = new AppDbContext("Data Source=app.db");
db.Users.Add(new User { Name = "Alice" });
await db.SaveChangesAsync();
```

### Capabilities
- ✅ CRUD operations
- ✅ Transactions
- ✅ Complex queries (WHERE, ORDER BY, GROUP BY)
- ✅ Indexes
- ✅ Foreign keys
- ✅ Migrations

---

## PostgreSQL (Type 1)

### Status: ✅ Production Ready

### Overview
- **Protocol**: PostgreSQL Wire Protocol (native implementation)
- **Features**: Full SQL support, ACID transactions, advanced data types
- **Best For**: Web applications, microservices, general-purpose SQL

### Connection String
```csharp
var options = new DbContextOptionsBuilder()
    .UseConnectionString("Host=localhost;Database=mydb;User=postgres;Password=secret")
    .UseDatabaseType(1) // PostgreSQL
    .Build();
```

### Example
```csharp
[StaticDbContext(1)] // PostgreSQL
public partial class AppDbContext : StaticDbContext
{
    public StaticSet<Product> Products { get; set; } = null!;
}

await using var db = new AppDbContext("Host=localhost;Database=shop;User=postgres;Password=pass");
var products = await db.Products.Where(p => p.Price > 100).ToListAsync();
```

### Capabilities
- ✅ CRUD operations
- ✅ Transactions
- ✅ Complex queries
- ✅ Indexes and constraints
- ✅ Foreign keys and relationships
- ✅ Migrations

---

## Cassandra (Type 3)

### Status: ✅ Complete

### Overview
- **Protocol**: CQL Binary Protocol (native implementation)
- **Features**: Wide-column NoSQL, distributed, eventual consistency
- **Best For**: Time-series data, IoT, high-write workloads

### Connection String
```csharp
var options = new DbContextOptionsBuilder()
    .UseConnectionString("ContactPoints=localhost;Keyspace=mykeyspace")
    .UseDatabaseType(3) // Cassandra
    .Build();
```

### Example
```csharp
[StaticDbContext(3)] // Cassandra
public partial class AppDbContext : StaticDbContext
{
    public StaticSet<Metric> Metrics { get; set; } = null!;
}

await using var db = new AppDbContext("ContactPoints=localhost;Keyspace=monitoring");
db.Metrics.Add(new Metric { Id = Guid.NewGuid(), Timestamp = DateTime.UtcNow, Value = 42.5 });
await db.SaveChangesAsync();
```

### Capabilities
- ✅ CRUD operations
- ✅ Simple queries (WHERE on partition key)
- ✅ Time-series queries
- ⚠️ Limited transactions (lightweight transactions only)
- ⚠️ No JOINs (denormalize data)

---

## MongoDB (Type 4)

### Status: ✅ Complete

### Overview
- **Protocol**: MongoDB Wire Protocol (native implementation)
- **Features**: Document NoSQL, flexible schema, aggregation framework
- **Best For**: Content management, catalogs, flexible schemas

### Connection String
```csharp
var options = new DbContextOptionsBuilder()
    .UseConnectionString("mongodb://localhost:27017/mydb")
    .UseDatabaseType(4) // MongoDB
    .Build();
```

### Example
```csharp
[StaticDbContext(4)] // MongoDB
public partial class AppDbContext : StaticDbContext
{
    public StaticSet<Article> Articles { get; set; } = null!;
}

await using var db = new AppDbContext("mongodb://localhost:27017/blog");
var articles = await db.Articles.Where(a => a.Tags.Contains("csharp")).ToListAsync();
```

### Capabilities
- ✅ CRUD operations
- ✅ Simple queries
- ✅ Filtering and sorting
- ⚠️ Transactions (MongoDB 4.0+ with replica sets)
- ⚠️ No JOINs (use embedded documents)

---

## CouchDB (Type 5)

### Status: ✅ Complete

### Overview
- **Protocol**: HTTP REST API (native implementation)
- **Features**: Document NoSQL, replication, conflict resolution
- **Best For**: Offline-first apps, mobile sync, distributed systems

### Connection String
```csharp
var options = new DbContextOptionsBuilder()
    .UseConnectionString("http://admin:password@localhost:5984/mydb")
    .UseDatabaseType(5) // CouchDB
    .Build();
```

### Example
```csharp
[StaticDbContext(5)] // CouchDB
public partial class AppDbContext : StaticDbContext
{
    public StaticSet<Document> Documents { get; set; } = null!;
}

await using var db = new AppDbContext("http://admin:pass@localhost:5984/docs");
var doc = await db.Documents.FindAsync("doc-123");
```

### Capabilities
- ✅ CRUD operations
- ✅ Primary key lookups
- ⚠️ Limited querying (use views or Mango queries)
- ⚠️ No transactions (eventual consistency)

---

## SQL Server (Type 6)

### Status: ✅ Complete

### Overview
- **Protocol**: TDS (Tabular Data Stream) Protocol (native implementation)
- **Features**: Enterprise SQL, stored procedures, full-text search
- **Best For**: Enterprise applications, Azure deployments, Windows environments

### Connection String
```csharp
var options = new DbContextOptionsBuilder()
    .UseConnectionString("Server=localhost;Database=mydb;User Id=sa;Password=Pass123")
    .UseDatabaseType(6) // SQL Server
    .Build();
```

### Example
```csharp
[StaticDbContext(6)] // SQL Server
public partial class AppDbContext : StaticDbContext
{
    public StaticSet<Customer> Customers { get; set; } = null!;
}

await using var db = new AppDbContext("Server=localhost;Database=sales;User Id=sa;Password=Pass123");
var customers = await db.Customers.Where(c => c.Region == "West").ToListAsync();
```

### Capabilities
- ✅ CRUD operations
- ✅ Transactions
- ✅ Complex queries
- ✅ Stored procedures (via raw SQL)
- ✅ Indexes and constraints

---

## MySQL (Type 7)

### Status: ✅ Complete

### Overview
- **Protocol**: MySQL Wire Protocol (native implementation)
- **Features**: Open-source SQL, replication, partitioning
- **Best For**: Web applications, LAMP stack, open-source projects

### Connection String
```csharp
var options = new DbContextOptionsBuilder()
    .UseConnectionString("Server=localhost;Database=mydb;User=root;Password=pass")
    .UseDatabaseType(7) // MySQL
    .Build();
```

### Example
```csharp
[StaticDbContext(7)] // MySQL
public partial class AppDbContext : StaticDbContext
{
    public StaticSet<Order> Orders { get; set; } = null!;
}

await using var db = new AppDbContext("Server=localhost;Database=ecommerce;User=root;Password=pass");
var orders = await db.Orders.Where(o => o.Total > 1000).ToListAsync();
```

### Capabilities
- ✅ CRUD operations
- ✅ Transactions
- ✅ Complex queries
- ✅ Indexes and foreign keys
- ✅ Migrations

---

## Elasticsearch (Type 8)

### Status: ✅ Complete

### Overview
- **Protocol**: SQL API over HTTP REST (native implementation)
- **Features**: Full-text search, analytics, aggregations, distributed
- **Best For**: Search engines, log analytics, real-time dashboards
- **Requires**: Elasticsearch 6.3+ (SQL API support)

### Connection String
```csharp
var options = new DbContextOptionsBuilder()
    .UseConnectionString("http://localhost:9200")
    .UseDatabaseType(8) // Elasticsearch
    .Build();
```

### Example
```csharp
[StaticDbContext(8)] // Elasticsearch
public partial class AppDbContext : StaticDbContext
{
    public StaticSet<LogEntry> Logs { get; set; } = null!;
}

await using var db = new AppDbContext("http://localhost:9200");
var errors = await db.Logs.Where(log => log.Level == "ERROR").ToListAsync();
```

### Capabilities
- ✅ CRUD operations
- ✅ Full-text search (via SQL)
- ✅ Filtering and sorting
- ✅ Aggregations (via raw SQL)
- ⚠️ No transactions (eventually consistent)
- ⚠️ Requires SQL API (Elasticsearch 6.3+)

**See**: [Elasticsearch Guide](Elasticsearch-Guide) for detailed usage

---

## Redis (Type 9)

### Status: ✅ Complete (with limitations)

### Overview
- **Protocol**: RESP2 (REdis Serialization Protocol) (native implementation)
- **Features**: Key-value cache, in-memory, pub/sub, TTL
- **Best For**: Caching, sessions, rate limiting, real-time metrics
- **Architectural Limitation**: **Primary key operations only**

### Connection String
```csharp
var options = new DbContextOptionsBuilder()
    .UseConnectionString("localhost:6379")
    .UseDatabaseType(9) // Redis
    .Build();
```

### Example
```csharp
[StaticDbContext(9)] // Redis
public partial class AppDbContext : StaticDbContext
{
    public StaticSet<Session> Sessions { get; set; } = null!;
}

await using var db = new AppDbContext("localhost:6379");

// ✅ Supported: FindAsync (primary key lookup)
var session = await db.Sessions.FindAsync("session-123");

// ✅ Supported: Add, Update, Remove
db.Sessions.Add(new Session { Id = "session-456", UserId = 789 });
await db.SaveChangesAsync();

// ❌ NOT Supported: Complex queries
// var users = await db.Sessions.Where(s => s.UserId == 789).ToListAsync(); // WILL FAIL
```

### Capabilities
- ✅ Primary key CRUD (FindAsync, Add, Update, Remove)
- ✅ Fast in-memory storage
- ✅ TTL support (via connection string: `localhost:6379?ttl=3600`)
- ❌ **No WHERE queries** (would require O(N) SCAN)
- ❌ **No JOINs**
- ❌ **No aggregations**
- ❌ **No sorting** (except by insertion order)

**See**: [Redis Guide](Redis-Guide) for detailed limitations and workarounds

---

## Comparison Matrix

| Feature | SQLite | PostgreSQL | MySQL | SQL Server | Cassandra | MongoDB | CouchDB | Elasticsearch | Redis |
|---------|--------|------------|-------|------------|-----------|---------|---------|---------------|-------|
| **CRUD** | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅* |
| **Transactions** | ✅ | ✅ | ✅ | ✅ | ⚠️ | ⚠️ | ❌ | ❌ | ❌ |
| **Complex WHERE** | ✅ | ✅ | ✅ | ✅ | ⚠️ | ✅ | ⚠️ | ✅ | ❌ |
| **JOINs** | ✅ | ✅ | ✅ | ✅ | ❌ | ❌ | ❌ | ⚠️ | ❌ |
| **Aggregations** | ✅ | ✅ | ✅ | ✅ | ⚠️ | ✅ | ⚠️ | ✅ | ❌ |
| **Full-text Search** | ⚠️ | ✅ | ✅ | ✅ | ❌ | ✅ | ⚠️ | ✅ | ❌ |
| **Migrations** | ✅ | ✅ | ✅ | ✅ | ⚠️ | ⚠️ | ❌ | ⚠️ | ❌ |
| **AOT Compatible** | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| **Zero Dependencies** | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |

**Legend**: ✅ Full support | ⚠️ Partial support | ❌ Not supported | * Primary key only

---

## Databases NOT Supported

### Oracle
**Reason**: Licensing restrictions prevent native protocol implementation. Use Entity Framework Core with Oracle.EntityFrameworkCore provider instead.

### Snowflake
**Reason**: Too complex for zero-dependency implementation (requires JWT auth ~300 lines + Apache Arrow format ~500 lines = ~1,300 total lines). Use Entity Framework Core with Snowflake.Data provider instead.

**See**: [SNOWFLAKE-NOT-SUPPORTED.md](../SNOWFLAKE-NOT-SUPPORTED.md) for full analysis

---

## Choosing the Right Database

### For Traditional SQL Applications
- **General-purpose**: PostgreSQL (type 1) or MySQL (type 7)
- **Enterprise/Windows**: SQL Server (type 6)
- **Embedded/Local**: SQLite (type 0)

### For NoSQL Applications
- **Document storage**: MongoDB (type 4) or CouchDB (type 5)
- **Time-series/IoT**: Cassandra (type 3)
- **Search/Analytics**: Elasticsearch (type 8)
- **Caching/Sessions**: Redis (type 9)

### For Hybrid Use Cases
- **Web app with caching**: PostgreSQL (primary) + Redis (cache)
- **E-commerce with search**: MySQL (products) + Elasticsearch (search)
- **Mobile offline-first**: SQLite (local) + CouchDB (sync)

---

## Performance Characteristics

| Database | Read Speed | Write Speed | Scalability | Consistency |
|----------|------------|-------------|-------------|-------------|
| SQLite | ⚡⚡⚡ | ⚡⚡ | Single-node | Strong |
| PostgreSQL | ⚡⚡⚡ | ⚡⚡⚡ | Vertical | Strong |
| MySQL | ⚡⚡⚡ | ⚡⚡⚡ | Vertical | Strong |
| SQL Server | ⚡⚡⚡ | ⚡⚡⚡ | Vertical | Strong |
| Cassandra | ⚡⚡ | ⚡⚡⚡⚡ | Horizontal | Eventual |
| MongoDB | ⚡⚡⚡ | ⚡⚡⚡ | Horizontal | Tunable |
| CouchDB | ⚡⚡ | ⚡⚡ | Horizontal | Eventual |
| Elasticsearch | ⚡⚡⚡⚡ | ⚡⚡ | Horizontal | Eventual |
| Redis | ⚡⚡⚡⚡⚡ | ⚡⚡⚡⚡⚡ | Horizontal | Strong |

---

## Next Steps

- [Configuration](Configuration) - Connection strings and options for each database
- [Database-Specific Features](Database-Features) - Unique capabilities per database
- [Elasticsearch Guide](Elasticsearch-Guide) - Full-text search integration
- [Redis Guide](Redis-Guide) - Caching with limitations
- [Performance](Performance) - Benchmarks and optimization tips

---

*Last Updated: 2025-12-30*
