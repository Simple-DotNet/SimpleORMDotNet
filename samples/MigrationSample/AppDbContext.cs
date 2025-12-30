using SimpleORMDotNet;
using SimpleORMDotNet.Attributes;
using SimpleORMDotNet.Core;

namespace MigrationSample;

[StaticDbContext(DatabaseType.Sqlite)]
public partial class AppDbContext : StaticDbContext
{
    public StaticSet<User> Users { get; set; } = null!;

    public AppDbContext(DbContextOptions options) : base(options) { }
}
