# Elasticsearch Guide

Complete guide to using Elasticsearch (Type 8) with SimpleORMDotNet for full-text search and analytics.

---

## Overview

**Elasticsearch** is a distributed search and analytics engine built on Apache Lucene. SimpleORMDotNet implements native support using Elasticsearch's SQL API over HTTP REST.

### Key Features
- ✅ Full-text search capabilities
- ✅ Real-time indexing and search
- ✅ Distributed and scalable
- ✅ Aggregations and analytics
- ✅ Native HTTP REST protocol (zero dependencies)
- ✅ 100% AOT-compatible

### Requirements
- **Elasticsearch 6.3+** (SQL API support required)
- HTTP/HTTPS endpoint

---

## Quick Start

### 1. Connection String

```csharp
// Basic connection
var options = new DbContextOptionsBuilder()
    .UseConnectionString("http://localhost:9200")
    .UseDatabaseType(8) // Elasticsearch
    .Build();

// With authentication
var options = new DbContextOptionsBuilder()
    .UseConnectionString("http://elastic:password@localhost:9200")
    .UseDatabaseType(8)
    .Build();

// HTTPS with API key
var options = new DbContextOptionsBuilder()
    .UseConnectionString("https://my-cluster.es.io:9200?apikey=YOUR_API_KEY")
    .UseDatabaseType(8)
    .Build();
```

### 2. Define Entities

```csharp
using SimpleORMDotNet.Attributes;

public class Article
{
    [PrimaryKey]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = "";

    public string Content { get; set; } = "";

    public string[] Tags { get; set; } = Array.Empty<string>();

    public DateTime PublishedAt { get; set; }

    public string Author { get; set; } = "";
}
```

### 3. Create DbContext

```csharp
[StaticDbContext(8)] // Elasticsearch
public partial class SearchDbContext : StaticDbContext
{
    public StaticSet<Article> Articles { get; set; } = null!;
}
```

### 4. Basic Usage

```csharp
await using var db = new SearchDbContext("http://localhost:9200");

// Create (INSERT)
db.Articles.Add(new Article
{
    Title = "Getting Started with SimpleORM",
    Content = "This is a comprehensive guide to using SimpleORMDotNet...",
    Tags = new[] { "csharp", "orm", "tutorial" },
    PublishedAt = DateTime.UtcNow,
    Author = "John Doe"
});
await db.SaveChangesAsync();

// Read (SELECT)
var articles = await db.Articles
    .Where(a => a.Tags.Contains("csharp"))
    .ToListAsync();

// Update
var article = await db.Articles.FindAsync("article-123");
if (article != null)
{
    article.Title = "Updated Title";
    await db.SaveChangesAsync();
}

// Delete
db.Articles.Remove(article);
await db.SaveChangesAsync();
```

---

## How It Works

### Index Mapping

Elasticsearch stores data in **indices** (similar to database tables). SimpleORMDotNet automatically maps:

- **Entity class name** → Index name (lowercase by convention)
- **Properties** → Index fields
- **PrimaryKey property** → Document `_id`

Example:
```csharp
public class Article { ... }  →  Index: "articles"
public class LogEntry { ... } →  Index: "logentries"
```

Override with `[Table]` attribute:
```csharp
[Table("blog_posts")]
public class Article { ... }  →  Index: "blog_posts"
```

### SQL API Translation

SimpleORMDotNet uses Elasticsearch's SQL API to translate LINQ queries:

```csharp
// LINQ Query
var results = await db.Articles
    .Where(a => a.Author == "John" && a.PublishedAt > DateTime.Today)
    .ToListAsync();

// Translates to SQL (sent to Elasticsearch SQL API)
SELECT * FROM articles
WHERE Author = 'John' AND PublishedAt > '2025-12-30'
```

The SQL API endpoint is: `POST /_sql?format=json`

---

## Full-Text Search

### Basic Text Search

```csharp
// Search in all text fields (uses SQL LIKE)
var articles = await db.Articles
    .Where(a => a.Content.Contains("SimpleORM"))
    .ToListAsync();
```

### Case-Insensitive Search

```csharp
var articles = await db.Articles
    .Where(a => a.Title.ToLower().Contains("tutorial"))
    .ToListAsync();
```

### Multi-Field Search

```csharp
var articles = await db.Articles
    .Where(a => a.Title.Contains("ORM") || a.Content.Contains("ORM"))
    .ToListAsync();
```

### Advanced Full-Text (Raw SQL)

For advanced Elasticsearch queries (fuzzy matching, scoring, etc.), use raw SQL:

```csharp
var query = @"
SELECT * FROM articles
WHERE MATCH(content, 'SimpleORM tutorial', 'operator=or;fuzziness=AUTO')
";

var articles = await db.Articles.FromSqlRawAsync(query, Array.Empty<object>());
```

---

## Aggregations

Elasticsearch excels at aggregations. Use raw SQL for complex analytics:

### Count by Field

```csharp
var query = @"
SELECT Author, COUNT(*) as ArticleCount
FROM articles
GROUP BY Author
ORDER BY ArticleCount DESC
";

// Note: You'll need to execute this as raw SQL and map to a result class
// (StaticSet<T> expects entity type, so create a custom method or use FromSqlRaw)
```

### Date Histogram

```csharp
var query = @"
SELECT
  DATE_TRUNC('month', PublishedAt) as Month,
  COUNT(*) as Count
FROM articles
GROUP BY Month
ORDER BY Month DESC
";
```

### Terms Aggregation (Top Tags)

```csharp
// Note: Array aggregations require Elasticsearch Query DSL (not SQL)
// Use raw HTTP requests for advanced scenarios
```

---

## Filtering and Sorting

### Range Queries

```csharp
var recent = await db.Articles
    .Where(a => a.PublishedAt >= DateTime.UtcNow.AddDays(-7))
    .ToListAsync();
```

### Multiple Conditions

```csharp
var filtered = await db.Articles
    .Where(a =>
        a.Author == "John" &&
        a.PublishedAt >= DateTime.Today &&
        a.Tags.Contains("tutorial")
    )
    .ToListAsync();
```

### Sorting

```csharp
var sorted = await db.Articles
    .OrderByDescending(a => a.PublishedAt)
    .Take(10)
    .ToListAsync();
```

---

## Bulk Operations

Elasticsearch is optimized for bulk indexing:

```csharp
var articles = new List<Article>();
for (int i = 0; i < 1000; i++)
{
    articles.Add(new Article
    {
        Title = $"Article {i}",
        Content = $"Content for article {i}",
        PublishedAt = DateTime.UtcNow
    });
}

// AddRange uses bulk API under the hood
db.Articles.AddRange(articles);
await db.SaveChangesAsync();
```

---

## Index Management

### Create Index with Mapping

Elasticsearch dynamically creates indices, but you can control mappings with raw HTTP:

```csharp
// Use raw HTTP client to create index with custom mapping
// (Outside SimpleORM scope, but possible via HttpClient)
```

### Delete Index

```csharp
// Use Elasticsearch HTTP API directly
// DELETE /articles
```

### Reindex Data

```csharp
// Use Elasticsearch Reindex API
// POST /_reindex
```

---

## Real-World Examples

### Example 1: Log Search

```csharp
public class LogEntry
{
    [PrimaryKey]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public DateTime Timestamp { get; set; }
    public string Level { get; set; } = "";
    public string Message { get; set; } = "";
    public string Source { get; set; } = "";
}

[StaticDbContext(8)]
public partial class LogDbContext : StaticDbContext
{
    public StaticSet<LogEntry> Logs { get; set; } = null!;
}

// Search logs
await using var db = new LogDbContext("http://localhost:9200");

var errors = await db.Logs
    .Where(log =>
        log.Level == "ERROR" &&
        log.Timestamp >= DateTime.UtcNow.AddHours(-1)
    )
    .OrderByDescending(log => log.Timestamp)
    .ToListAsync();
```

### Example 2: Product Catalog

```csharp
public class Product
{
    [PrimaryKey]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [Required]
    public string Name { get; set; } = "";

    public string Description { get; set; } = "";

    public decimal Price { get; set; }

    public string Category { get; set; } = "";

    public string[] Features { get; set; } = Array.Empty<string>();
}

[StaticDbContext(8)]
public partial class CatalogDbContext : StaticDbContext
{
    public StaticSet<Product> Products { get; set; } = null!;
}

// Search products
await using var db = new CatalogDbContext("http://localhost:9200");

var products = await db.Products
    .Where(p =>
        p.Category == "Electronics" &&
        p.Price <= 1000 &&
        p.Description.Contains("wireless")
    )
    .ToListAsync();
```

### Example 3: E-Commerce Search with Facets

```csharp
// Get products matching search term
var searchTerm = "laptop";
var products = await db.Products
    .Where(p =>
        p.Name.Contains(searchTerm) ||
        p.Description.Contains(searchTerm)
    )
    .Take(20)
    .ToListAsync();

// Get facet counts (use raw SQL for aggregations)
var categoryCountsQuery = @"
SELECT Category, COUNT(*) as Count
FROM products
WHERE Name LIKE '%laptop%' OR Description LIKE '%laptop%'
GROUP BY Category
ORDER BY Count DESC
";
```

---

## Limitations

### No Traditional Transactions
Elasticsearch is eventually consistent and does not support ACID transactions:
```csharp
// This will NOT fail, but transactions are no-ops
await db.BeginTransactionAsync();
db.Articles.Add(article);
await db.SaveChangesAsync();
await db.CommitAsync(); // Does nothing in Elasticsearch
```

### No JOINs
Elasticsearch does not support traditional SQL JOINs. Use denormalization or separate queries:
```csharp
// ❌ This will NOT work
var query = db.Articles.Join(db.Authors, ...); // Not supported

// ✅ Use denormalization instead
public class Article
{
    public string AuthorId { get; set; }
    public string AuthorName { get; set; } // Denormalized
}
```

### Limited UPDATE/DELETE Performance
Elasticsearch is optimized for indexing, not updates:
- Updates require re-indexing the entire document
- Bulk deletes can be slow

**Best Practice**: Use Elasticsearch for search, primary SQL database for writes.

### SQL API Limitations
Not all Elasticsearch features are available via SQL API:
- ❌ Fuzzy queries (use MATCH with fuzziness)
- ❌ Nested object queries
- ❌ Complex aggregations
- ✅ Use Elasticsearch Query DSL for advanced scenarios (via raw HTTP)

---

## Performance Tips

### 1. Bulk Indexing
Always use `AddRange` for multiple documents:
```csharp
// ✅ Good
db.Articles.AddRange(articles);
await db.SaveChangesAsync();

// ❌ Bad
foreach (var article in articles)
{
    db.Articles.Add(article);
    await db.SaveChangesAsync(); // Too many round trips
}
```

### 2. Use Pagination
Elasticsearch is not optimized for deep pagination:
```csharp
// ✅ Good (first 100 results)
var page1 = await db.Articles.Take(100).ToListAsync();

// ⚠️ Slow (skip 10,000 results)
var deepPage = await db.Articles.Skip(10000).Take(100).ToListAsync();
```

Use `search_after` for deep pagination (requires raw API).

### 3. Filter Before Full-Text Search
Apply filters first to reduce search scope:
```csharp
// ✅ Good
var results = await db.Articles
    .Where(a => a.Category == "Tech") // Filter first
    .Where(a => a.Content.Contains("tutorial")) // Then search
    .ToListAsync();
```

### 4. Use Keyword Fields for Exact Matches
Elasticsearch uses text analysis by default. For exact matches, ensure fields are mapped as `keyword` type (outside SimpleORM scope, requires index mapping).

---

## Connection Options

### Basic Authentication
```csharp
"http://username:password@localhost:9200"
```

### API Key Authentication
```csharp
"https://cluster.es.io:9200?apikey=YOUR_API_KEY"
```

### Custom Headers (via connection string)
```csharp
// Not directly supported - use HttpClient configuration if needed
// (Extend ElasticsearchClient for custom headers)
```

---

## Troubleshooting

### Error: "SQL API not available"
**Solution**: Upgrade to Elasticsearch 6.3+ or use Elasticsearch Query DSL directly.

### Error: "Index not found"
**Solution**: Elasticsearch auto-creates indices on first insert. Ensure `SaveChangesAsync` is called.

### Slow Search Performance
**Solutions**:
- Use filters to narrow scope
- Optimize index mappings (text vs keyword fields)
- Increase shard count for large indices
- Use pagination instead of large result sets

### Document Not Found After Insert
**Solution**: Elasticsearch has a 1-second refresh interval. Wait 1 second or force refresh:
```csharp
// Wait for refresh
await db.SaveChangesAsync();
await Task.Delay(1000); // Wait for refresh

// Or use Elasticsearch Refresh API (outside SimpleORM)
```

---

## Advanced: Raw Query DSL

For advanced Elasticsearch features, use raw HTTP:

```csharp
using System.Net.Http;
using System.Text.Json;

var httpClient = new HttpClient();
var queryDsl = new
{
    query = new
    {
        match = new
        {
            content = new
            {
                query = "SimpleORM tutorial",
                fuzziness = "AUTO"
            }
        }
    }
};

var json = JsonSerializer.Serialize(queryDsl);
var content = new StringContent(json, Encoding.UTF8, "application/json");
var response = await httpClient.PostAsync("http://localhost:9200/articles/_search", content);
var result = await response.Content.ReadAsStringAsync();
```

---

## Best Practices

1. ✅ **Use Elasticsearch for search, SQL for writes**: Maintain primary data in PostgreSQL/MySQL, index in Elasticsearch for search
2. ✅ **Denormalize data**: Elasticsearch performs best with flat documents (no JOINs)
3. ✅ **Use bulk operations**: AddRange is 10-100x faster than individual adds
4. ✅ **Plan your mappings**: Define text vs keyword fields upfront for optimal search
5. ✅ **Monitor index size**: Elasticsearch indexes consume more disk than SQL tables
6. ✅ **Use time-based indices**: For logs, create daily/monthly indices (e.g., logs-2025-12-30)

---

## Next Steps

- [Supported Databases](Supported-Databases) - All 9 databases overview
- [Configuration](Configuration) - Advanced connection options
- [Performance](Performance) - Benchmarks and optimization
- [Bulk Operations](Bulk-Operations) - High-performance bulk indexing

---

## Resources

- [Elasticsearch SQL Documentation](https://www.elastic.co/guide/en/elasticsearch/reference/current/xpack-sql.html)
- [Elasticsearch Query DSL](https://www.elastic.co/guide/en/elasticsearch/reference/current/query-dsl.html)
- [Elasticsearch Performance Tuning](https://www.elastic.co/guide/en/elasticsearch/reference/current/tune-for-search-speed.html)

---

*Last Updated: 2025-12-30*
