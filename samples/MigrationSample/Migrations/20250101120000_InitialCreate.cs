using SimpleORMDotNet.Core.Migrations;

namespace MigrationSample.Migrations;

public sealed class Migration_20250101120000_InitialCreate : Migration
{
    public override string Id => "20250101120000_InitialCreate";

    public override string Description => "Create Users table";

    public override async Task UpAsync(CancellationToken ct = default)
    {
        await ExecuteSqlAsync(@"
            CREATE TABLE Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Email TEXT NOT NULL UNIQUE,
                CreatedAt TEXT NOT NULL
            );
        ", ct);

        await ExecuteSqlAsync(@"
            CREATE INDEX IX_Users_Email ON Users(Email);
        ", ct);
    }

    public override async Task DownAsync(CancellationToken ct = default)
    {
        await ExecuteSqlAsync("DROP INDEX IF EXISTS IX_Users_Email;", ct);
        await ExecuteSqlAsync("DROP TABLE IF EXISTS Users;", ct);
    }
}
