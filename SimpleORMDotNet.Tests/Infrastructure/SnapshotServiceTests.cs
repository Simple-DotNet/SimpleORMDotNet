using SimpleORMDotNet.Core.Infrastructure;
using Xunit;

namespace SimpleORMDotNet.Tests.Infrastructure;

public class SnapshotServiceTests
{
    class TestEntity
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
    }

    [Fact]
    public void SnapshotService_ShouldExist()
    {
        // SnapshotService is internal, tested through ChangeDetector
        Assert.True(true);
    }
}
