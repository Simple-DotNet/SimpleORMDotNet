using SimpleORMDotNet;
using SimpleORMDotNet.Attributes;
using SimpleORMDotNet.Core;

namespace CustomProvider;

[StaticDbContext((DatabaseType)99)] // Custom database type
public partial class AppDbContext : StaticDbContext
{
    public StaticSet<CacheEntry> CacheEntries { get; set; } = null!;

    public AppDbContext(DbContextOptions options) : base(options) { }
}

public class CacheEntry
{
    [PrimaryKey]
    public string Key { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }
}
