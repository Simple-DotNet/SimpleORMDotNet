namespace SimpleORMDotNet_Generator.Models;

internal record ContextModel(
    string Name,
    string Namespace,
    int DatabaseType, // 0 = Sqlite, 1 = Postgres, etc.
    List<EntityModel> Entities,
    List<ConfigurationMethodModel> ConfigurationMethods)
{
    // Connection pool configuration from [ConnectionPool] attribute
    public ConnectionPoolConfig? ConnectionPool { get; init; }

    // Leak detection configuration from [DetectConnectionLeaks] attribute
    public ConnectionLeakDetectionConfig? LeakDetection { get; init; }
}

internal record ConnectionPoolConfig(
    int MaxSize,
    int MinIdleSize,
    int ConnectionTimeoutSeconds,
    int IdleTimeoutMinutes,
    int HealthCheckIntervalSeconds);

internal record ConnectionLeakDetectionConfig(
    int WarningTimeoutSeconds,
    string LogLevel,
    bool IncludeStackTrace);