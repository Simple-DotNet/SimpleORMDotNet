namespace SimpleORMDotNet_Generator;

public static class DialectHelper
{
    /// <summary>
    /// Returns the appropriate parameter placeholder for the given database type and parameter index.
    /// </summary>
    public static string GetParameterName(int dbType, int index)
    {
        return dbType switch
        {
            // SQLite
            0 => $"@p{index}",
            
            // PostgreSQL
            1 => $"${index + 1}",
            
            // Oracle
            2 => $":p{index}",
            
            // Cassandra (CQL uses positional ?)
            3 => "?",
            
            // MongoDB (not used, but provide a placeholder)
            4 => $"@p{index}",
            
            // CouchDB (not used, but provide a placeholder)
            5 => $"@p{index}",
            
            // SQL Server / Azure SQL
            6 => $"@p{index}",
            
            // MySQL / Amazon Aurora
            7 => "?",
            
            // Fallback for unknown databases
            _ => $"@p{index}"
        };
    }
    
    /// <summary>
    /// Determines whether the database uses positional parameters (like ?) where order matters.
    /// If true, the generator must ensure parameters are passed in the correct order.
    /// </summary>
    public static bool UsesPositionalParameters(int dbType) => dbType switch
    {
        3 => true, // Cassandra
        7 => true, // MySQL
        _ => false
    };
}