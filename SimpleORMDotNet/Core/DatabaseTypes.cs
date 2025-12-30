namespace SimpleORMDotNet.Core;

/// <summary>
/// Defines database type identifiers used throughout SimpleORMDotNet.
/// </summary>
public enum DatabaseType
{
    /// <summary>SQLite database (file-based).</summary>
    Sqlite = 0,
    
    /// <summary>PostgreSQL database.</summary>
    Postgres = 1,

    /// <summary>Apache Cassandra (NoSQL).</summary>
    Cassandra = 3,
    
    /// <summary>MongoDB (NoSQL).</summary>
    MongoDB = 4,
    
    /// <summary>CouchDB (NoSQL).</summary>
    CouchDB = 5,
    
    /// <summary>Azure SQL / SQL Server.</summary>
    SqlServer = 6,

    /// <summary>Amazon Aurora / MySQL.</summary>
    MySql = 7,

    /// <summary>Elasticsearch (full-text search engine with SQL API support).</summary>
    Elasticsearch = 8,

    /// <summary>Redis (key-value store, caching - LIMITED: primary key operations only).</summary>
    Redis = 9
}

/// <summary>
/// Helper methods for database types (port, name, etc.)
/// </summary>
public static class DatabaseTypes
{
    /// <summary>
    /// Gets the default network port for a given database type.
    /// </summary>
    /// <param name="databaseType">Database type constant.</param>
    /// <returns>Default port number, or 0 if not applicable.</returns>
    public static int GetDefaultPort(DatabaseType databaseType) => databaseType switch
    {
        DatabaseType.Postgres => 5432,
        DatabaseType.Cassandra => 9042,
        DatabaseType.MongoDB => 27017,
        DatabaseType.CouchDB => 5984,
        DatabaseType.SqlServer => 1433,
        DatabaseType.MySql => 3306,
        DatabaseType.Elasticsearch => 9200,
        DatabaseType.Redis => 6379,
        _ => 0 // SQLite has no network port
    };
    
    /// <summary>
    /// Gets a human-readable name for the database type.
    /// </summary>
    public static string GetName(DatabaseType databaseType) => databaseType switch
    {
        DatabaseType.Sqlite => "SQLite",
        DatabaseType.Postgres => "PostgreSQL",
        DatabaseType.Cassandra => "Cassandra",
        DatabaseType.MongoDB => "MongoDB",
        DatabaseType.CouchDB => "CouchDB",
        DatabaseType.SqlServer => "SQL Server",
        DatabaseType.MySql => "MySQL",
        DatabaseType.Elasticsearch => "Elasticsearch",
        DatabaseType.Redis => "Redis",
        _ => "Unknown"
    };
    
    // Backwards compatibility: integer overloads (obsolete)
    /// <summary>
    /// Gets the default network port for a given database type integer.
    /// </summary>
    [Obsolete("Use GetDefaultPort(DatabaseType) instead.")]
    public static int GetDefaultPort(int databaseType) => GetDefaultPort((DatabaseType)databaseType);
    
    /// <summary>
    /// Gets a human-readable name for the database type integer.
    /// </summary>
    [Obsolete("Use GetName(DatabaseType) instead.")]
    public static string GetName(int databaseType) => GetName((DatabaseType)databaseType);
    
    // Constants for backwards compatibility (deprecated)
    /// <summary>SQLite database (file-based).</summary>
    [Obsolete("Use DatabaseType.Sqlite instead.")]
    public const int Sqlite = 0;
    
    /// <summary>PostgreSQL database.</summary>
    [Obsolete("Use DatabaseType.Postgres instead.")]
    public const int Postgres = 1;

    /// <summary>Apache Cassandra (NoSQL).</summary>
    [Obsolete("Use DatabaseType.Cassandra instead.")]
    public const int Cassandra = 3;
    
    /// <summary>MongoDB (NoSQL).</summary>
    [Obsolete("Use DatabaseType.MongoDB instead.")]
    public const int MongoDB = 4;
    
    /// <summary>CouchDB (NoSQL).</summary>
    [Obsolete("Use DatabaseType.CouchDB instead.")]
    public const int CouchDB = 5;
    
    /// <summary>Azure SQL / SQL Server.</summary>
    [Obsolete("Use DatabaseType.SqlServer instead.")]
    public const int SqlServer = 6;
    
    /// <summary>Amazon Aurora / MySQL.</summary>
    [Obsolete("Use DatabaseType.MySql instead.")]
    public const int MySql = 7;
}