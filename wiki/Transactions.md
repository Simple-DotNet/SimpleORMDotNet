# Transactions

SimpleORMDotNet supports manual transaction management through the `StaticDbContext`.

## Example

```csharp
using (AppDbContext db = new AppDbContext(connectionString))
{
    await db.BeginTransactionAsync();
    try
    {
        db.Users.Add(new User { Name = "John" });
        await db.SaveChangesAsync();

        db.Users.Add(new User { Name = "Doe" });
        await db.SaveChangesAsync();

        await db.CommitTransactionAsync();
    }
    catch (Exception)
    {
        await db.RollbackTransactionAsync();
        throw;
    }
}
```

When a transaction is active, `SaveChangesAsync` uses the connection associated with the transaction.
