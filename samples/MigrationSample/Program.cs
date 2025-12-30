using SimpleORMDotNet;
using MigrationSample;

Console.WriteLine("SimpleORMDotNet Migration Sample");
Console.WriteLine("================================");
Console.WriteLine();

// Create database context
var options = new DbContextOptionsBuilder()
    .UseConnectionString("Data Source=sample.db")
    .UseDatabaseType(DatabaseType.Sqlite)
    .Build();

using var db = new AppDbContext(options);

// Apply all pending migrations
Console.WriteLine("Applying migrations...");
await db.Database.MigrateAsync();
Console.WriteLine("✓ Migrations applied successfully");
Console.WriteLine();

// Show migration history
var history = await db.Database.GetMigrationHistoryAsync();
Console.WriteLine($"Migration History ({history.Count} migration(s)):");
foreach (var migration in history)
{
    Console.WriteLine($"  {migration.Id} - Applied at {migration.AppliedAt}");
}
Console.WriteLine();

// Test database operations
Console.WriteLine("Testing database operations...");

// Insert user
var user = new User
{
    Name = "John Doe",
    Email = "john@example.com",
    CreatedAt = DateTime.UtcNow
};

db.Users.Add(user);
await db.SaveChangesAsync();
Console.WriteLine($"✓ Created user: {user.Name}");

// Query users
var allUsers = await db.Users.ToListAsync();
Console.WriteLine($"✓ Found {allUsers.Count} user(s) in database");

foreach (var u in allUsers)
{
    Console.WriteLine($"  - {u.Name} ({u.Email})");
}

Console.WriteLine();
Console.WriteLine("Sample completed successfully!");
