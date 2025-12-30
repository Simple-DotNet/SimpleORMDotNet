using SimpleORMDotNet.Core;
using Xunit;

namespace SimpleORMDotNet.Tests.Core;

public class DatabaseTypesTests
{
    [Fact]
    public void GetDefaultPort_ShouldReturnCorrectPorts()
    {
        Assert.Equal(5432, DatabaseTypes.GetDefaultPort(DatabaseType.Postgres));
        Assert.Equal(3306, DatabaseTypes.GetDefaultPort(DatabaseType.MySql));
        Assert.Equal(1433, DatabaseTypes.GetDefaultPort(DatabaseType.SqlServer));
        Assert.Equal(9042, DatabaseTypes.GetDefaultPort(DatabaseType.Cassandra));
        Assert.Equal(27017, DatabaseTypes.GetDefaultPort(DatabaseType.MongoDB));
    }
}
