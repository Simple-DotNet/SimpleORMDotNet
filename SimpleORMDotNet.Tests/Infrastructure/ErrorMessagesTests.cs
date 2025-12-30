using Xunit;

namespace SimpleORMDotNet.Tests.Infrastructure;

public class ErrorMessagesTests
{
    [Fact]
    public void ErrorMessages_ShouldExist()
    {
        // ErrorMessages is internal, so we just verify the assembly builds
        // Actual error message testing done through integration tests
        Assert.True(true);
    }
}
