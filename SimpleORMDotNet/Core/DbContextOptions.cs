using SimpleORMDotNet.Core.Infrastructure;
using SimpleORMDotNet.Core;
using SimpleORMDotNet.Core.Migrations;

namespace SimpleORMDotNet;

public class DbContextOptions
{
    public string ConnectionString { get; internal set; } = string.Empty;
    public string Host { get; internal set; } = "127.0.0.1";
    public int Port { get; internal set; }
    public string User { get; internal set; } = string.Empty;
    public string Password { get; internal set; } = string.Empty;
    public string Database { get; internal set; } = string.Empty;
    public int DatabaseType { get; internal set; }
    public bool UseCaching { get; internal set; } = true;
    public int CacheMaxSize { get; internal set; } = 1000;
    public TimeSpan CacheSlidingExpiration { get; internal set; } = TimeSpan.FromMinutes(5);
    public int MaxRetryAttempts { get; internal set; } = 3;
    public TimeSpan RetryDelay { get; internal set; } = TimeSpan.FromSeconds(2);
    public ChangeTrackingOptions ChangeTracking { get; internal set; } = new ChangeTrackingOptions();
    public MigrationOptions MigrationOptions { get; internal set; } = new();

    // Connection Pool Options
    public int MaxPoolSize { get; internal set; } = 0; // 0 = auto-detect
    public int MinIdleSize { get; internal set; } = 2;
    public TimeSpan ConnectionTimeout { get; internal set; } = TimeSpan.FromSeconds(30);
    public TimeSpan IdleTimeout { get; internal set; } = TimeSpan.FromMinutes(10);
    public TimeSpan HealthCheckInterval { get; internal set; } = TimeSpan.FromSeconds(60);
}

public class DbContextOptionsBuilder
{
    private readonly DbContextOptions _options = new DbContextOptions();

    public DbContextOptionsBuilder UseConnectionString(string connectionString)
    {
        _options.ConnectionString = connectionString;
        return this;
    }

    public DbContextOptionsBuilder UseHost(string host)
    {
        _options.Host = host;
        return this;
    }

    public DbContextOptionsBuilder UsePort(int port)
    {
        _options.Port = port;
        return this;
    }

    public DbContextOptionsBuilder UseUser(string user)
    {
        _options.User = user;
        return this;
    }

    public DbContextOptionsBuilder UsePassword(string password)
    {
        _options.Password = password;
        return this;
    }

    public DbContextOptionsBuilder UseDatabase(string database)
    {
        _options.Database = database;
        return this;
    }

    public DbContextOptionsBuilder UseDatabaseType(int databaseType)
    {
        _options.DatabaseType = databaseType;
        return this;
    }

    public DbContextOptionsBuilder EnableCaching(bool enable = true)
    {
        _options.UseCaching = enable;
        return this;
    }

    public DbContextOptionsBuilder WithCacheMaxSize(int maxSize)
    {
        _options.CacheMaxSize = maxSize;
        return this;
    }

    public DbContextOptionsBuilder WithCacheSlidingExpiration(TimeSpan expiration)
    {
        _options.CacheSlidingExpiration = expiration;
        return this;
    }

    public DbContextOptionsBuilder ConfigureRetries(int maxAttempts, TimeSpan delay)
    {
        _options.MaxRetryAttempts = maxAttempts;
        _options.RetryDelay = delay;
        return this;
    }

    public DbContextOptionsBuilder ConfigureChangeTracking(Action<ChangeTrackingOptions> configure)
    {
        configure(_options.ChangeTracking);
        return this;
    }

    public DbContextOptionsBuilder UseMigrationStrategy(MigrationStrategy strategy)
    {
        _options.MigrationOptions.Strategy = strategy;
        return this;
    }

    public DbContextOptionsBuilder ConfigureMigrations(Action<MigrationOptions> configure)
    {
        configure(_options.MigrationOptions);
        return this;
    }

    public DbContextOptionsBuilder ConfigureConnectionPool(int maxSize = 0, int minIdle = 2)
    {
        _options.MaxPoolSize = maxSize;
        _options.MinIdleSize = minIdle;
        return this;
    }

    public DbContextOptionsBuilder WithConnectionTimeout(TimeSpan timeout)
    {
        _options.ConnectionTimeout = timeout;
        return this;
    }

    public DbContextOptionsBuilder WithIdleTimeout(TimeSpan timeout)
    {
        _options.IdleTimeout = timeout;
        return this;
    }

    public DbContextOptions Build() => _options;
}
