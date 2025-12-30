using SimpleORMDotNet;
using SimpleORMDotNet.Core;
using SimpleORMDotNet.Core.Migrations;
using CustomProvider;

Console.WriteLine("SimpleORMDotNet - Custom Database Provider Sample");
Console.WriteLine("==================================================");
Console.WriteLine();

// Register custom provider before creating context
Console.WriteLine("📦 Registering custom Redis provider...");
RedisProviderRegistration.Register();
Console.WriteLine("✅ Custom provider registered");
Console.WriteLine();

// Create context using custom provider
var options = new DbContextOptionsBuilder()
    .UseConnectionString("localhost:6379")
    .UseDatabaseType((DatabaseType)99) // Custom database type
    .UseMigrationStrategy(MigrationStrategy.None) // Redis doesn't need schema
    .Build();

Console.WriteLine("🔌 Connecting to Redis via custom provider...");

try
{
    using var db = new AppDbContext(options);

    Console.WriteLine("✅ Connected successfully!");
    Console.WriteLine();

    Console.WriteLine("📝 Custom provider features:");
    Console.WriteLine("  - IDatabaseProvider interface implementation");
    Console.WriteLine("  - DatabaseProviderRegistry.Register()");
    Console.WriteLine("  - Automatic provider detection");
    Console.WriteLine("  - Custom connection logic");
    Console.WriteLine();

    Console.WriteLine("🎯 Use cases for custom providers:");
    Console.WriteLine("  - Proprietary databases");
    Console.WriteLine("  - Legacy systems");
    Console.WriteLine("  - Custom protocols");
    Console.WriteLine("  - Testing/mocking");
    Console.WriteLine();
}
catch (Exception ex)
{
    Console.WriteLine($"❌ Error: {ex.Message}");
    Console.WriteLine();
    Console.WriteLine("Note: This is a demonstration. Actual Redis connection requires Redis server.");
}

Console.WriteLine("✅ Custom provider sample completed!");
