using SimpleORMDotNet;
using SimpleORMDotNet.Attributes;
using SimpleORMDotNet.Core;
using Xunit;

namespace SimpleORMDotNet.IntegrationTests;

public class SqliteIntegrationTests
{
    class TestEntity
    {
        [PrimaryKey]
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public int Value { get; set; }
    }

    [StaticDbContext(0)]
    partial class TestDbContext : StaticDbContext
    {
        public StaticSet<TestEntity> TestEntities { get; }
    }

    [Fact]
    public async Task SqliteConnection_ShouldConnect()
    {
        using var db = new TestDbContext("Data Source=:memory:");
        Assert.NotNull(db);
    }

    [Fact]
    public async Task SqliteConnection_ShouldExecuteSql()
    {
        using var db = new TestDbContext("Data Source=:memory:");
        await db.Database.ExecuteSqlAsync("CREATE TABLE Test (Id INTEGER PRIMARY KEY, Name TEXT)");
        await db.Database.ExecuteSqlAsync("INSERT INTO Test (Name) VALUES ('TestValue')");
    }
}
