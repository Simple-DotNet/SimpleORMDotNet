using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace SimpleORMDotNet.Core.Protocol;

/// <summary>
/// Native Elasticsearch HTTP REST client with SQL API support.
/// Supports Elasticsearch 6.3+ (SQL API requirement).
/// Zero external dependencies (uses HttpClient from BCL).
/// </summary>
internal sealed class ElasticsearchClient : IDisposable, IAsyncDisposable
{
    private readonly HttpClient _http;
    private readonly string _baseUrl;
    private readonly bool _ownsHttpClient;

    public ElasticsearchClient(string host, int port, string? username = null, string? password = null, HttpClient? httpClient = null)
    {
        _baseUrl = $"http://{host}:{port}";

        if (httpClient != null)
        {
            _http = httpClient;
            _ownsHttpClient = false;
        }
        else
        {
            _http = new HttpClient { BaseAddress = new Uri(_baseUrl) };
            _ownsHttpClient = true;
        }

        // Basic authentication if credentials provided
        if (!string.IsNullOrEmpty(username) && !string.IsNullOrEmpty(password))
        {
            var authBytes = Encoding.UTF8.GetBytes($"{username}:{password}");
            var authHeader = Convert.ToBase64String(authBytes);
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", authHeader);
        }

        _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    /// <summary>
    /// Checks if an index exists.
    /// </summary>
    public async Task<bool> IndexExistsAsync(string index, CancellationToken ct = default)
    {
        var response = await _http.SendAsync(new HttpRequestMessage(HttpMethod.Head, $"/{index}"), ct);
        return response.IsSuccessStatusCode;
    }

    /// <summary>
    /// Creates an index with optional mappings.
    /// </summary>
    public async Task<bool> CreateIndexAsync(string index, string? mappingsJson = null, CancellationToken ct = default)
    {
        var content = mappingsJson != null
            ? new StringContent(mappingsJson, Encoding.UTF8, "application/json")
            : null;

        var response = await _http.PutAsync($"/{index}", content, ct);
        return response.IsSuccessStatusCode;
    }

    /// <summary>
    /// Indexes a document with the specified ID.
    /// </summary>
    public async Task<JsonDocument> IndexDocumentAsync(string index, string id, string documentJson, CancellationToken ct = default)
    {
        var content = new StringContent(documentJson, Encoding.UTF8, "application/json");
        var response = await _http.PutAsync($"/{index}/_doc/{id}", content, ct);
        response.EnsureSuccessStatusCode();

        var responseJson = await response.Content.ReadAsStringAsync(ct);
        return JsonDocument.Parse(responseJson);
    }

    /// <summary>
    /// Gets a document by ID.
    /// </summary>
    public async Task<JsonDocument?> GetDocumentAsync(string index, string id, CancellationToken ct = default)
    {
        var response = await _http.GetAsync($"/{index}/_doc/{id}", ct);

        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var responseJson = await response.Content.ReadAsStringAsync(ct);
        return JsonDocument.Parse(responseJson);
    }

    /// <summary>
    /// Updates a document by ID.
    /// </summary>
    public async Task<JsonDocument> UpdateDocumentAsync(string index, string id, string documentJson, CancellationToken ct = default)
    {
        var updateRequest = $"{{\"doc\":{documentJson}}}";
        var content = new StringContent(updateRequest, Encoding.UTF8, "application/json");
        var response = await _http.PostAsync($"/{index}/_update/{id}", content, ct);
        response.EnsureSuccessStatusCode();

        var responseJson = await response.Content.ReadAsStringAsync(ct);
        return JsonDocument.Parse(responseJson);
    }

    /// <summary>
    /// Deletes a document by ID.
    /// </summary>
    public async Task<bool> DeleteDocumentAsync(string index, string id, CancellationToken ct = default)
    {
        var response = await _http.DeleteAsync($"/{index}/_doc/{id}", ct);
        return response.IsSuccessStatusCode;
    }

    /// <summary>
    /// Executes a SQL query using Elasticsearch SQL API (requires 6.3+).
    /// </summary>
    public async Task<JsonDocument> ExecuteSqlQueryAsync(string sqlQuery, CancellationToken ct = default)
    {
        var request = $"{{\"query\":\"{EscapeJson(sqlQuery)}\"}}";
        var content = new StringContent(request, Encoding.UTF8, "application/json");
        var response = await _http.PostAsync("/_sql?format=json", content, ct);
        response.EnsureSuccessStatusCode();

        var responseJson = await response.Content.ReadAsStringAsync(ct);
        return JsonDocument.Parse(responseJson);
    }

    /// <summary>
    /// Executes a Query DSL search.
    /// </summary>
    public async Task<JsonDocument> SearchAsync(string index, string queryDslJson, CancellationToken ct = default)
    {
        var content = new StringContent(queryDslJson, Encoding.UTF8, "application/json");
        var response = await _http.PostAsync($"/{index}/_search", content, ct);
        response.EnsureSuccessStatusCode();

        var responseJson = await response.Content.ReadAsStringAsync(ct);
        return JsonDocument.Parse(responseJson);
    }

    /// <summary>
    /// Refreshes an index to make recent changes visible for search.
    /// </summary>
    public async Task<bool> RefreshIndexAsync(string index, CancellationToken ct = default)
    {
        var response = await _http.PostAsync($"/{index}/_refresh", null, ct);
        return response.IsSuccessStatusCode;
    }

    /// <summary>
    /// Deletes an index.
    /// </summary>
    public async Task<bool> DeleteIndexAsync(string index, CancellationToken ct = default)
    {
        var response = await _http.DeleteAsync($"/{index}", ct);
        return response.IsSuccessStatusCode;
    }

    private static string EscapeJson(string value)
    {
        return value.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r");
    }

    public void Dispose()
    {
        if (_ownsHttpClient)
        {
            _http.Dispose();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_ownsHttpClient)
        {
            _http.Dispose();
        }
        await Task.CompletedTask;
    }
}
