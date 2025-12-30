using SimpleORMDotNet;
using SimpleORMDotNet.Attributes;
using SimpleORMDotNet.Core;
using System;
using System.Threading.Tasks;

// Sample demonstrating DX attributes for connection pooling, soft delete, and auditing

[StaticDbContext((int)DatabaseType.Sqlite)]
[ConnectionPool(MaxSize = 0)] // Auto-detect pool size (80% of server limit)
[DetectConnectionLeaks(WarningTimeoutSeconds = 20, IncludeStackTrace = true)]
public partial class AppDbContext : StaticDbContext
{
    public AppDbContext(DbContextOptions options) : base(options) { }
    public StaticSet<Product> Products { get; set; } = null!;
    public StaticSet<Category> Categories { get; set; } = null!;
}

[SoftDelete(TrackDeletedAt = true, TrackDeletedBy = true)]
[Auditable(TrackCreatedBy = true, TrackUpdatedBy = true)]
public class Product
{
    [PrimaryKey]
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = "";

    [Range(0, 1000000)]
    public decimal Price { get; set; }

    public int Sales { get; set; }

    // Audit fields - auto-populated by source generator
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }

    // Soft delete fields - auto-populated by source generator
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }
}

[Auditable]
public class Category
{
    [PrimaryKey]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = "";

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

// Simple audit provider for demo
public class SimpleAuditProvider : IAuditProvider
{
    public string GetCurrentUserId() => "demo-user@example.com";
}

class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("SimpleORMDotNet - DX Attributes Demo\n");

        // Create in-memory database
        var options = new DbContextOptionsBuilder()
            .UseConnectionString(":memory:")
            .UseDatabaseType((int)DatabaseType.Sqlite)
            .Build();

        await using var db = new AppDbContext(options);

        // Set audit provider for user tracking
        db.SetAuditProvider(new SimpleAuditProvider());

        Console.WriteLine("1. Creating tables...");
        await db.Database.EnsureCreatedAsync();

        Console.WriteLine("2. Adding products (audit fields will be auto-populated)...");
        db.Products.Add(new Product { Id = 1, Name = "Laptop", Price = 1200, Sales = 50 });
        db.Products.Add(new Product { Id = 2, Name = "Mouse", Price = 25, Sales = 200 });
        db.Products.Add(new Product { Id = 3, Name = "Keyboard", Price = 75, Sales = 150 });
        await db.SaveChangesAsync();

        Console.WriteLine("3. Querying products (soft-deleted are auto-filtered)...");
        var products = await db.Products.ToListAsync();
        Console.WriteLine($"   Found {products.Count} products");
        foreach (var p in products)
        {
            Console.WriteLine($"   - {p.Name}: ${p.Price} (Created by {p.CreatedBy} at {p.CreatedAt:s})");
        }

        Console.WriteLine("\n4. Soft-deleting a product (IsDeleted=true, not physical DELETE)...");
        var laptop = await db.Products.FindAsync(1);
        if (laptop != null)
        {
            db.Products.Remove(laptop); // Soft delete
            await db.SaveChangesAsync();
            Console.WriteLine($"   Soft-deleted: {laptop.Name}");
        }

        Console.WriteLine("\n5. Querying again (soft-deleted product is filtered out)...");
        var remainingProducts = await db.Products.ToListAsync();
        Console.WriteLine($"   Found {remainingProducts.Count} products (soft-deleted excluded)");
        foreach (var p in remainingProducts)
        {
            Console.WriteLine($"   - {p.Name}: ${p.Price}");
        }

        Console.WriteLine("\n6. Connection pool metrics:");
        var metrics = db.Stats.GetPoolMetrics();
        Console.WriteLine($"   Active: {metrics.ActiveConnections}/{metrics.MaxConnections}");
        Console.WriteLine($"   Idle: {metrics.IdleConnections}");
        Console.WriteLine($"   Total created: {metrics.TotalCreated}");
        Console.WriteLine($"   Reuse rate: {metrics.ReuseRate:F1}%");
        Console.WriteLine($"   Utilization: {metrics.UtilizationPercentage:F1}%");

        Console.WriteLine("\n✓ Demo complete!");
    }
}
