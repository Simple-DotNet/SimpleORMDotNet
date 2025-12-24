# Raw Protocol Drivers

SimpleORMDotNet includes several **raw protocol drivers** that communicate directly with the database server without relying on external ADO.NET libraries (such as `Npgsql`, `System.Data.SqlClient`, or `MySql.Data`). These drivers are designed for Native AOT compatibility, minimal dependencies, and high performance.

## Why Raw Protocols?

- **AOT readiness** – No dynamic loading of external assemblies, which is essential for trimmed Native AOT deployments.
- **No external dependencies** – The ORM can be used without installing third‑party database client packages.
- **Performance** – Direct protocol handling can reduce overhead compared to generic ADO.NET wrappers.
- **Control** – Full control over connection pooling, error recovery, and protocol‑specific optimizations.

## Currently Implemented Raw Drivers

| Database | Class | Status | Notes |
|----------|-------|--------|-------|
| **PostgreSQL** | `PostgresConnection` | ✅ Production‑ready | Fully functional raw protocol driver supporting most PostgreSQL features. |
| **SQLite** | `SqliteConnection` | ✅ Production‑ready | Uses the built‑in SQLite engine (no external native library required). |
| **MySQL / Amazon Aurora** | `MySqlRawConnection` | ✅ Stub (optional provider available) | Basic raw protocol implementation; a fully‑featured ADO.NET provider is available as a separate package. |
| **Apache Cassandra** | `CassandraRawConnection` | ✅ Implemented (raw protocol) | Uses the Cassandra binary protocol; currently a placeholder. |
| **CouchDB** | `CouchRawConnection` | ✅ Implemented (HTTP client) | Communicates via HTTP/JSON; currently a placeholder. |
| **MongoDB** | `MongoRawConnection` | ✅ Implemented (raw protocol) | Uses the MongoDB wire protocol (BSON); currently a placeholder. |

## Using Raw Drivers

Raw drivers are automatically selected when you create a `StaticDbContext` with the corresponding database type and no custom provider is registered. For example:

```csharp
[StaticDbContext(7)] // 7 = MySQL
public partial class MyDbContext : StaticDbContext
{
    public StaticSet<Product> Products { get; }
}
```

When you instantiate `MyDbContext`, the `CreateConnectionAsync` method will call `MySqlRawConnection.OpenAsync` (or the registered provider if one exists).

## Extending a Raw Driver

If you need to add missing functionality to a raw driver, you have two options:

1. **Fork and modify the built‑in class** – Copy the source file (e.g., `MySqlRawConnection.cs`) into your project, adjust it, and register a custom provider that uses your modified version.

2. **Inherit from `AdoNetDatabaseConnection`** – If you prefer to use an existing ADO.NET driver but still want the benefits of the built‑in connection pooling and error handling, derive from `AdoNetDatabaseConnection` (see [Database Providers](Database-Providers.md)).

## Implementation Details

### PostgreSQL Raw Driver (`PostgresConnection`)

The PostgreSQL driver implements the frontend/backend protocol (version 3.0) and supports:
- Authentication (cleartext, MD5, SCRAM‑SHA‑256)
- Parameterized queries
- Binary data transfer
- Notifications (`LISTEN`/`NOTIFY`)
- Prepared statements

It is the most mature raw driver in the library and is used as the reference implementation.

### SQLite Built‑in Engine (`SqliteConnection`)

SQLite is embedded; no network protocol is needed. The driver uses the native SQLite engine compiled as part of the library (via `SQLitePCL.raw`). It supports:
- File‑based and in‑memory databases
- Transactions (BEGIN, COMMIT, ROLLBACK)
- Full‑text search (FTS5)
- User‑defined functions (scalar and aggregate)

### MySQL Raw Protocol (`MySqlRawConnection`)

The MySQL driver implements the basic handshake, authentication, and simple query flow. Currently it is a **stub** that demonstrates the protocol structure; you can extend it to support:
- Protocol version 10
- SSL/TLS encryption
- Prepared statements
- Bulk inserts
- Replication and load‑balancing features

For production use, consider installing the optional **`SimpleORMDotNet.Provider.MySql`** package, which provides a fully‑featured ADO.NET‑based driver via the popular `MySqlConnector` library.

### Cassandra Binary Protocol (`CassandraRawConnection`)

Cassandra uses a custom binary protocol over TCP. The stub includes:
- Frame encoding/decoding
- Basic `QUERY` and `EXECUTE` opcodes
- Consistency‑level handling

To make it production‑ready, you would need to add support for pagination, batches, lightweight transactions, and cluster discovery.

### CouchDB HTTP Client (`CouchRawConnection`)

CouchDB communicates via HTTP/JSON. The stub uses `HttpClient` to send requests and parse JSON responses. It currently supports:
- GET, POST, PUT, DELETE
- Basic authentication
- Simple document CRUD

Future work could include:
- View querying
- Changes feed
- Attachment handling
- Replication endpoints

## Performance Considerations

Raw drivers are generally faster than ADO.NET wrappers for simple operations because they avoid extra abstraction layers. However, they may lack some advanced features (e.g., distributed transactions, connection‑string builders) that ADO.NET provides.

For most applications, the built‑in PostgreSQL and SQLite drivers are sufficient. For MySQL, Cassandra, or CouchDB, you may want to use a custom ADO.NET‑based provider until the raw drivers are fully implemented.

## Contributing New Raw Drivers

If you wish to contribute a new raw driver:

1. Study the existing protocol specification (e.g., MongoDB wire protocol, Redis RESP, etc.).
2. Create a new class in the `SimpleORMDotNet/Core/Protocol/` folder.
3. Implement `IDatabaseConnection` (or inherit from `AdoNetDatabaseConnection` if using ADO.NET).
4. Add the driver to the switch statement in `StaticDbContext.CreateConnectionAsync`.
5. Update the [Supported Databases](readme.md#supported-databases) table and this documentation.

## See Also

- [Database Providers](Database-Providers.md) – how to plug in custom drivers.
- [Configuration](Configuration.md) – configuring connection settings for raw drivers.
- [API Reference](API-Reference.md) – detailed API documentation for `IDatabaseConnection` and related interfaces.