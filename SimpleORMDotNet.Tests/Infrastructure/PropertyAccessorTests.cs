using SimpleORMDotNet.Core.Infrastructure;
using Xunit;

namespace SimpleORMDotNet.Tests.Infrastructure;

public class PropertyAccessorTests
{
    class TestEntity
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public int Age { get; set; }
    }

    [Fact]
    public void PropertyAccessor_ShouldGetValue()
    {
        var entity = new TestEntity { Id = 1, Name = "Test", Age = 25 };
        var accessor = new PropertyAccessor<TestEntity>(
            "Name",
            e => e.Name,
            (e, v) => e.Name = (string)v!,
            typeof(string)
        );

        var value = accessor.Getter(entity);
        Assert.Equal("Test", value);
    }

    [Fact]
    public void PropertyAccessor_ShouldSetValue()
    {
        var entity = new TestEntity { Id = 1, Name = "Test", Age = 25 };
        var accessor = new PropertyAccessor<TestEntity>(
            "Name",
            e => e.Name,
            (e, v) => e.Name = (string)v!,
            typeof(string)
        );

        accessor.Setter(entity, "Updated");
        Assert.Equal("Updated", entity.Name);
    }

    [Fact]
    public void PropertyAccessorRegistry_ShouldRegisterAndRetrieve()
    {
        var accessors = new[]
        {
            new PropertyAccessor<TestEntity>("Id", e => e.Id, (e, v) => e.Id = (int)v!, typeof(int)),
            new PropertyAccessor<TestEntity>("Name", e => e.Name, (e, v) => e.Name = (string)v!, typeof(string)),
            new PropertyAccessor<TestEntity>("Age", e => e.Age, (e, v) => e.Age = (int)v!, typeof(int))
        };

        PropertyAccessorRegistry.Register(accessors);
        var retrieved = PropertyAccessorRegistry.Get<TestEntity>();

        Assert.Equal(3, retrieved.Length);
        Assert.Equal("Id", retrieved[0].Name);
        Assert.Equal("Name", retrieved[1].Name);
        Assert.Equal("Age", retrieved[2].Name);
    }
}
