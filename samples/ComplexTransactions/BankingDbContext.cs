using SimpleORMDotNet;
using SimpleORMDotNet.Attributes;
using SimpleORMDotNet.Core;

namespace ComplexTransactions;

[StaticDbContext(DatabaseType.Sqlite)]
public partial class BankingDbContext : StaticDbContext
{
    public StaticSet<Account> Accounts { get; set; } = null!;

    public BankingDbContext(DbContextOptions options) : base(options) { }
}
