using System.Collections.Concurrent;
using SimpleORMDotNet.Core.Events;

namespace SimpleORMDotNet.Core.Infrastructure;

internal sealed class ConnectionPool : IDisposable
{
    private readonly Func<CancellationToken, Task<IDatabaseConnection>> _connectionFactory;
    private readonly ConcurrentStack<IDatabaseConnection> _idleConnections = new();
    private readonly SemaphoreSlim _poolLimit;
    private readonly int _maxPoolSize;
    private readonly int _maxRetryAttempts;
    private readonly TimeSpan _retryDelay;
    private bool _disposed;

    public ConnectionPool(Func<CancellationToken, Task<IDatabaseConnection>> connectionFactory, int maxPoolSize = 20, int maxRetryAttempts = 3, TimeSpan? retryDelay = null)
    {
        _connectionFactory = connectionFactory;
        _maxPoolSize = maxPoolSize;
        _poolLimit = new SemaphoreSlim(maxPoolSize, maxPoolSize);
        _maxRetryAttempts = maxRetryAttempts;
        _retryDelay = retryDelay ?? TimeSpan.FromSeconds(2);
    }

    public async Task<IDatabaseConnection> RentAsync(CancellationToken ct)
    {
        DatabaseEvents.OnLog(LogLevel.Debug, "Renting connection from pool...");
        await _poolLimit.WaitAsync(ct);

        while (_idleConnections.TryPop(out IDatabaseConnection? connection))
        {
            if (await IsConnectionHealthy(connection, ct))
            {
                DatabaseEvents.OnLog(LogLevel.Debug, "Rented idle connection from pool.");
                return connection;
            }
            else
            {
                DatabaseEvents.OnLog(LogLevel.Warning, "Found unhealthy idle connection. Disposing and creating new.");
                await connection.DisposeAsync();
            }
        }

        try
        {
            IDatabaseConnection newConn = await CreateWithRetryAsync(ct);
            DatabaseEvents.OnLog(LogLevel.Debug, "Rented new connection.");
            return newConn;
        }
        catch
        {
            _poolLimit.Release();
            throw;
        }
    }

    private async Task<IDatabaseConnection> CreateWithRetryAsync(CancellationToken ct)
    {
        int attempts = 0;
        while (true)
        {
            try
            {
                return await _connectionFactory(ct);
            }
            catch (Exception ex)
            {
                attempts++;
                DatabaseEvents.OnConnectionError(ex);
                if (attempts >= _maxRetryAttempts) 
                {
                    DatabaseEvents.OnLog(LogLevel.Critical, $"Failed to create connection after {attempts} attempts.");
                    throw;
                }
                DatabaseEvents.OnLog(LogLevel.Warning, $"Connection attempt {attempts} failed. Retrying in {_retryDelay.TotalSeconds}s...");
                await Task.Delay(_retryDelay, ct);
            }
        }
    }

    private async Task<bool> IsConnectionHealthy(IDatabaseConnection connection, CancellationToken ct)
    {
        try
        {
            // Simple health check if supported
            await connection.ExecuteNonQueryAsync("SELECT 1", [], ct);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public void Return(IDatabaseConnection connection)
    {
        DatabaseEvents.OnLog(LogLevel.Debug, "Returning connection to pool.");
        if (_disposed)
        {
            connection.Dispose();
            return;
        }

        _idleConnections.Push(connection);
        _poolLimit.Release();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        while (_idleConnections.TryPop(out var connection))
        {
            connection.Dispose();
        }
        _poolLimit.Dispose();
    }
}
