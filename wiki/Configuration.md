# Configuration and Options

SimpleORMDotNet uses a fluent `DbContextOptionsBuilder` to configure your database connection.

## Using the Builder

```csharp
DbContextOptions options = new DbContextOptionsBuilder()
    .UseConnectionString("Host=localhost;Database=mydb;User=postgres;")
    .UseDatabaseType(1) // 1 = Postgres
    .EnableCaching(true)
    .Build();

AppDbContext db = new AppDbContext(options);
```

## Detailed Configuration (Manual Fields)

You can also specify connection details individually:

```csharp
var options = new DbContextOptionsBuilder()
    .UseHost("localhost")
    .UsePort(5432)
    .UseDatabase("mydb")
    .UseUser("postgres")
    .UsePassword("secret")
    .UseDatabaseType(1)
    .Build();
```

## Resilience and Retries

Automatic reconnection is built-in. You can configure the retry policy:

```csharp
var options = new DbContextOptionsBuilder()
    .UseConnectionString(...)
    .ConfigureRetries(maxAttempts: 5, delay: TimeSpan.FromSeconds(5))
    .Build();
```

## Events and Monitoring

Use `DatabaseEvents` to monitor your database activity:

```csharp
DatabaseEvents.ConnectionOpening += (s, e) => {
    Console.WriteLine("Connecting to database...");
};

DatabaseEvents.ConnectionOpened += (s, e) => {
    Console.WriteLine($"Connection opened in {e.Duration.TotalMilliseconds}ms");
};

DatabaseEvents.ConnectionClosing += (s, e) => {
    Console.WriteLine("Closing connection...");
};

DatabaseEvents.ConnectionClosed += (s, e) => {
    Console.WriteLine("Connection closed.");
};

DatabaseEvents.QueryExecuted += (s, e) => {
    Console.WriteLine($"SQL: {e.Sql} took {e.Duration.TotalMilliseconds}ms");
};

DatabaseEvents.ConnectionError += (s, e) => {
    Console.WriteLine($"Error: {e.Exception.Message}");
};

DatabaseEvents.Log += (s, e) => {
    string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
    Console.WriteLine($"[{timestamp}] [{e.Level}] {e.Message}");
    if (e.Exception != null) Console.WriteLine(e.Exception);
};
```

## Logging and Observability

SimpleORMDotNet provides a built-in logging system through the `DatabaseEvents.Log` event. This allows you to integrate with any logging framework (Serilog, NLog, ILogger, etc.) without the library depending on them.

### Log Levels

- **Debug**: Internal operations like pool renting/returning, handshakes.
- **Information**: High-level events like queries, transactions, and connection lifecycle.
- **Warning**: Non-critical issues like retry attempts or unhealthy connection detection.
- **Error**: Operation failures.
- **Critical**: Unrecoverable failures like pool exhaustion or exhausted retries.

### Integration Example (ILogger)

```csharp
DatabaseEvents.Log += (s, e) => {
    switch (e.Level) {
        case LogLevel.Debug: logger.LogDebug(e.Exception, e.Message); break;
        case LogLevel.Information: logger.LogInformation(e.Exception, e.Message); break;
        case LogLevel.Warning: logger.LogWarning(e.Exception, e.Message); break;
        case LogLevel.Error: logger.LogError(e.Exception, e.Message); break;
        case LogLevel.Critical: logger.LogCritical(e.Exception, e.Message); break;
    }
};
```

## Connection Properties

The `IDatabaseConnection` interface (and `StaticDbContext` in a limited way) provides properties to check the connection state:

- **IsConnected**: Returns `true` if the connection is active.
- **DatabaseName**: The name of the database currently connected to.
- **ServerVersion**: The version/type of the database server.

## Available Options

- **UseConnectionString(string)**: Sets the connection string for the database.
- **UseHost(string)**: Sets the host address.
- **UsePort(int)**: Sets the port number.
- **UseUser(string)**: Sets the username.
- **UsePassword(string)**: Sets the password.
- **UseDatabase(string)**: Sets the database/file name.
- **UseDatabaseType(int)**: Sets the database dialect.
- **EnableCaching(bool)**: Enables or disables the L1 entity cache (default is true).
- **ConfigureRetries(int, TimeSpan)**: Configures the automatic reconnection policy.

## Database Types

SimpleORMDotNet supports **9 databases** with native protocol implementations:

| Type ID | Database | Status | Protocol | Default Port |
|---------|----------|--------|----------|--------------|
| 0 | SQLite | ✅ Production | Native VFS | N/A (file-based) |
| 1 | PostgreSQL | ✅ Production | Wire Protocol | 5432 |
| 3 | Cassandra | ✅ Complete | CQL Binary | 9042 |
| 4 | MongoDB | ✅ Complete | Wire Protocol | 27017 |
| 5 | CouchDB | ✅ Complete | HTTP REST | 5984 |
| 6 | SQL Server | ✅ Complete | TDS Protocol | 1433 |
| 7 | MySQL | ✅ Complete | Wire Protocol | 3306 |
| 8 | Elasticsearch | ✅ Complete | SQL API (HTTP) | 9200 |
| 9 | Redis | ✅ Complete* | RESP2 Protocol | 6379 |

\* **Redis**: Primary key operations only. See [Redis Guide](Redis-Guide) for limitations.

**See**: [Supported Databases](Supported-Databases) for detailed capabilities and connection examples.
