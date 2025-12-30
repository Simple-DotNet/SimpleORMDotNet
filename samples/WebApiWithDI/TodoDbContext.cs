using SimpleORMDotNet;
using SimpleORMDotNet.Attributes;
using SimpleORMDotNet.Core;

namespace WebApiWithDI;

[StaticDbContext(DatabaseType.Sqlite)]
public partial class TodoDbContext : StaticDbContext
{
    public StaticSet<Todo> Todos { get; set; } = null!;

    public TodoDbContext(DbContextOptions options) : base(options) { }
}
