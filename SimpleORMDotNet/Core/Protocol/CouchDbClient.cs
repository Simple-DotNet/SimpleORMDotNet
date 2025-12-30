using System.Diagnostics.CodeAnalysis;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace SimpleORMDotNet.Core.Protocol;

/// <summary>
/// CouchDB HTTP REST API client.
/// Provides simple document operations over HTTP.
/// Note: CouchDB is document-oriented and requires dynamic JSON serialization.
/// AOT warnings are acceptable here as CouchDB inherently works with dynamic documents.
/// </summary>
internal sealed class CouchDbClient : IDisposable, IAsyncDisposable
{
    private readonly HttpClient _http;
    private readonly string _baseUrl;
    private readonly string _database;

    public CouchDbClient(string host, int port, string database, string? username = null, string? password = null)
    {
        _baseUrl = $"http://{host}:{port}";
        _database = database;
        _http = new HttpClient { BaseAddress = new Uri(_baseUrl) };

        if (!string.IsNullOrEmpty(username) && !string.IsNullOrEmpty(password))
        {
            var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{username}:{password}"));
            _http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", credentials);
        }
    }

    public async Task<bool> DatabaseExistsAsync(CancellationToken ct = default)
    {
        var response = await _http.GetAsync($"/{_database}", ct);
        return response.IsSuccessStatusCode;
    }

    public async Task CreateDatabaseAsync(CancellationToken ct = default)
    {
        var response = await _http.PutAsync($"/{_database}", null, ct);
        response.EnsureSuccessStatusCode();
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "CouchDB is document-oriented and requires dynamic JSON")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "CouchDB is document-oriented and requires dynamic JSON")]
    public async Task<string> CreateDocumentAsync(object document, CancellationToken ct = default)
    {
        var json = JsonSerializer.Serialize(document);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        var response = await _http.PostAsync($"/{_database}", content, ct);
        response.EnsureSuccessStatusCode();

        var resultJson = await response.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(resultJson);
        return doc.RootElement.GetProperty("id").GetString() ?? "";
    }

    public async Task<JsonDocument?> GetDocumentAsync(string id, CancellationToken ct = default)
    {
        var response = await _http.GetAsync($"/{_database}/{id}", ct);
        if (!response.IsSuccessStatusCode) return null;

        var json = await response.Content.ReadAsStringAsync(ct);
        return JsonDocument.Parse(json);
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "CouchDB is document-oriented and requires dynamic JSON")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "CouchDB is document-oriented and requires dynamic JSON")]
    public async Task UpdateDocumentAsync(string id, string rev, object document, CancellationToken ct = default)
    {
        var json = JsonSerializer.Serialize(document);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        var response = await _http.PutAsync($"/{_database}/{id}?rev={rev}", content, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task DeleteDocumentAsync(string id, string rev, CancellationToken ct = default)
    {
        var response = await _http.DeleteAsync($"/{_database}/{id}?rev={rev}", ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task<JsonDocument> QueryViewAsync(string designDoc, string viewName, CancellationToken ct = default)
    {
        var response = await _http.GetAsync($"/{_database}/_design/{designDoc}/_view/{viewName}", ct);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(ct);
        return JsonDocument.Parse(json);
    }

    public void Dispose() => _http.Dispose();
    public ValueTask DisposeAsync()
    {
        _http.Dispose();
        return ValueTask.CompletedTask;
    }
}
