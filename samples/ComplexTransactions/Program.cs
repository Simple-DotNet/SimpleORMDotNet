using SimpleORMDotNet;
using SimpleORMDotNet.Core;
using SimpleORMDotNet.Core.Migrations;
using ComplexTransactions;

Console.WriteLine("SimpleORMDotNet - Complex Transactions Sample");
Console.WriteLine("==============================================");
Console.WriteLine();

// Configure database with automatic schema creation
var options = new DbContextOptionsBuilder()
    .UseConnectionString("Data Source=transactions.db")
    .UseDatabaseType(DatabaseType.Sqlite)
    .UseMigrationStrategy(MigrationStrategy.AutoCreate)
    .Build();

using var db = new BankingDbContext(options);

Console.WriteLine("📊 Database initialized with automatic schema migration");
Console.WriteLine();

// Scenario 1: Successful transaction
Console.WriteLine("Scenario 1: Successful Money Transfer");
Console.WriteLine("--------------------------------------");
await SuccessfulTransferAsync(db);
Console.WriteLine();

// Scenario 2: Failed transaction with rollback
Console.WriteLine("Scenario 2: Failed Transfer (Insufficient Funds)");
Console.WriteLine("-------------------------------------------------");
await FailedTransferAsync(db);
Console.WriteLine();

// Scenario 3: Multiple operations in transaction
Console.WriteLine("Scenario 3: Batch Account Creation");
Console.WriteLine("-----------------------------------");
await BatchAccountCreationAsync(db);
Console.WriteLine();

Console.WriteLine("✅ All scenarios completed successfully!");

// ==================== Scenario Implementations ====================

static async Task SuccessfulTransferAsync(BankingDbContext db)
{
    // Create two accounts
    var alice = new Account { Name = "Alice", Balance = 1000m };
    var bob = new Account { Name = "Bob", Balance = 500m };

    db.Accounts.Add(alice);
    db.Accounts.Add(bob);
    await db.SaveChangesAsync();

    Console.WriteLine($"Initial: Alice=${alice.Balance}, Bob=${bob.Balance}");

    // Transfer $200 from Alice to Bob
    await db.BeginTransactionAsync();
    try
    {
        alice.Balance -= 200m;
        bob.Balance += 200m;

        db.Accounts.Update(alice);
        db.Accounts.Update(bob);

        await db.SaveChangesAsync();
        await db.CommitTransactionAsync();

        Console.WriteLine($"After transfer: Alice=${alice.Balance}, Bob=${bob.Balance}");
        Console.WriteLine("✅ Transaction committed successfully");
    }
    catch (Exception ex)
    {
        await db.RollbackTransactionAsync();
        Console.WriteLine($"❌ Transaction rolled back: {ex.Message}");
    }
}

static async Task FailedTransferAsync(BankingDbContext db)
{
    var accounts = await db.Accounts.ToListAsync();
    var alice = accounts.FirstOrDefault(a => a.Name == "Alice");
    var bob = accounts.FirstOrDefault(a => a.Name == "Bob");

    if (alice == null || bob == null)
    {
        Console.WriteLine("❌ Accounts not found");
        return;
    }

    Console.WriteLine($"Before: Alice=${alice.Balance}, Bob=${bob.Balance}");

    // Attempt to transfer more than Alice has
    await db.BeginTransactionAsync();
    try
    {
        var transferAmount = 2000m;

        if (alice.Balance < transferAmount)
        {
            throw new InvalidOperationException($"Insufficient funds: cannot transfer ${transferAmount}");
        }

        alice.Balance -= transferAmount;
        bob.Balance += transferAmount;

        db.Accounts.Update(alice);
        db.Accounts.Update(bob);

        await db.SaveChangesAsync();
        await db.CommitTransactionAsync();
    }
    catch (Exception ex)
    {
        await db.RollbackTransactionAsync();
        Console.WriteLine($"❌ Transaction rolled back: {ex.Message}");

        // Verify balances unchanged
        var aliceAfter = await db.Accounts.FindAsync(alice.Id);
        var bobAfter = await db.Accounts.FindAsync(bob.Id);
        Console.WriteLine($"After rollback: Alice=${aliceAfter?.Balance}, Bob=${bobAfter?.Balance}");
        Console.WriteLine("✅ Rollback successful - balances unchanged");
    }
}

static async Task BatchAccountCreationAsync(BankingDbContext db)
{
    var newAccounts = new[]
    {
        new Account { Name = "Charlie", Balance = 1500m },
        new Account { Name = "Diana", Balance = 2000m },
        new Account { Name = "Eve", Balance = 500m }
    };

    await db.BeginTransactionAsync();
    try
    {
        foreach (var account in newAccounts)
        {
            db.Accounts.Add(account);
        }

        await db.SaveChangesAsync();
        await db.CommitTransactionAsync();

        Console.WriteLine($"✅ Created {newAccounts.Length} accounts in single transaction");
        foreach (var account in newAccounts)
        {
            Console.WriteLine($"   - {account.Name}: ${account.Balance}");
        }
    }
    catch (Exception ex)
    {
        await db.RollbackTransactionAsync();
        Console.WriteLine($"❌ Batch creation failed: {ex.Message}");
    }
}
