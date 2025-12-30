# Redis Guide

Complete guide to using Redis (Type 9) with SimpleORMDotNet for caching, sessions, and key-value storage.

---

## ⚠️ Important: Architectural Limitations

**Redis is a key-value store, not a relational database.** SimpleORMDotNet provides Redis support for caching and simple CRUD operations, but with significant limitations:

- ✅ **Supported**: `FindAsync` (primary key lookup), `Add`, `Update`, `Remove`
- ❌ **NOT Supported**: Complex `WHERE` queries, `JOINs`, aggregations, sorting (except by insertion order)

**Use Redis for**: Caching, sessions, rate limiting, real-time metrics, simple key-value storage

**Do NOT use Redis for**: Complex queries, relational data, reporting, analytics

---

## Overview

**Redis** (REmote DIctionary Server) is an in-memory key-value data store. SimpleORMDotNet implements native support using the RESP2 (REdis Serialization Protocol).

### Key Features
- ✅ Ultra-fast in-memory storage (microsecond latency)
- ✅ Native RESP2 protocol (zero dependencies)
- ✅ 100% AOT-compatible
- ✅ TTL (time-to-live) support
- ✅ Atomic operations
- ⚠️ **Primary key operations only**

### Requirements
- Redis 2.0+ (RESP2 protocol support)
- TCP connection

---

## Quick Start

### 1. Connection String

```csharp
// Basic connection
var options = new DbContextOptionsBuilder()
    .UseConnectionString("localhost:6379")
    .UseDatabaseType(9) // Redis
    .Build();

// With authentication
var options = new DbContextOptionsBuilder()
    .UseConnectionString("localhost:6379?password=secret")
    .UseDatabaseType(9)
    .Build();

// With database selection (Redis has 16 databases by default)
var options = new DbContextOptionsBuilder()
    .UseConnectionString("localhost:6379?database=2")
    .UseDatabaseType(9)
    .Build();

// With TTL (all keys expire after 3600 seconds)
var options = new DbContextOptionsBuilder()
    .UseConnectionString("localhost:6379?ttl=3600")
    .UseDatabaseType(9)
    .Build();
```

### 2. Define Entities

```csharp
using SimpleORMDotNet.Attributes;

public class Session
{
    [PrimaryKey]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public int UserId { get; set; }

    public string UserName { get; set; } = "";

    public DateTime CreatedAt { get; set; }

    public DateTime ExpiresAt { get; set; }
}
```

### 3. Create DbContext

```csharp
[StaticDbContext(9)] // Redis
public partial class CacheDbContext : StaticDbContext
{
    public StaticSet<Session> Sessions { get; set; } = null!;
}
```

### 4. Basic Usage (Supported Operations)

```csharp
await using var db = new CacheDbContext("localhost:6379");

// ✅ Create (SET key value)
var session = new Session
{
    Id = "session-123",
    UserId = 42,
    UserName = "Alice",
    CreatedAt = DateTime.UtcNow,
    ExpiresAt = DateTime.UtcNow.AddHours(1)
};
db.Sessions.Add(session);
await db.SaveChangesAsync();

// ✅ Read by primary key (GET key)
var retrieved = await db.Sessions.FindAsync("session-123");
if (retrieved != null)
{
    Console.WriteLine($"User: {retrieved.UserName}");
}

// ✅ Update (SET key new_value)
if (retrieved != null)
{
    retrieved.ExpiresAt = DateTime.UtcNow.AddHours(2);
    await db.SaveChangesAsync();
}

// ✅ Delete (DEL key)
if (retrieved != null)
{
    db.Sessions.Remove(retrieved);
    await db.SaveChangesAsync();
}
```

---

## How It Works

### Key-Value Storage Model

Redis stores entities as JSON strings with keys in the format:

```
{tablename}:{primary_key_value}
```

Example:
```csharp
// Entity
new Session { Id = "session-123", UserId = 42, UserName = "Alice" }

// Redis key
sessions:session-123

// Redis value (JSON)
{"Id":"session-123","UserId":42,"UserName":"Alice","CreatedAt":"2025-12-30T10:00:00Z","ExpiresAt":"2025-12-30T11:00:00Z"}
```

### RESP2 Protocol

SimpleORMDotNet uses Redis's native RESP2 (REdis Serialization Protocol):

```
*3\r\n$3\r\nSET\r\n$16\r\nsessions:session-123\r\n$100\r\n{...json...}\r\n
```

This means **zero dependencies** on StackExchange.Redis or other libraries.

---

## Supported Operations

### FindAsync (Primary Key Lookup)

```csharp
// ✅ Translates to: GET sessions:session-123
var session = await db.Sessions.FindAsync("session-123");
```

**Performance**: O(1) - Ultra-fast (microseconds)

### Add (Create)

```csharp
// ✅ Translates to: SET sessions:session-123 "{...json...}"
db.Sessions.Add(new Session { Id = "session-123", UserId = 42 });
await db.SaveChangesAsync();
```

**Performance**: O(1)

### Update

```csharp
// ✅ Translates to: SET sessions:session-123 "{...json...}"
var session = await db.Sessions.FindAsync("session-123");
session.UserId = 99;
await db.SaveChangesAsync();
```

**Performance**: O(1)

### Remove (Delete)

```csharp
// ✅ Translates to: DEL sessions:session-123
var session = await db.Sessions.FindAsync("session-123");
db.Sessions.Remove(session);
await db.SaveChangesAsync();
```

**Performance**: O(1)

### AddRange (Bulk Add)

```csharp
// ✅ Translates to: MSET sessions:1 "{...}" sessions:2 "{...}" ...
var sessions = new List<Session> { ... };
db.Sessions.AddRange(sessions);
await db.SaveChangesAsync();
```

**Performance**: O(N) but pipelined

---

## Unsupported Operations

### ❌ WHERE Queries

```csharp
// ❌ This will FAIL at runtime
var userSessions = await db.Sessions
    .Where(s => s.UserId == 42)
    .ToListAsync();
```

**Why**: Redis has no secondary indexes. This would require scanning all keys (SCAN + GET for each key = O(N) operation).

**Workaround**: Use a separate index structure (see "Workarounds" section below).

### ❌ OrderBy / Sorting

```csharp
// ❌ This will FAIL
var sorted = await db.Sessions
    .OrderBy(s => s.CreatedAt)
    .ToListAsync();
```

**Why**: Redis keys are unordered.

**Workaround**: Use Redis sorted sets (ZADD/ZRANGE) with raw commands.

### ❌ Count / Aggregations

```csharp
// ❌ This will FAIL
int count = await db.Sessions.CountAsync();
```

**Why**: Requires scanning all keys.

**Workaround**: Maintain a separate counter (INCR/DECR commands).

### ❌ JOINs

```csharp
// ❌ Redis has no relational capabilities
var joined = db.Sessions.Join(db.Users, ...);
```

**Workaround**: Store denormalized data or make multiple queries.

---

## Workarounds for Limitations

### Workaround 1: Secondary Indexes (Manual)

Store separate keys for indexing:

```csharp
// Primary data
db.Sessions.Add(new Session { Id = "session-123", UserId = 42 });
await db.SaveChangesAsync();

// Manual index: user_sessions:{userId} -> set of session IDs
// (Requires raw Redis commands, outside SimpleORM scope)
await rawRedisClient.SAddAsync("user_sessions:42", "session-123");

// Query by user ID
var sessionIds = await rawRedisClient.SMembersAsync("user_sessions:42");
foreach (var id in sessionIds)
{
    var session = await db.Sessions.FindAsync(id);
}
```

### Workaround 2: Counting

Maintain a separate counter:

```csharp
// Increment counter on add
db.Sessions.Add(session);
await db.SaveChangesAsync();
await rawRedisClient.IncrAsync("sessions:count");

// Get count
var count = await rawRedisClient.GetAsync("sessions:count");
```

### Workaround 3: Use Redis for Cache, SQL for Queries

**Best Practice**: Use Redis as a cache layer on top of a SQL database:

```csharp
// Try cache first (Redis)
var session = await cacheDb.Sessions.FindAsync("session-123");
if (session == null)
{
    // Cache miss: query SQL database
    session = await sqlDb.Sessions.FindAsync("session-123");
    if (session != null)
    {
        // Store in cache
        cacheDb.Sessions.Add(session);
        await cacheDb.SaveChangesAsync();
    }
}
```

---

## Real-World Examples

### Example 1: User Sessions

```csharp
public class Session
{
    [PrimaryKey]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public int UserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime LastAccessedAt { get; set; }
    public Dictionary<string, string> Data { get; set; } = new();
}

[StaticDbContext(9)]
public partial class SessionDbContext : StaticDbContext
{
    public StaticSet<Session> Sessions { get; set; } = null!;
}

// Usage
await using var db = new SessionDbContext("localhost:6379?ttl=3600"); // 1 hour TTL

// Login: create session
var session = new Session
{
    Id = Guid.NewGuid().ToString(),
    UserId = userId,
    CreatedAt = DateTime.UtcNow,
    LastAccessedAt = DateTime.UtcNow
};
db.Sessions.Add(session);
await db.SaveChangesAsync();

// Validate session
var retrieved = await db.Sessions.FindAsync(sessionId);
if (retrieved != null && retrieved.LastAccessedAt > DateTime.UtcNow.AddMinutes(-30))
{
    // Session valid
    retrieved.LastAccessedAt = DateTime.UtcNow;
    await db.SaveChangesAsync();
}

// Logout: delete session
if (retrieved != null)
{
    db.Sessions.Remove(retrieved);
    await db.SaveChangesAsync();
}
```

### Example 2: Rate Limiting

```csharp
public class RateLimit
{
    [PrimaryKey]
    public string Key { get; set; } = ""; // e.g., "ratelimit:user:42:2025-12-30-10"

    public int Count { get; set; }
    public DateTime WindowStart { get; set; }
}

[StaticDbContext(9)]
public partial class RateLimitDbContext : StaticDbContext
{
    public StaticSet<RateLimit> RateLimits { get; set; } = null!;
}

// Usage
await using var db = new RateLimitDbContext("localhost:6379?ttl=60"); // 60 second window

var key = $"ratelimit:user:{userId}:{DateTime.UtcNow:yyyy-MM-dd-HH-mm}";
var rateLimit = await db.RateLimits.FindAsync(key);

if (rateLimit == null)
{
    // First request in window
    rateLimit = new RateLimit
    {
        Key = key,
        Count = 1,
        WindowStart = DateTime.UtcNow
    };
    db.RateLimits.Add(rateLimit);
}
else if (rateLimit.Count >= 100)
{
    // Rate limit exceeded
    throw new Exception("Rate limit exceeded");
}
else
{
    // Increment count
    rateLimit.Count++;
}

await db.SaveChangesAsync();
```

### Example 3: Cache-Aside Pattern

```csharp
public class Product
{
    [PrimaryKey]
    public int Id { get; set; }

    public string Name { get; set; } = "";
    public decimal Price { get; set; }
}

// Two contexts: Redis (cache) + PostgreSQL (source of truth)
[StaticDbContext(9)]
public partial class CacheDbContext : StaticDbContext
{
    public StaticSet<Product> Products { get; set; } = null!;
}

[StaticDbContext(1)]
public partial class SqlDbContext : StaticDbContext
{
    public StaticSet<Product> Products { get; set; } = null!;
}

// Cache-aside implementation
public async Task<Product?> GetProductAsync(int productId)
{
    // 1. Try cache first
    var cached = await cacheDb.Products.FindAsync(productId.ToString());
    if (cached != null)
    {
        return cached; // Cache hit
    }

    // 2. Cache miss: query database
    var product = await sqlDb.Products.FindAsync(productId.ToString());
    if (product == null)
    {
        return null; // Not found
    }

    // 3. Store in cache for next time
    cacheDb.Products.Add(product);
    await cacheDb.SaveChangesAsync();

    return product;
}

// Invalidate cache on update
public async Task UpdateProductAsync(Product product)
{
    // Update database
    await sqlDb.SaveChangesAsync();

    // Invalidate cache
    var cached = await cacheDb.Products.FindAsync(product.Id.ToString());
    if (cached != null)
    {
        cacheDb.Products.Remove(cached);
        await cacheDb.SaveChangesAsync();
    }
}
```

---

## TTL (Time-To-Live)

Redis supports automatic key expiration:

```csharp
// Set TTL via connection string (applies to all keys)
var db = new CacheDbContext("localhost:6379?ttl=3600"); // 1 hour

// All keys created will expire after 3600 seconds
db.Sessions.Add(session);
await db.SaveChangesAsync();

// After 1 hour, the key is automatically deleted
```

**Use Cases**:
- Session expiration
- Temporary tokens
- Rate limiting windows
- Cache invalidation

---

## Performance Characteristics

### Latency
- **GET (FindAsync)**: < 1ms (in-memory)
- **SET (Add/Update)**: < 1ms (in-memory)
- **DEL (Remove)**: < 1ms (in-memory)
- **MSET (AddRange)**: ~1ms for 100 keys (pipelined)

### Throughput
- **Single instance**: 100,000+ operations/second
- **Clustered**: Millions of operations/second

### Memory Usage
- **Rule of thumb**: 1 million small keys ~100 MB RAM
- **Entity size**: JSON overhead ~10-20% vs raw data

---

## Limitations Summary

| Operation | Supported? | Redis Command | Complexity |
|-----------|------------|---------------|------------|
| FindAsync | ✅ | GET | O(1) |
| Add | ✅ | SET | O(1) |
| Update | ✅ | SET | O(1) |
| Remove | ✅ | DEL | O(1) |
| AddRange | ✅ | MSET | O(N) |
| RemoveRange | ✅ | DEL (multiple) | O(N) |
| ToListAsync | ❌ | SCAN + MGET | O(N) - Not implemented |
| Where() | ❌ | SCAN + filter | O(N) - Not implemented |
| OrderBy() | ❌ | N/A | Not possible |
| Count() | ❌ | DBSIZE | Not implemented |
| Joins | ❌ | N/A | Not possible |
| Aggregations | ❌ | N/A | Not possible |
| Transactions | ⚠️ | MULTI/EXEC | Not implemented |

---

## Best Practices

### 1. ✅ Use Redis for Cache, Not Primary Storage

```csharp
// ✅ Good: Redis as cache
var product = await cacheDb.Products.FindAsync(id);
if (product == null)
{
    product = await sqlDb.Products.FindAsync(id); // Fallback to SQL
    cacheDb.Products.Add(product);
    await cacheDb.SaveChangesAsync();
}

// ❌ Bad: Redis as primary storage (data loss on restart if not configured for persistence)
```

### 2. ✅ Use TTL for Automatic Cleanup

```csharp
// ✅ Good: TTL prevents memory bloat
var db = new CacheDbContext("localhost:6379?ttl=3600");

// ❌ Bad: No TTL = memory leak
var db = new CacheDbContext("localhost:6379");
```

### 3. ✅ Use Consistent Key Format

```csharp
// ✅ Good: Predictable key format
new Session { Id = "session-abc123" } // Key: sessions:session-abc123

// ⚠️ Avoid: Keys with special characters
new Session { Id = "session:abc:123" } // Key: sessions:session:abc:123 (confusing)
```

### 4. ✅ Monitor Memory Usage

```bash
# Check memory usage
redis-cli INFO memory

# Get key count
redis-cli DBSIZE

# Find large keys
redis-cli --bigkeys
```

### 5. ✅ Use Connection Pooling

SimpleORMDotNet automatically pools Redis connections:

```csharp
// Connection pooling is automatic
var db1 = new CacheDbContext("localhost:6379");
var db2 = new CacheDbContext("localhost:6379"); // Reuses connection pool
```

---

## Troubleshooting

### Error: "Connection refused"
**Solution**: Ensure Redis is running (`redis-server`) and port 6379 is open.

### Error: "NOAUTH Authentication required"
**Solution**: Provide password in connection string: `localhost:6379?password=secret`

### Error: "OOM command not allowed when used memory > maxmemory"
**Solution**: Increase Redis `maxmemory` or configure eviction policy:
```bash
redis-cli CONFIG SET maxmemory 2gb
redis-cli CONFIG SET maxmemory-policy allkeys-lru
```

### Keys Not Expiring
**Solution**: Ensure TTL is set in connection string: `localhost:6379?ttl=3600`

### Slow Performance
**Possible causes**:
- Network latency (use local Redis or Redis Cluster)
- Large entity size (minimize JSON payload)
- Too many round trips (use AddRange instead of individual Add calls)

---

## Advanced: Raw Redis Commands

For advanced Redis features, use a raw Redis client alongside SimpleORM:

```csharp
using StackExchange.Redis; // Optional external library

var redis = ConnectionMultiplexer.Connect("localhost:6379");
var db = redis.GetDatabase();

// Use Redis native data structures
await db.SetAddAsync("user:42:friends", "user:99"); // Set
await db.SortedSetAddAsync("leaderboard", "player1", 1000); // Sorted set
await db.StringIncrementAsync("page:views"); // Counter
await db.PublishAsync("notifications", "New message"); // Pub/Sub
```

---

## Comparison: Redis vs SQL

| Feature | Redis | SQL (PostgreSQL/MySQL) |
|---------|-------|------------------------|
| **Latency** | < 1ms | 5-50ms |
| **Throughput** | 100K+ ops/sec | 10K ops/sec |
| **Data Model** | Key-value | Relational |
| **Queries** | Primary key only | Complex WHERE, JOIN, aggregate |
| **Transactions** | Limited (MULTI/EXEC) | Full ACID |
| **Durability** | Optional (RDB/AOF) | Always durable |
| **Use Case** | Cache, sessions, real-time | Primary storage, complex queries |

**Recommendation**: Use both! Redis for caching, SQL for primary storage.

---

## Next Steps

- [Supported Databases](Supported-Databases) - All 9 databases overview
- [Configuration](Configuration) - Connection options
- [Elasticsearch Guide](Elasticsearch-Guide) - Another non-relational database
- [Connection Pooling](Connection-Pooling) - Auto-tuning and metrics

---

## Resources

- [Redis Documentation](https://redis.io/docs/)
- [RESP Protocol Specification](https://redis.io/docs/reference/protocol-spec/)
- [Redis Best Practices](https://redis.io/docs/manual/patterns/)

---

*Last Updated: 2025-12-30*
