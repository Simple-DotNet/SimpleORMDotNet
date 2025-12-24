# Complete App Demo

This demo shows a complete, minimal application using SimpleORMDotNet with SQLite. The example creates a simple `User` entity, defines a `DbContext`, and performs basic CRUD operations.

## Prerequisites

- .NET 10.0 SDK or newer.
- Add a reference to the SimpleORMDotNet project (or NuGet package).

## Step 1: Define the Entity

Create a class `User` with a primary key and a few properties.

```csharp
using SimpleORMDotNet.Attributes;

public class User
{
    [PrimaryKey]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = "";

    [EmailAddress]
    public string Email { get; set; } = "";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
```

## Step 1a: Define a Relationship

To demonstrate a many‑to‑one relationship, create two more entities: `Customer` and `Order`. The `Order` entity will have a foreign‑key property `CustomerId` marked with `[ManyToOne]`.

```csharp
public class Customer
{
    [PrimaryKey]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = "";
}

public class Order
{
    [PrimaryKey]
    public int Id { get; set; }

    public string Product { get; set; } = "";

    [ManyToOne(typeof(Customer))]
    public int CustomerId { get; set; }
}
```

The `[ManyToOne]` attribute tells the source generator to ignore `CustomerId` for column mapping and instead generate a relationship method on the `Order` set.

## Step 2: Create the DbContext

Define a partial class that inherits from `StaticDbContext` and exposes a `StaticSet<User>` property.

```csharp
using SimpleORMDotNet;
using SimpleORMDotNet.Attributes;

[StaticDbContext(0)] // 0 = SQLite
public partial class AppDbContext : StaticDbContext
{
    public StaticSet<User> Users { get; }
    public StaticSet<Customer> Customers { get; }
    public StaticSet<Order> Orders { get; }
}
```

The source generator will create the missing constructor and implement the `Users` property.

## Step 3: Use the DbContext

Now you can instantiate the context, create the database, and start working with data.

```csharp
using SimpleORMDotNet;

class Program
{
    static async Task Main(string[] args)
    {
        // SQLite connection string (in‑memory database for demonstration)
        string connectionString = "Data Source=:memory:";

        // Create the DbContext
        using var db = new AppDbContext(connectionString);

        // Ensure the database is created (applies any pending migrations)
        await db.Database.EnsureCreatedAsync();

        // --- Create (Add) ---
        var newUser = new User { Name = "Alice", Email = "alice@example.com" };
        db.Users.Add(newUser);
        int changes = await db.SaveChangesAsync();
        Console.WriteLine($"Added {changes} user(s).");

        // --- Read (Query) ---
        // Retrieve all users
        List<User> allUsers = await db.Users.ToListAsync();
        Console.WriteLine($"Total users: {allUsers.Count}");

        // Find a user by primary key
        User? found = await db.Users.FindAsync(newUser.Id);
        if (found != null)
            Console.WriteLine($"Found user: {found.Name}");

        // Filter with LINQ
        List<User> alices = await db.Users.WhereAsync(u => u.Name == "Alice");
        Console.WriteLine($"Users named 'Alice': {alices.Count}");

        // Raw SQL query
        List<User> rawResults = await db.Users
            .FromSqlInterpolatedAsync($"SELECT * FROM User WHERE Email LIKE {"%example%"}");
        Console.WriteLine($"Users with 'example' in email: {rawResults.Count}");

        // --- Relationship Query ---
        // Create a customer and an order to demonstrate ManyToOne
        var customer = new Customer { Name = "John Doe" };
        db.Customers.Add(customer);
        await db.SaveChangesAsync(); // ensure customer has an Id

        var order = new Order { Product = "Laptop", CustomerId = customer.Id };
        db.Orders.Add(order);
        await db.SaveChangesAsync();

        // Use the generated relationship method to get the customer for the order
        Customer? orderCustomer = await db.Orders.GetCustomerByCustomerIdAsync(order.CustomerId);
        if (orderCustomer != null)
            Console.WriteLine($"Order's customer: {orderCustomer.Name}");

        // Other relationship types (OneToMany, OneToOne, ManyToMany) are also supported.
        // See the Relationships page for examples.

        // --- Update ---
        if (found != null)
        {
            found.Name = "Alice Updated";
            db.Users.Update(found);
            await db.SaveChangesAsync();
            Console.WriteLine("User updated.");
        }

        // --- Delete ---
        if (found != null)
        {
            db.Users.Remove(found);
            await db.SaveChangesAsync();
            Console.WriteLine("User deleted.");
        }

        // --- Transactions ---
        await db.BeginTransactionAsync();
        try
        {
            db.Users.Add(new User { Name = "Bob", Email = "bob@example.com" });
            db.Users.Add(new User { Name = "Charlie", Email = "charlie@example.com" });
            await db.SaveChangesAsync();
            await db.CommitTransactionAsync();
            Console.WriteLine("Transaction committed.");
        }
        catch (Exception)
        {
            await db.RollbackTransactionAsync();
            Console.WriteLine("Transaction rolled back.");
            throw;
        }

        Console.WriteLine("Demo completed.");
    }
}
```

## Step 4: Running the Demo

1. Create a new console project.
2. Add a reference to SimpleORMDotNet.
3. Copy the three code snippets above into your project.
4. Run the program.

The example uses an in‑memory SQLite database, so no external database setup is required. For PostgreSQL or other databases, change the `[StaticDbContext]` attribute value and provide an appropriate connection string.

## Further Reading

- [Defining Entities](Defining-Entities.md)
- [Creating a DbContext](Creating-a-DbContext.md)
- [Basic CRUD Operations](Basic-CRUD.md)
- [Raw SQL Queries](Raw-SQL-Queries.md)
- [Transactions](Transactions.md)

This demo illustrates the core features of SimpleORMDotNet in a realistic, self‑contained scenario.