using SimpleORMDotNet;
using SimpleORMDotNet.Attributes;
using SimpleORMDotNet.Core;

// 1. Define an entity
public class Product
{
    [PrimaryKey]
    public int Id { get; set; }
    
    public string Name { get; set; } = "";
    
    public decimal Price { get; set; }
    
    public int Stock { get; set; }
}

// 2. Define a DbContext for SQLite
[StaticDbContext(0)] // 0 = SQLite
public partial class StoreDbContext : StaticDbContext
{
    public StaticSet<Product> Products { get; }
}

// 3. Main program
class Program
{
    static async Task Main(string[] args)
    {
        // Use an in‑memory SQLite database for simplicity
        string connectionString = "Data Source=:memory:";
        using var db = new StoreDbContext(connectionString);
        
        Console.WriteLine("Basic CRUD operations with SimpleORMDotNet");
        Console.WriteLine("===========================================\n");
        
        // Create a product
        var newProduct = new Product
        {
            Name = "Wireless Mouse",
            Price = 29.99m,
            Stock = 50
        };
        
        db.Products.Add(newProduct);
        int changes = await db.SaveChangesAsync();
        Console.WriteLine($"Added product, changes saved: {changes}");
        Console.WriteLine($"New product ID: {newProduct.Id}\n");
        
        // Query products
        var products = await db.Products.ToListAsync();
        Console.WriteLine($"Total products in database: {products.Count}");
        foreach (var p in products)
        {
            Console.WriteLine($"  - {p.Name} (${p.Price}), Stock: {p.Stock}");
        }
        
        // Update a product
        if (products.Count > 0)
        {
            var product = products[0];
            product.Price *= 0.9m; // 10% discount
            db.Products.Update(product);
            changes = await db.SaveChangesAsync();
            Console.WriteLine($"\nUpdated product price, changes saved: {changes}");
        }
        
        // Delete a product (if there is at least one)
        if (products.Count > 0)
        {
            var product = products[0];
            db.Products.Delete(product);
            changes = await db.SaveChangesAsync();
            Console.WriteLine($"Deleted product, changes saved: {changes}");
        }
        
        // Raw SQL query
        var expensiveProducts = await db.Products
            .FromSqlInterpolatedAsync($"SELECT * FROM Products WHERE Price > {20}")
            .ToListAsync();
        Console.WriteLine($"\nProducts with price > $20: {expensiveProducts.Count}");
        
        Console.WriteLine("\nSample completed successfully.");
    }
}