using SimpleORMDotNet.Core;
using SimpleORMDotNet.Core.Infrastructure;

namespace CustomProvider;

/// <summary>
/// Example custom database provider for Redis.
/// Demonstrates how to implement IDatabaseProvider for any database.
/// </summary>
public sealed class RedisProvider : IDatabaseProvider
{
    public bool CanHandle(DatabaseType type) => (int)type == 99; // Custom type

    public async Task<IDatabaseConnection> CreateConnectionAsync(ConnectionSettings settings, CancellationToken cancellationToken)
    {
        // In real implementation, this would create actual Redis connection
        // For demo purposes, we'll throw with instructions

        throw new NotImplementedException(
            "Redis provider demonstration.\n\n" +
            "To implement a real provider:\n" +
            "1. Implement IDatabaseConnection interface\n" +
            "2. Create connection to your database\n" +
            "3. Implement ExecuteNonQueryAsync, ExecuteReaderAsync\n" +
            "4. Handle transactions if supported\n\n" +
            "Example implementation:\n" +
            "  return new RedisConnection(settings.ConnectionString);\n\n" +
            "Register with:\n" +
            "  DatabaseProviderRegistry.Register((DatabaseType)99, new RedisProvider());");
    }
}

/// <summary>
/// Registration helper for Redis provider.
/// Call RedisProviderRegistration.Register() before creating DbContext.
/// </summary>
public static class RedisProviderRegistration
{
    private static bool _registered = false;

    public static void Register()
    {
        if (_registered) return;

        DatabaseProviderRegistry.Register((DatabaseType)99, new RedisProvider());
        _registered = true;
    }
}

/// <summary>
/// Example custom connection implementation.
/// In real code, this would wrap your database client.
/// </summary>
internal sealed class RedisConnection : IDatabaseConnection
{
    private readonly string _connectionString;

    public RedisConnection(string connectionString)
    {
        _connectionString = connectionString;
    }

    public bool IsConnected => false; // Demo only

    public string DatabaseName => "Redis";

    public string ServerVersion => "7.0";

    public Task ExecuteNonQueryAsync(string sql, object?[] parameters, CancellationToken ct)
    {
        // In real implementation: execute Redis command
        // Example: await _redis.ExecuteAsync(sql, parameters);
        throw new NotImplementedException("Redis command execution not implemented in demo");
    }

    public Task<IDataReader> ExecuteReaderAsync(string sql, object?[] parameters, CancellationToken ct)
    {
        // In real implementation: execute query and return reader
        throw new NotImplementedException("Redis query execution not implemented in demo");
    }

    public Task BeginTransactionAsync(CancellationToken ct)
    {
        // Redis supports MULTI/EXEC transactions
        return Task.CompletedTask;
    }

    public Task CommitAsync(CancellationToken ct)
    {
        // Execute EXEC command
        return Task.CompletedTask;
    }

    public Task RollbackAsync(CancellationToken ct)
    {
        // Execute DISCARD command
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        // Cleanup connection
    }

    public ValueTask DisposeAsync()
    {
        Dispose();
        return ValueTask.CompletedTask;
    }
}
