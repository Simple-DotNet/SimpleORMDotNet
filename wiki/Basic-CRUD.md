# Basic CRUD Operations

SimpleORMDotNet provides a simple API for Create, Read, Update, and Delete operations through the `StaticSet<T>` class.

## Create (Add)

To insert a new entity, create an instance and call `Add` on the corresponding `StaticSet`.

```csharp
var user = new User { Name = "Alice", Email = "alice@example.com" };
db.Users.Add(user);
await db.SaveChangesAsync();
```

**Note**: `Add` only marks the entity for insertion. The actual SQL `INSERT` is executed when `SaveChangesAsync` is called.

## Read (Query)

### Retrieve All Records

Use `ToListAsync` to get all entities in the table.

```csharp
List<User> allUsers = await db.Users.ToListAsync();
```

### Retrieve by Primary Key

You can use LINQ over `ToListAsync` or write a raw SQL query. For simple key lookup, you can use:

```csharp
List<User> matches = await db.Users.FromSqlInterpolatedAsync($"SELECT * FROM Users WHERE Id = {id}");
User? user = matches.FirstOrDefault();
```

### Filtering with LINQ

Since SimpleORMDotNet is source‑generated and does not support LINQ directly, you can use `FromSqlInterpolatedAsync` with a `WHERE` clause.

```csharp
string name = "Alice";
List<User> users = await db.Users.FromSqlInterpolatedAsync($"SELECT * FROM Users WHERE Name = {name}");
```

## Update

To update an existing entity, modify its properties and call `Update`.

```csharp
User? user = (await db.Users.FromSqlInterpolatedAsync($"SELECT * FROM Users WHERE Id = {id}")).FirstOrDefault();
if (user != null)
{
    user.Name = "Bob";
    db.Users.Update(user);
    await db.SaveChangesAsync();
}
```

**Note**: The `Update` method marks the entity for an `UPDATE` statement. All columns will be included in the `SET` clause.

## Delete

To delete an entity, call `Remove`.

```csharp
User? user = (await db.Users.FromSqlInterpolatedAsync($"SELECT * FROM Users WHERE Id = {id}")).FirstOrDefault();
if (user != null)
{
    db.Users.Remove(user);
    await db.SaveChangesAsync();
}
```

## Batch Operations

You can add, update, or delete multiple entities before calling `SaveChangesAsync`. The changes are executed in the order they were queued (per set).

```csharp
db.Users.Add(new User { Name = "Charlie" });
db.Users.Add(new User { Name = "David" });
db.Users.Remove(someUser);
await db.SaveChangesAsync(); // Executes INSERT, INSERT, DELETE in one transaction (if a transaction is active).
```

## Transactions

By default, `SaveChangesAsync` runs without an explicit transaction (auto‑commit). To group multiple operations into a single transaction, use `BeginTransactionAsync` / `CommitTransactionAsync`.

```csharp
await db.BeginTransactionAsync();
try
{
    db.Users.Add(user1);
    db.Users.Add(user2);
    await db.SaveChangesAsync();
    await db.CommitTransactionAsync();
}
catch
{
    await db.RollbackTransactionAsync();
    throw;
}
```

When a transaction is active, `SaveChangesAsync` uses the same connection and does not commit until the transaction is committed.

## Concurrency

SimpleORMDotNet does not yet support optimistic concurrency control (row versioning). Updates are performed based solely on primary key.

## Performance Tips

- Use `ToListAsync` for small tables; for large datasets, consider paging via `LIMIT` and `OFFSET` in raw SQL.
- Batch multiple changes before calling `SaveChangesAsync` to reduce round‑trips.
- Consider disabling caching (`EnableCaching(false)`) if you are working with read‑heavy, non‑repeating queries.