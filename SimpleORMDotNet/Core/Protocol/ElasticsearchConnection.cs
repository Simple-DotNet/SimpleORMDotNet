using SimpleORMDotNet.Core.Infrastructure;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace SimpleORMDotNet.Core.Protocol;

/// <summary>
/// Elasticsearch database connection implementing IDatabaseConnection.
/// Uses SQL API for query translation (requires Elasticsearch 6.3+).
/// Maps: Index = Table, Document = Row, Field = Column.
/// </summary>
internal sealed class ElasticsearchConnection : IDatabaseConnection
{
    private readonly ElasticsearchClient _client;
    private readonly string _defaultIndex;
    private bool _disposed;

    private ElasticsearchConnection(ElasticsearchClient client, string defaultIndex)
    {
        _client = client;
        _defaultIndex = defaultIndex;
    }

    public bool IsConnected => !_disposed;
    public string DatabaseName => _defaultIndex;
    public string ServerVersion => "Elasticsearch 6.3+";

    public static async Task<ElasticsearchConnection> OpenAsync(ConnectionSettings settings, CancellationToken ct)
    {
        var client = new ElasticsearchClient(
            settings.Host,
            settings.Port,
            settings.User,
            settings.Password);

        var defaultIndex = settings.Database ?? "default";

        // Ensure default index exists
        if (!await client.IndexExistsAsync(defaultIndex, ct))
        {
            await client.CreateIndexAsync(defaultIndex, null, ct);
        }

        return new ElasticsearchConnection(client, defaultIndex);
    }

    public async Task<IDataReader> ExecuteReaderAsync(string sql, object?[] parameters, CancellationToken ct)
    {
        // Elasticsearch SQL API doesn't support parameterized queries the same way
        // We'll do simple parameter substitution for now
        string query = sql;
        for (int i = 0; i < parameters.Length; i++)
        {
            var paramValue = parameters[i]?.ToString() ?? "NULL";
            // Escape single quotes
            if (parameters[i] is string)
            {
                paramValue = $"'{paramValue.Replace("'", "''")}'";
            }
            query = query.Replace($"@p{i}", paramValue)
                         .Replace($"${i + 1}", paramValue)  // PostgreSQL style
                         .Replace($"?", paramValue);         // Generic placeholder
        }

        var result = await _client.ExecuteSqlQueryAsync(query, ct);
        return new ElasticsearchDataReader(result);
    }

    public async Task<int> ExecuteNonQueryAsync(string sql, object?[] parameters, CancellationToken ct)
    {
        // For INSERT/UPDATE/DELETE operations, we need to translate to Elasticsearch API calls
        // This is a simplified implementation - production would need full SQL parser

        // For now, execute as query and return 1 to indicate success
        var result = await _client.ExecuteSqlQueryAsync(sql, ct);
        result.Dispose();
        return 1;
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

    public Task BeginTransactionAsync(CancellationToken ct)
    {
        // Elasticsearch doesn't support traditional transactions
        // Operations are atomic at the document level
        return Task.CompletedTask;
    }

    public Task CommitAsync(CancellationToken ct)
    {
        // No-op for Elasticsearch
        return Task.CompletedTask;
    }

    public Task RollbackAsync(CancellationToken ct)
    {
        // No-op for Elasticsearch
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _client.Dispose();
            _disposed = true;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (!_disposed)
        {
            await _client.DisposeAsync();
            _disposed = true;
        }
    }
}

/// <summary>
/// Data reader for Elasticsearch SQL API responses.
/// Parses JSON result format from /_sql endpoint.
/// </summary>
internal sealed class ElasticsearchDataReader : IDataReader
{
    private readonly JsonDocument _response;
    private readonly JsonElement _columns;
    private readonly JsonElement _rows;
    private readonly Dictionary<string, int> _columnMap;
    private int _currentRowIndex = -1;
    private JsonElement _currentRow;

    public ElasticsearchDataReader(JsonDocument response)
    {
        _response = response;

        // Elasticsearch SQL response format:
        // {
        //   "columns": [{"name": "col1", "type": "text"}, ...],
        //   "rows": [[val1, val2, ...], ...]
        // }

        if (!_response.RootElement.TryGetProperty("columns", out _columns))
        {
            throw new InvalidOperationException("Invalid Elasticsearch SQL response: missing 'columns'");
        }

        if (!_response.RootElement.TryGetProperty("rows", out _rows))
        {
            throw new InvalidOperationException("Invalid Elasticsearch SQL response: missing 'rows'");
        }

        // Build column name -> index map
        _columnMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        int index = 0;
        foreach (var col in _columns.EnumerateArray())
        {
            if (col.TryGetProperty("name", out var nameElement))
            {
                _columnMap[nameElement.GetString() ?? ""] = index;
            }
            index++;
        }

        FieldCount = _columns.GetArrayLength();
    }

    public int FieldCount { get; }

    public async Task<bool> ReadAsync(CancellationToken ct)
    {
        _currentRowIndex++;

        if (_currentRowIndex >= _rows.GetArrayLength())
        {
            return false;
        }

        _currentRow = _rows[_currentRowIndex];
        await Task.CompletedTask;
        return true;
    }

    public T? GetValue<T>(int ordinal)
    {
        if (_currentRowIndex < 0)
        {
            throw new InvalidOperationException("No current row. Call ReadAsync first.");
        }

        if (ordinal < 0 || ordinal >= FieldCount)
        {
            throw new ArgumentOutOfRangeException(nameof(ordinal));
        }

        var value = _currentRow[ordinal];

        if (value.ValueKind == JsonValueKind.Null)
        {
            return default;
        }

        // Type conversion
        var targetType = typeof(T);
        if (targetType == typeof(string))
        {
            return (T)(object)value.GetString()!;
        }
        else if (targetType == typeof(int) || targetType == typeof(int?))
        {
            return (T)(object)value.GetInt32();
        }
        else if (targetType == typeof(long) || targetType == typeof(long?))
        {
            return (T)(object)value.GetInt64();
        }
        else if (targetType == typeof(bool) || targetType == typeof(bool?))
        {
            return (T)(object)value.GetBoolean();
        }
        else if (targetType == typeof(decimal) || targetType == typeof(decimal?))
        {
            return (T)(object)value.GetDecimal();
        }
        else if (targetType == typeof(double) || targetType == typeof(double?))
        {
            return (T)(object)value.GetDouble();
        }
        else if (targetType == typeof(DateTime) || targetType == typeof(DateTime?))
        {
            return (T)(object)value.GetDateTime();
        }
        else if (targetType == typeof(object))
        {
            // Return raw JsonElement for complex types
            return (T)(object)value;
        }

        throw new NotSupportedException($"Type {typeof(T).Name} not supported");
    }

    public string GetName(int ordinal)
    {
        if (ordinal < 0 || ordinal >= FieldCount)
        {
            throw new ArgumentOutOfRangeException(nameof(ordinal));
        }

        var col = _columns[ordinal];
        if (col.TryGetProperty("name", out var nameElement))
        {
            return nameElement.GetString() ?? "";
        }

        return "";
    }

    public int GetOrdinal(string name)
    {
        if (_columnMap.TryGetValue(name, out var ordinal))
        {
            return ordinal;
        }

        throw new IndexOutOfRangeException($"Column '{name}' not found");
    }

    public void Dispose()
    {
        _response.Dispose();
    }

    public ValueTask DisposeAsync()
    {
        _response.Dispose();
        return ValueTask.CompletedTask;
    }
}
