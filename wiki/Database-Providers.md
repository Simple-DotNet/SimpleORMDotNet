# Database Providers

SimpleORMDotNet supports a pluggable provider architecture that allows you to integrate custom database drivers or replace the built‑in implementations. This is especially useful for databases that are not yet officially supported or for specialized connection requirements.

## Overview

The provider system is built around two core components:

1. **`IDatabaseProvider` interface** – defines the contract that a provider must implement.
2. **`DatabaseProviderRegistry`** – a static registry that maps a `DatabaseType` to a provider instance.

When a `StaticDbContext` needs to open a connection, it first queries the registry for a provider that can handle the requested database type. If a provider is found, it is used to create the connection; otherwise, the built‑in fallback implementations are used.

## Creating a Custom Provider

To create a custom provider, implement the `IDatabaseProvider` interface:

```csharp
using SimpleORMDotNet.Core;
using SimpleORMDotNet.Core.Infrastructure;
using SimpleORMDotNet.Core.Protocol;
using System.Threading;
using System.Threading.Tasks;

public class MyCustomProvider : IDatabaseProvider
{
    public bool CanHandle(DatabaseType type)
    {
        // Return true for the database type(s) you support
        return type == DatabaseType.MySql; // example
    }

    public async Task<IDatabaseConnection> CreateConnectionAsync(
        ConnectionSettings settings,
        CancellationToken cancellationToken)
    {
        // Create and open a connection using your own logic
        var connection = new MyCustomConnection(settings);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }
}
```

Your provider can wrap an existing ADO.NET driver, a raw protocol implementation, or any other communication layer as long as it fulfills the `IDatabaseConnection` contract.

## Using the AdoNetDatabaseConnection Base Class

For providers that are based on ADO.NET (System.Data), you can inherit from the convenient abstract class `AdoNetDatabaseConnection`. This class already handles connection pooling, error recovery, and command execution.

```csharp
using SimpleORMDotNet.Core.Infrastructure;
using SimpleORMDotNet.Core.Protocol;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;

public class MyAdoNetProvider : AdoNetDatabaseConnection
{
    public MyAdoNetProvider(ConnectionSettings settings)
        : base(settings)
    {
    }

    protected override DbConnection CreateDbConnection()
    {
        // Return a concrete DbConnection (e.g., SqlConnection, NpgsqlConnection, etc.)
        return new MySql.Data.MySqlClient.MySqlConnection(ConnectionString);
    }

    protected override DbCommand CreateDbCommand(string sql, DbConnection connection)
    {
        return new MySql.Data.MySqlClient.MySqlCommand(sql, (MySql.Data.MySqlClient.MySqlConnection)connection);
    }
}
```

Then implement a provider that creates instances of your connection class:

```csharp
public class MySqlAdoNetProvider : IDatabaseProvider
{
    public bool CanHandle(DatabaseType type) => type == DatabaseType.MySql;

    public Task<IDatabaseConnection> CreateConnectionAsync(
        ConnectionSettings settings,
        CancellationToken cancellationToken)
    {
        var connection = new MyAdoNetProvider(settings);
        // The base class already opens the connection asynchronously
        return Task.FromResult<IDatabaseConnection>(connection);
    }
}
```

## Registering a Provider

Providers must be registered before any `StaticDbContext` attempts to open a connection. Registration is performed via the static `DatabaseProviderRegistry` class, typically during application startup:

```csharp
using SimpleORMDotNet.Core;
using SimpleORMDotNet.Core.Infrastructure;

// Register your provider for a specific database type
DatabaseProviderRegistry.Register(DatabaseType.MySql, new MySqlAdoNetProvider());

// You can also replace the built‑in provider for a given type
DatabaseProviderRegistry.Register(DatabaseType.SqlServer, new CustomSqlServerProvider());
```

Registration is global and affects all contexts that use the same database type. If you need to unregister a provider (for example, in unit tests), call `Unregister`:

```csharp
bool removed = DatabaseProviderRegistry.Unregister(DatabaseType.MySql);
```

## Available Optional Provider Packages

The following optional provider packages are available as separate NuGet‑style packages. They provide full ADO.NET‑based support for the respective databases, including SSL/TLS, prepared statements, bulk inserts, and other advanced features.

| Package | Database | NuGet ID | Description |
|---------|----------|----------|-------------|
| SQL Server Provider | Microsoft SQL Server, Azure SQL | `SimpleORMDotNet.Provider.SqlServer` | Uses `System.Data.SqlClient`. |
| Oracle Provider | Oracle Database | `SimpleORMDotNet.Provider.Oracle` | Uses `Oracle.ManagedDataAccess`. |
| MySQL Provider | MySQL, Amazon Aurora | `SimpleORMDotNet.Provider.MySql` | Uses `MySqlConnector`. |

To use a provider, add a reference to the corresponding package and ensure the provider assembly is loaded (registration happens automatically). The provider will take precedence over the built‑in raw driver.

## Fallback Behavior

If no provider is registered for a given database type, `StaticDbContext` falls back to its built‑in switch statement, which contains default implementations for each supported database. The built‑in implementations are:

- **SQLite** – raw file‑based engine
- **PostgreSQL** – raw protocol driver
- **Oracle** – ADO.NET wrapper (available as optional provider)
- **Cassandra** – raw protocol driver (implemented)
- **MongoDB** – raw BSON protocol (implemented)
- **CouchDB** – HTTP client (implemented)
- **SQL Server** – ADO.NET wrapper (available as optional provider)
- **MySQL** – raw protocol driver (implemented)

By providing a custom provider, you can override any of these defaults.

## Example: Wrapping a Third‑Party Driver

Suppose you want to use the official `Npgsql` driver for PostgreSQL instead of the built‑in raw driver. You can create a simple wrapper:

```csharp
public class NpgsqlProvider : IDatabaseProvider
{
    public bool CanHandle(DatabaseType type) => type == DatabaseType.Postgres;

    public async Task<IDatabaseConnection> CreateConnectionAsync(
        ConnectionSettings settings,
        CancellationToken cancellationToken)
    {
        var connection = new Npgsql.NpgsqlConnection(ConnectionStringParser.ToConnectionString(settings));
        await connection.OpenAsync(cancellationToken);
        return new AdoNetDatabaseConnectionWrapper(connection); // hypothetical wrapper
    }
}
```

Then register it:

```csharp
DatabaseProviderRegistry.Register(DatabaseType.Postgres, new NpgsqlProvider());
```

Now all PostgreSQL contexts will use `Npgsql` instead of the built‑in driver.

## Best Practices

- **Thread safety** – Provider instances should be thread‑safe, as they may be called concurrently from multiple contexts.
- **Lifetime** – Providers are typically singletons; avoid creating a new instance for every connection.
- **Error handling** – Ensure your provider properly disposes of resources and reports errors through the `IDatabaseConnection` interface.
- **Testing** – Use the `DatabaseProviderRegistry.Clear()` method in test teardown to avoid leaking providers across tests.

## See Also

- [Raw Protocol Drivers](Raw-Protocol-Drivers.md) – details about the built‑in raw protocol implementations.
- [Configuration](Configuration.md) – how to configure database connections.
- [Creating a DbContext](Creating-a-DbContext.md) – how to define a context that uses a custom provider.