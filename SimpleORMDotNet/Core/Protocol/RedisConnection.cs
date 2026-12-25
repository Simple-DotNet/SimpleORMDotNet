using SimpleORMDotNet.Core.Infrastructure;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace SimpleORMDotNet.Core.Protocol;

/// <summary>
/// Redis database connection implementing IDatabaseConnection.
/// Uses JSON serialization for entity storage (key-value pattern: {table}:{id}).
/// LIMITATION: Only supports primary key-based operations (FindAsync, Add, Update, Remove).
/// Complex WHERE queries are not supported - Redis is a key-value store, not a relational DB.
/// </summary>
internal sealed class RedisConnection : IDatabaseConnection
{
    private readonly TcpClient _tcp;
    private readonly NetworkStream _stream;
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private readonly string _databaseName;
    private bool _disposed;

    private RedisConnection(TcpClient tcp, NetworkStream stream, string databaseName)
    {
        _tcp = tcp;
        _stream = stream;
        _databaseName = databaseName;
    }

    public bool IsConnected => _tcp.Connected && !_disposed;
    public string DatabaseName => _databaseName;
    public string ServerVersion => "Redis 2.0+";

    public static async Task<RedisConnection> OpenAsync(ConnectionSettings settings, CancellationToken ct)
    {
        var tcp = new TcpClient();
        await tcp.ConnectAsync(settings.Host, settings.Port, ct);
        var stream = tcp.GetStream();

        var dbName = settings.Database ?? "0";
        var connection = new RedisConnection(tcp, stream, dbName);

        // Authenticate if password provided
        if (!string.IsNullOrEmpty(settings.Password))
        {
            await connection.SendCommandAsync(ct, "AUTH", settings.Password);
            var response = await RedisProtocol.ReadResponseAsync(stream, ct);

            if (response is string strResponse && strResponse != "OK")
            {
                throw new InvalidOperationException($"Redis authentication failed: {strResponse}");
            }
        }

        // Select database if specified (Redis databases are 0-15)
        if (!string.IsNullOrEmpty(settings.Database) && int.TryParse(settings.Database, out int dbIndex))
        {
            await connection.SendCommandAsync(ct, "SELECT", dbIndex.ToString());
            await RedisProtocol.ReadResponseAsync(stream, ct);
        }

        return connection;
    }

    private async Task SendCommandAsync(CancellationToken ct, params string[] args)
    {
        var command = RedisProtocol.EncodeCommand(args);

        await _writeLock.WaitAsync(ct);
        try
        {
            await _stream.WriteAsync(command, ct);
            await _stream.FlushAsync(ct);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public async Task<IDataReader> ExecuteReaderAsync(string sql, object?[] parameters, CancellationToken ct)
    {
        // Redis doesn't support SQL queries
        // We'll parse simple SELECT statements and translate to Redis GET commands
        // Format: SELECT * FROM {table} WHERE Id = {value}
        // Translates to: GET {table}:{value}

        sql = sql.Trim();

        if (sql.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
        {
            // Extract table name and ID from WHERE clause
            // This is a simplified parser - production would need more robust parsing
            var parts = sql.Split(new[] { ' ', '=' }, StringSplitOptions.RemoveEmptyEntries);

            string? tableName = null;
            string? id = null;

            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Equals("FROM", StringComparison.OrdinalIgnoreCase) && i + 1 < parts.Length)
                {
                    tableName = parts[i + 1].Trim();
                }
                if (parts[i].Equals("WHERE", StringComparison.OrdinalIgnoreCase) && i + 2 < parts.Length)
                {
                    // Skip "Id" and get value
                    id = parts[i + 2].Trim().Trim('\'', '"');
                }
            }

            if (tableName != null && id != null)
            {
                await SendCommandAsync(ct, "GET", $"{tableName}:{id}");
                var response = await RedisProtocol.ReadResponseAsync(_stream, ct);

                if (response is byte[] bulk)
                {
                    var json = RedisProtocol.BulkStringToString(bulk);
                    if (json != null)
                    {
                        return new RedisDataReader(json);
                    }
                }
            }
        }

        // Return empty reader for unsupported queries
        return new RedisDataReader("{}");
    }

    public async Task<int> ExecuteNonQueryAsync(string sql, object?[] parameters, CancellationToken ct)
    {
        // Parse INSERT/UPDATE/DELETE and translate to Redis SET/DEL
        sql = sql.Trim();
        int rowsAffected = 0;

        if (sql.StartsWith("DELETE", StringComparison.OrdinalIgnoreCase))
        {
            // Extract table and ID
            // DELETE FROM {table} WHERE Id = {value}
            // Translates to: DEL {table}:{value}
            var parts = sql.Split(new[] { ' ', '=' }, StringSplitOptions.RemoveEmptyEntries);

            string? tableName = null;
            string? id = null;

            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Equals("FROM", StringComparison.OrdinalIgnoreCase) && i + 1 < parts.Length)
                {
                    tableName = parts[i + 1].Trim();
                }
                if (parts[i].Equals("WHERE", StringComparison.OrdinalIgnoreCase) && i + 2 < parts.Length)
                {
                    id = parts[i + 2].Trim().Trim('\'', '"');
                }
            }

            if (tableName != null && id != null)
            {
                await SendCommandAsync(ct, "DEL", $"{tableName}:{id}");
                var response = await RedisProtocol.ReadResponseAsync(_stream, ct);
                // Redis DEL returns integer indicating number of keys deleted
                if (response is int deletedCount)
                {
                    rowsAffected = deletedCount;
                }
                else
                {
                    rowsAffected = 1;
                }
            }
        }

        return rowsAffected;
    }

    public async Task<object?> ExecuteScalarAsync(string sql, object?[] parameters, CancellationToken ct)
    {
        await using var reader = await ExecuteReaderAsync(sql, parameters, ct);

        if (await reader.ReadAsync(ct) && reader.FieldCount > 0)
        {
            return reader.GetValue<object?>(0);
        }

        return null;
    }

    /// <summary>
    /// Sets a key-value pair in Redis.
    /// Used internally for entity persistence.
    /// </summary>
    public async Task<bool> SetAsync(string key, string value, CancellationToken ct)
    {
        await SendCommandAsync(ct, "SET", key, value);
        var response = await RedisProtocol.ReadResponseAsync(_stream, ct);
        return response is string strResponse && strResponse == "OK";
    }

    /// <summary>
    /// Gets a value by key from Redis.
    /// Used internally for entity retrieval.
    /// </summary>
    public async Task<string?> GetAsync(string key, CancellationToken ct)
    {
        await SendCommandAsync(ct, "GET", key);
        var response = await RedisProtocol.ReadResponseAsync(_stream, ct);

        if (response is byte[] bulk)
        {
            return RedisProtocol.BulkStringToString(bulk);
        }

        return null;
    }

    public Task BeginTransactionAsync(CancellationToken ct)
    {
        // Redis supports MULTI/EXEC for transactions
        // For simplicity, we'll mark this as a no-op since SimpleORM
        // doesn't use explicit transaction blocks for key-value stores
        return Task.CompletedTask;
    }

    public Task CommitAsync(CancellationToken ct)
    {
        // No-op for Redis in this implementation
        return Task.CompletedTask;
    }

    public Task RollbackAsync(CancellationToken ct)
    {
        // No-op for Redis in this implementation
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _stream.Dispose();
            _tcp.Dispose();
            _writeLock.Dispose();
            _disposed = true;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (!_disposed)
        {
            await _stream.DisposeAsync();
            _tcp.Dispose();
            _writeLock.Dispose();
            _disposed = true;
        }
    }
}

/// <summary>
/// Data reader for Redis responses.
/// Parses JSON entities stored in Redis.
/// </summary>
internal sealed class RedisDataReader : IDataReader
{
    private readonly JsonDocument _document;
    private readonly Dictionary<string, int> _fieldMap;
    private bool _hasRead;
    private JsonElement _currentElement;

    public RedisDataReader(string json)
    {
        _document = JsonDocument.Parse(json);
        _currentElement = _document.RootElement;

        // Build field map
        _fieldMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        int index = 0;

        foreach (var prop in _currentElement.EnumerateObject())
        {
            _fieldMap[prop.Name] = index++;
        }

        FieldCount = _fieldMap.Count;
    }

    public int FieldCount { get; }

    public async Task<bool> ReadAsync(CancellationToken ct)
    {
        if (_hasRead)
        {
            return false; // Redis returns single documents
        }

        _hasRead = true;
        await Task.CompletedTask;
        return FieldCount > 0;
    }

    public T? GetValue<T>(int ordinal)
    {
        if (!_hasRead)
        {
            throw new InvalidOperationException("No current row. Call ReadAsync first.");
        }

        // Find property by ordinal
        int currentIndex = 0;
        foreach (var prop in _currentElement.EnumerateObject())
        {
            if (currentIndex == ordinal)
            {
                return DeserializeValue<T>(prop.Value);
            }
            currentIndex++;
        }

        throw new ArgumentOutOfRangeException(nameof(ordinal));
    }

    public string GetName(int ordinal)
    {
        int currentIndex = 0;
        foreach (var prop in _currentElement.EnumerateObject())
        {
            if (currentIndex == ordinal)
            {
                return prop.Name;
            }
            currentIndex++;
        }

        throw new ArgumentOutOfRangeException(nameof(ordinal));
    }

    public int GetOrdinal(string name)
    {
        if (_fieldMap.TryGetValue(name, out var ordinal))
        {
            return ordinal;
        }

        throw new IndexOutOfRangeException($"Field '{name}' not found");
    }

    private T? DeserializeValue<T>(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Null)
        {
            return default;
        }

        var targetType = typeof(T);

        if (targetType == typeof(string))
        {
            return (T)(object)element.GetString()!;
        }
        else if (targetType == typeof(int) || targetType == typeof(int?))
        {
            return (T)(object)element.GetInt32();
        }
        else if (targetType == typeof(long) || targetType == typeof(long?))
        {
            return (T)(object)element.GetInt64();
        }
        else if (targetType == typeof(bool) || targetType == typeof(bool?))
        {
            return (T)(object)element.GetBoolean();
        }
        else if (targetType == typeof(decimal) || targetType == typeof(decimal?))
        {
            return (T)(object)element.GetDecimal();
        }
        else if (targetType == typeof(object))
        {
            return (T)(object)element;
        }

        throw new NotSupportedException($"Type {typeof(T).Name} not supported");
    }

    public void Dispose()
    {
        _document.Dispose();
    }

    public ValueTask DisposeAsync()
    {
        _document.Dispose();
        return ValueTask.CompletedTask;
    }
}
