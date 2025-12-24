# Database Seeding

SimpleORMDotNet provides a fluent API for seeding your database with initial or reference data. This is especially useful for setting up default users, lookup tables, or test data.

## Configuration

Seed data is configured in the `OnModelCreating` method of your `StaticDbContext` using the `HasData` method on the entity builder.

### Basic Example

```csharp
public class AppDbContext : StaticDbContext
{
    public StaticSet<User> Users { get; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>()
            .HasData(
                new User { Id = 1, Name = "Admin", Email = "admin@example.com" },
                new User { Id = 2, Name = "User", Email = "user@example.com" }
            );
    }
}
```

### Using Arrays or Collections

You can also pass an `IEnumerable<T>`:

```csharp
var defaultProducts = new[]
{
    new Product { Id = "prod-001", Name = "Laptop", Price = 999.99m },
    new Product { Id = "prod-002", Name = "Mouse", Price = 29.99m }
};

modelBuilder.Entity<Product>().HasData(defaultProducts);
```

### Seeding Related Entities

When seeding entities that have relationships, ensure foreign‑key values are consistent and define the seed data in an order that respects referential integrity (parent first, then child).

```csharp
modelBuilder.Entity<Category>()
    .HasData(
        new Category { Id = 1, Name = "Electronics" }
    );

modelBuilder.Entity<Product>()
    .HasData(
        new Product { Id = 1, Name = "Smartphone", CategoryId = 1 }
    );
```

## Executing the Seed

Seed data is automatically inserted when you call `MigrateAsync` on the `Database` facade. The seeding occurs after all pending migrations have been applied, ensuring the schema is ready.

```csharp
await context.Database.MigrateAsync();
```

If you want to seed the database without applying migrations, you can call the dedicated seeding method:

```csharp
await context.Database.SeedDataAsync();
```

## Idempotent Seeding

By default, seed data is inserted using the standard `INSERT` statements. If the same seed data is applied multiple times, duplicate‑key errors may occur. To make seeding idempotent, you can configure a merge strategy per database type (e.g., `INSERT … ON CONFLICT DO NOTHING` for PostgreSQL, `MERGE` for SQL Server). This feature is currently under development.

## Environment‑Specific Seed Data

You can conditionally include seed data based on the environment:

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    if (Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Development")
    {
        modelBuilder.Entity<User>()
            .HasData(new User { Id = 999, Name = "Dev User", Email = "dev@example.com" });
    }
}
```

## Best Practices

1. **Keep seed data small** – Use seeding for static reference data, not large datasets.
2. **Use integer keys** – Auto‑generated keys can be tricky; consider specifying explicit IDs.
3. **Test seeding** – Verify that seed data works correctly in integration tests.
4. **Version control seed data** – Include seed configuration in your source repository.

## Troubleshooting

- **Duplicate key errors**: Ensure your seed data does not conflict with existing data. Use idempotent strategies when available.
- **Missing entity sets**: The seeding process requires a `StaticSet<T>` property for each seeded entity. Make sure your DbContext defines a property like `public StaticSet<User> Users { get; }`.
- **Ordering issues**: Seed dependent entities after their parents.

## See Also

- [Defining Entities](Defining-Entities.md)
- [Creating a DbContext](Creating-a-DbContext.md)
- [Migrations](Migrations.md) (not yet documented)
- [DatabaseFacade API](DatabaseFacade.md) (not yet documented)