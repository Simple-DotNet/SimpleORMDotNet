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

    // Metrics
    private int _totalCreated;
    private int _totalReused;
    private int _peakActiveConnections;
    private int _exhaustedCount;
    private readonly object _metricsLock = new();

    public ConnectionPool(Func<CancellationToken, Task<IDatabaseConnection>> connectionFactory, int maxPoolSize = 20, int maxRetryAttempts = 3, TimeSpan? retryDelay = null)
    {
        _connectionFactory = connectionFactory;
        _maxPoolSize = maxPoolSize;
        _poolLimit = new SemaphoreSlim(maxPoolSize, maxPoolSize);
        _maxRetryAttempts = maxRetryAttempts;
        _retryDelay = retryDelay ?? TimeSpan.FromSeconds(2);
    }

    public ConnectionPoolMetrics GetMetrics()
    {
        lock (_metricsLock)
        {
            int activeConnections = _maxPoolSize - _poolLimit.CurrentCount;
            return new ConnectionPoolMetrics
            {
                MaxConnections = _maxPoolSize,
                ActiveConnections = activeConnections,
                IdleConnections = _idleConnections.Count,
                WaitingRequests = _maxPoolSize - _poolLimit.CurrentCount - _idleConnections.Count,
                TotalCreated = _totalCreated,
                TotalReused = _totalReused,
                PeakActiveConnections = _peakActiveConnections,
                ExhaustedCount = _exhaustedCount
            };
        }
    }

    public async Task<IDatabaseConnection> RentAsync(CancellationToken ct)
    {
        DatabaseEvents.OnLog(LogLevel.Debug, "Renting connection from pool...");

        // Check for pool exhaustion
        if (_poolLimit.CurrentCount == 0)
        {
            lock (_metricsLock)
            {
                _exhaustedCount++;
            }
            DatabaseEvents.OnLog(LogLevel.Warning, "Connection pool exhausted. Waiting for available connection...");
        }

        await _poolLimit.WaitAsync(ct);

        while (_idleConnections.TryPop(out IDatabaseConnection? connection))
        {
            if (await IsConnectionHealthy(connection, ct))
            {
                DatabaseEvents.OnLog(LogLevel.Debug, "Rented idle connection from pool.");
                lock (_metricsLock)
                {
                    _totalReused++;
                    UpdatePeakConnections();
                }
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
            lock (_metricsLock)
            {
                _totalCreated++;
                UpdatePeakConnections();
            }
            return newConn;
        }
        catch
        {
            _poolLimit.Release();
            throw;
        }
    }

    private void UpdatePeakConnections()
    {
        int active = _maxPoolSize - _poolLimit.CurrentCount;
        if (active > _peakActiveConnections)
        {
            _peakActiveConnections = active;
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
