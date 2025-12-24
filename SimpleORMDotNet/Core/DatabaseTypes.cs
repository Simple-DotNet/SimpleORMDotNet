namespace SimpleORMDotNet.Core;

/// <summary>
/// Defines constants for database type identifiers used throughout SimpleORMDotNet.
/// </summary>
public static class DatabaseTypes
{
    /// <summary>SQLite database (file-based).</summary>
    public const int Sqlite = 0;
    
    /// <summary>PostgreSQL database.</summary>
    public const int Postgres = 1;
    
    /// <summary>Oracle database.</summary>
    public const int Oracle = 2;
    
    /// <summary>Apache Cassandra (NoSQL).</summary>
    public const int Cassandra = 3;
    
    /// <summary>MongoDB (NoSQL).</summary>
    public const int MongoDB = 4;
    
    /// <summary>CouchDB (NoSQL).</summary>
    public const int CouchDB = 5;
    
    /// <summary>Azure SQL / SQL Server.</summary>
    public const int SqlServer = 6;
    
    /// <summary>Amazon Aurora / MySQL.</summary>
    public const int MySql = 7;
    
    /// <summary>
    /// Gets the default network port for a given database type.
    /// </summary>
    /// <param name="databaseType">Database type constant.</param>
    /// <returns>Default port number, or 0 if not applicable.</returns>
    public static int GetDefaultPort(int databaseType) => databaseType switch
    {
        Postgres => 5432,
        Oracle => 1521,
        Cassandra => 9042,
        MongoDB => 27017,
        CouchDB => 5984,
        SqlServer => 1433,
        MySql => 3306,
        _ => 0 // SQLite has no network port
    };
    
    /// <summary>
    /// Gets a human-readable name for the database type.
    /// </summary>
    public static string GetName(int databaseType) => databaseType switch
    {
        Sqlite => "SQLite",
        Postgres => "PostgreSQL",
        Oracle => "Oracle",
        Cassandra => "Cassandra",
        MongoDB => "MongoDB",
        CouchDB => "CouchDB",
        SqlServer => "SQL Server",
        MySql => "MySQL",
        _ => "Unknown"
    };
}