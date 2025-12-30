using System.Text.Json;
using System.Text.Json.Serialization;

namespace SimpleORMDotNet.Core.Protocol;

/// <summary>
/// Source-generated JSON context for CouchDB document serialization.
/// AOT-safe alternative to reflection-based JsonSerializer.
/// </summary>
[JsonSerializable(typeof(CouchDbDocument))]
[JsonSerializable(typeof(CouchDbResponse))]
[JsonSourceGenerationOptions(
    WriteIndented = false,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
internal partial class CouchDbJsonContext : JsonSerializerContext
{
}

/// <summary>
/// Generic CouchDB document wrapper.
/// </summary>
internal sealed class CouchDbDocument
{
    public string? Id { get; set; }
    public string? Rev { get; set; }
    public Dictionary<string, object?>? Data { get; set; }
}

/// <summary>
/// CouchDB operation response.
/// </summary>
internal sealed class CouchDbResponse
{
    public string? Id { get; set; }
    public string? Rev { get; set; }
    public bool Ok { get; set; }
}
