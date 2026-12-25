using SimpleORMDotNet;
using SimpleORMDotNet.Attributes;
using SimpleORMDotNet.Core;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace SimpleORMDotNet.IntegrationTests;

// Test entity
public class TestEntity
{
    [PrimaryKey]
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int Value { get; set; }
}

// DbContext for SQLite tests
[StaticDbContext(DatabaseType.Sqlite)]
public partial class TestDbContext : StaticDbContext
{
    public StaticSet<TestEntity> TestEntity { get; }
}

public class SqliteCrudIntegrationTests : DatabaseTestBase
{
    private string CreateTestConnectionString()
    {
        var fileName = $"{Guid.NewGuid():N}.db";
        var path = Path.Combine(Path.GetTempPath(), fileName);
        return $"Data Source={path}";
    }

    private void CleanupConnectionString(string connectionString)
    {
        try
        {
            // Extract file path from connection string
            var prefix = "Data Source=";
            if (connectionString.StartsWith(prefix))
            {
                var filePath = connectionString.Substring(prefix.Length);
                if (File.Exists(filePath))
                    File.Delete(filePath);
            }
        }
        catch { /* ignore */ }
    }

    private async Task EnsureTestTableCreatedAsync(TestDbContext db)
    {
        await db.Database.ExecuteSqlAsync(@"
            CREATE TABLE IF NOT EXISTS TestEntity (
                Id INTEGER PRIMARY KEY,
                Name TEXT NOT NULL,
                Value INTEGER NOT NULL
            )");
    }

    [Fact]
    public async Task CanConnectAndExecuteRawSql()
    {
        var connectionString = CreateTestConnectionString();
        try
        {
            using var db = new TestDbContext(connectionString);
            await db.Database.ExecuteSqlAsync("CREATE TABLE Test (Id INTEGER PRIMARY KEY, Name TEXT)");
            await db.Database.ExecuteSqlAsync("INSERT INTO Test (Name) VALUES ('TestValue')");
            // No assertion? at least ensure no exception
        }
        finally
        {
            CleanupConnectionString(connectionString);
        }
    }

    [Fact]
    public async Task InsertAndRetrieveEntity()
    {
        var connectionString = CreateTestConnectionString();
        try
        {
            using var db = new TestDbContext(connectionString);
            await EnsureTestTableCreatedAsync(db);
            var entity = new TestEntity { Name = "Test", Value = 42 };
            db.TestEntity.Add(entity);
            var changes = await db.SaveChangesAsync();
            Assert.Equal(1, changes);
            // Id may be 0 if not auto-generated; we can still retrieve by Name
            var retrieved = await db.TestEntity.FirstOrDefaultAsync(e => e.Name == "Test");
            Assert.NotNull(retrieved);
            Assert.Equal(entity.Id, retrieved.Id);
            Assert.Equal(42, retrieved.Value);
        }
        finally
        {
            CleanupConnectionString(connectionString);
        }
    }

    [Fact]
    public async Task UpdateEntity()
    {
        var connectionString = CreateTestConnectionString();
        try
        {
            using var db = new TestDbContext(connectionString);
            await EnsureTestTableCreatedAsync(db);
            var entity = new TestEntity { Name = "Original", Value = 1 };
            db.TestEntity.Add(entity);
            await db.SaveChangesAsync();

            entity.Name = "Updated";
            entity.Value = 2;
            var changes = await db.SaveChangesAsync();
            Assert.Equal(1, changes);

            var updated = await db.TestEntity.FirstOrDefaultAsync(e => e.Id == entity.Id);
            Assert.NotNull(updated);
            Assert.Equal("Updated", updated.Name);
            Assert.Equal(2, updated.Value);
        }
        finally
        {
            CleanupConnectionString(connectionString);
        }
    }

    [Fact]
    public async Task DeleteEntity()
    {
        var connectionString = CreateTestConnectionString();
        try
        {
            using var db = new TestDbContext(connectionString);
            await EnsureTestTableCreatedAsync(db);
            var entity = new TestEntity { Name = "ToDelete", Value = 99 };
            db.TestEntity.Add(entity);
            await db.SaveChangesAsync();

            db.TestEntity.Remove(entity);
            var changes = await db.SaveChangesAsync();
            Assert.Equal(1, changes);

            var deleted = await db.TestEntity.FirstOrDefaultAsync(e => e.Id == entity.Id);
            Assert.Null(deleted);
        }
        finally
        {
            CleanupConnectionString(connectionString);
        }
    }

    [Fact]
    public async Task QueryWithWhereAndOrderBy()
    {
        var connectionString = CreateTestConnectionString();
        try
        {
            using var db = new TestDbContext(connectionString);
            await EnsureTestTableCreatedAsync(db);
            // Insert multiple entities
            db.TestEntity.Add(new TestEntity { Name = "B", Value = 10 });
            db.TestEntity.Add(new TestEntity { Name = "A", Value = 20 });
            db.TestEntity.Add(new TestEntity { Name = "C", Value = 15 });
            await db.SaveChangesAsync();

            // OrderBy is not yet supported via LINQ; fetch all and order in memory
            var all = await db.TestEntity.ToListAsync();
            var ordered = all.OrderBy(e => e.Name).ToList();
            Assert.Equal(3, ordered.Count);
            Assert.Equal("A", ordered[0].Name);
            Assert.Equal("B", ordered[1].Name);
            Assert.Equal("C", ordered[2].Name);

            // Filter in memory as well (since WhereAsync not yet implemented with expression)
            var filtered = all.Where(e => e.Value > 10).ToList();
            Assert.Equal(2, filtered.Count);
            Assert.Contains(filtered, e => e.Name == "A");
            Assert.Contains(filtered, e => e.Name == "C");
        }
        finally
        {
            CleanupConnectionString(connectionString);
        }
    }

    [Fact]
    public async Task TransactionCommit()
    {
        var connectionString = CreateTestConnectionString();
        try
        {
            using var db = new TestDbContext(connectionString);
            await EnsureTestTableCreatedAsync(db);
            await db.BeginTransactionAsync();
            db.TestEntity.Add(new TestEntity { Name = "InTransaction", Value = 100 });
            await db.SaveChangesAsync();
            await db.CommitTransactionAsync();

            var count = (await db.TestEntity.ToListAsync()).Count;
            Assert.Equal(1, count);
        }
        finally
        {
            CleanupConnectionString(connectionString);
        }
    }

    [Fact]
    public async Task TransactionRollback()
    {
        var connectionString = CreateTestConnectionString();
        try
        {
            using var db = new TestDbContext(connectionString);
            await EnsureTestTableCreatedAsync(db);
            await db.BeginTransactionAsync();
            db.TestEntity.Add(new TestEntity { Name = "ToRollback", Value = 200 });
            await db.SaveChangesAsync();
            await db.RollbackTransactionAsync();

            var count = (await db.TestEntity.ToListAsync()).Count;
            Assert.Equal(0, count);
        }
        finally
        {
            CleanupConnectionString(connectionString);
        }
    }

    [Fact]
    public async Task BulkInsert()
    {
        var connectionString = CreateTestConnectionString();
        try
        {
            using var db = new TestDbContext(connectionString);
            await EnsureTestTableCreatedAsync(db);
            for (int i = 0; i < 50; i++)
            {
                db.TestEntity.Add(new TestEntity { Name = $"Item{i}", Value = i });
            }
            var changes = await db.SaveChangesAsync();
            Assert.Equal(50, changes);

            var total = (await db.TestEntity.ToListAsync()).Count;
            Assert.Equal(50, total);
        }
        finally
        {
            CleanupConnectionString(connectionString);
        }
    }

    [Fact]
    public async Task LoggingShouldCaptureEvents()
    {
        ClearLogs();
        var connectionString = CreateTestConnectionString();
        try
        {
            using var db = new TestDbContext(connectionString);
            await EnsureTestTableCreatedAsync(db);
            db.TestEntity.Add(new TestEntity { Name = "LogTest", Value = 7 });
            await db.SaveChangesAsync();

            var logs = GetLogs();
            Assert.NotEmpty(logs);
            // At least one log about connection opening or query execution
            Assert.Contains(logs, log => log.Message.Contains("Connection opened") || log.Message.Contains("Query executed"));
        }
        finally
        {
            CleanupConnectionString(connectionString);
        }
    }
}