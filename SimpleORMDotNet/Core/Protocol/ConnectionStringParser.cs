using SimpleORMDotNet.Core.Events;

namespace SimpleORMDotNet.Core.Protocol;

public readonly struct ConnectionSettings
{
    public string Host { get; init; }
    public int Port { get; init; }
    public string User { get; init; }
    public string Password { get; init; }
    public string Database { get; init; }
}

internal static class ConnectionStringParser
{
    public static ConnectionSettings Parse(string connectionString, int dbType)
    {
        DatabaseEvents.OnLog(LogLevel.Debug, $"Parsing connection string for database type {dbType}...");
        ReadOnlySpan<char> span = connectionString.AsSpan();
        string host = "127.0.0.1";
        int port = GetDefaultPort(dbType);
        string user = "";
        string password = "";
        string database = "";

        int start = 0;
        while (start < span.Length)
        {
            int delimiter = span[start..].IndexOf(';');
            int end = delimiter == -1 ? span.Length : start + delimiter;
            ReadOnlySpan<char> pair = span[start..end];

            int eqIndex = pair.IndexOf('=');
            if (eqIndex != -1)
            {
                ReadOnlySpan<char> key = pair[..eqIndex].Trim();
                ReadOnlySpan<char> value = pair[(eqIndex + 1)..].Trim();

                // For SQLite, Data Source maps to Database, not Host
                if (key.Equals("Data Source", StringComparison.OrdinalIgnoreCase))
                {
                    if (dbType == 0) // SQLite
                        database = value.ToString();
                    else
                        host = value.ToString();
                }
                else if (key.Equals("Host", StringComparison.OrdinalIgnoreCase) || key.Equals("Server", StringComparison.OrdinalIgnoreCase))
                {
                    host = value.ToString();
                }
                else if (key.Equals("Port", StringComparison.OrdinalIgnoreCase))
                {
                    port = int.Parse(value);
                }
                else if (key.Equals("User", StringComparison.OrdinalIgnoreCase) || key.Equals("User Id", StringComparison.OrdinalIgnoreCase) || key.Equals("Uid", StringComparison.OrdinalIgnoreCase))
                {
                    user = value.ToString();
                }
                else if (key.Equals("Password", StringComparison.OrdinalIgnoreCase) || key.Equals("Pwd", StringComparison.OrdinalIgnoreCase))
                {
                    password = value.ToString();
                }
                else if (key.Equals("Database", StringComparison.OrdinalIgnoreCase) || key.Equals("Initial Catalog", StringComparison.OrdinalIgnoreCase))
                {
                    database = value.ToString();
                }
            }

            start = end + 1;
        }

        DatabaseEvents.OnLog(LogLevel.Debug, $"Successfully parsed connection settings. Host: {host}, Database: {database}");

        return new ConnectionSettings
        {
            Host = host,
            Port = port,
            User = user,
            Password = password,
            Database = database
        };
    }

    private static int GetDefaultPort(int dbType) => dbType switch
    {
        1 => 5432, // Postgres
        2 => 1521, // Oracle
        3 => 9042, // Cassandra
        4 => 27017, // MongoDB
        5 => 5984, // CouchDB
        _ => 0
    };
}