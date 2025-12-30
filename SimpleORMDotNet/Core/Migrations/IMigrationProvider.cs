namespace SimpleORMDotNet.Core.Migrations;

public interface IMigrationProvider
{
    IReadOnlyList<Migration> GetAllMigrations();
    Task ApplyMigrationAsync(Migration migration, CancellationToken ct);
}
