namespace SimpleORMDotNet.Core.Infrastructure;

/// <summary>
/// Metrics about connection pool usage.
/// Useful for monitoring and diagnosing connection exhaustion issues.
/// </summary>
public sealed class ConnectionPoolMetrics
{
    /// <summary>
    /// Maximum number of connections allowed in the pool.
    /// </summary>
    public int MaxConnections { get; init; }

    /// <summary>
    /// Number of connections currently in use (rented from pool).
    /// </summary>
    public int ActiveConnections { get; init; }

    /// <summary>
    /// Number of connections currently idle (available in pool).
    /// </summary>
    public int IdleConnections { get; init; }

    /// <summary>
    /// Number of requests currently waiting for an available connection.
    /// High values indicate pool exhaustion.
    /// </summary>
    public int WaitingRequests { get; init; }

    /// <summary>
    /// Total number of new connections created since pool initialization.
    /// </summary>
    public int TotalCreated { get; init; }

    /// <summary>
    /// Total number of times an idle connection was reused.
    /// Higher values indicate good pool efficiency.
    /// </summary>
    public int TotalReused { get; init; }

    /// <summary>
    /// Peak number of active connections observed.
    /// Helps determine if pool size is appropriate.
    /// </summary>
    public int PeakActiveConnections { get; init; }

    /// <summary>
    /// Number of times the pool was exhausted (all connections in use).
    /// High values indicate pool size should be increased.
    /// </summary>
    public int ExhaustedCount { get; init; }

    /// <summary>
    /// Pool efficiency: percentage of requests served from idle connections.
    /// 100% = all requests reused idle connections (ideal).
    /// </summary>
    public double ReuseRate =>
        TotalCreated + TotalReused == 0 ? 0 : (double)TotalReused / (TotalCreated + TotalReused) * 100;

    /// <summary>
    /// Pool utilization: percentage of max connections currently in use.
    /// </summary>
    public double UtilizationPercentage =>
        MaxConnections == 0 ? 0 : (double)ActiveConnections / MaxConnections * 100;

    public override string ToString() =>
        $"Pool: {ActiveConnections}/{MaxConnections} active, {IdleConnections} idle, " +
        $"{WaitingRequests} waiting, {ExhaustedCount} exhausted, " +
        $"{ReuseRate:F1}% reuse rate, peak {PeakActiveConnections}";
}
