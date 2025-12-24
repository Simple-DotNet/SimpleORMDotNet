# Sample Applications

This directory contains several ready‑to‑run examples that demonstrate different usage patterns and advanced features of SimpleORMDotNet. Each sample is a self‑contained project that you can build and run immediately.

## Available Samples

| Sample | Description | Complexity | Database |
|--------|-------------|------------|----------|
| [Basic Console App](samples/BasicConsoleApp) | Simple CRUD operations with an in‑memory SQLite database. | Beginner | SQLite |
| [Web API with Dependency Injection](samples/WebApiWithDI) | ASP.NET Core Web API that uses SimpleORMDotNet with built‑in dependency injection. | Intermediate | PostgreSQL |
| [Complex Transactions](samples/ComplexTransactions) | Demonstrates multi‑entity transactions, rollback scenarios, and unit‑of‑work patterns. | Advanced | SQLite |
| [Custom Database Provider](samples/CustomProvider) | Shows how to implement and register a custom provider for a hypothetical database. | Intermediate | (In‑memory mock) |

## Running a Sample

1. Navigate to the sample’s directory:
   ```bash
   cd samples/BasicConsoleApp
   ```

2. Restore dependencies and build:
   ```bash
   dotnet restore
   dotnet build
   ```

3. Run the application:
   ```bash
   dotnet run
   ```

## Sample Details

### Basic Console App

This sample illustrates the most common operations:

- Defining an entity and a `StaticDbContext`
- Inserting, querying, updating, and deleting records
- Using raw SQL queries with `FromSqlInterpolatedAsync`
- Working with an in‑memory SQLite database (no setup required)

**Key takeaway:** How to get started with SimpleORMDotNet in a console application.

### Web API with Dependency Injection

A minimal ASP.NET Core Web API that uses SimpleORMDotNet as a scoped service. It demonstrates:

- Registering `StaticDbContext` in the DI container
- Using constructor injection in controllers
- Handling asynchronous database operations in HTTP endpoints
- Configuration via `appsettings.json`

**Key takeaway:** Integrating SimpleORMDotNet into a modern web application.

### Complex Transactions

This sample showcases advanced transaction management:

- Manual transaction control (`BeginTransactionAsync`, `CommitAsync`, `RollbackAsync`)
- Combining multiple entity updates in a single atomic transaction
- Simulating business‑logic failures and rolling back
- Using `ChangeTracker` to inspect pending changes

**Key takeaway:** How to ensure data consistency across multiple operations.

### Custom Database Provider

A step‑by‑step guide to implementing a pluggable database provider:

- Creating a class that implements `IDatabaseProvider`
- Building a mock `IDatabaseConnection` that logs all operations
- Registering the provider via `DatabaseProviderRegistry`
- Verifying that the custom provider is used instead of the built‑in one

**Key takeaway:** How to extend SimpleORMDotNet with support for a new database.

## Creating Your Own Sample

Feel free to add your own samples to this directory. Each sample should:

1. Be placed in its own subfolder under `samples/`.
2. Include a `.csproj` file that references the main SimpleORMDotNet project (use a relative path `../../SimpleORMDotNet/SimpleORMDotNet.csproj`).
3. Contain a `README.md` with a brief description and run instructions (optional).
4. Be kept simple and focused on a single technique or scenario.

## Contributing

If you have an idea for a new sample that demonstrates a useful pattern, please open a pull request. Ensure your sample compiles without errors and follows the project’s coding conventions.

## See Also

- [Complete App Demo](Complete-App-Demo.md) – a walkthrough of a more realistic application.
- [Basic CRUD](Basic-CRUD.md) – detailed explanation of CRUD operations.
- [Database Providers](Database-Providers.md) – how to write custom providers.