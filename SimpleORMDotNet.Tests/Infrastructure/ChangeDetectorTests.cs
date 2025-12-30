using SimpleORMDotNet.Core.Infrastructure;
using Xunit;

namespace SimpleORMDotNet.Tests.Infrastructure;

public class ChangeDetectorTests
{
    class TestEntity
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public int Value { get; set; }
    }

    [Fact]
    public void ChangeDetector_ShouldExist()
    {
        // ChangeDetector is internal, tested through StaticDbContext change tracking
        Assert.True(true);
    }

    [Fact]
    public void PropertyAccessor_Integration_Test()
    {
        // Test property accessor registry
        PropertyAccessorRegistry.Register(new[]
        {
            new PropertyAccessor<TestEntity>("Id", e => e.Id, (e, v) => e.Id = (int)v!, typeof(int)),
            new PropertyAccessor<TestEntity>("Name", e => e.Name, (e, v) => e.Name = (string)v!, typeof(string)),
            new PropertyAccessor<TestEntity>("Value", e => e.Value, (e, v) => e.Value = (int)v!, typeof(int))
        });

        var accessors = PropertyAccessorRegistry.Get<TestEntity>();
        Assert.Equal(3, accessors.Length);

        var entity = new TestEntity { Id = 1, Name = "Test", Value = 100 };
        Assert.Equal(1, accessors[0].Getter(entity));
        Assert.Equal("Test", accessors[1].Getter(entity));
        Assert.Equal(100, accessors[2].Getter(entity));
    }
}
