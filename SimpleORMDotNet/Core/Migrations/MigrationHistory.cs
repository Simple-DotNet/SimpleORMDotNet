using System.Text.Json.Serialization;

namespace SimpleORMDotNet.Core.Migrations;

/// <summary>
/// Represents a single applied migration entry in the history.
/// </summary>
public sealed class AppliedMigration
{
    /// <summary>
    /// Unique identifier of the migration (e.g., "20250101000000_InitialCreate").
    /// </summary>
    [JsonPropertyName("id")]
    public required string Id { get; set; }

    /// <summary>
    /// Globally unique identifier (GUID) of the migration instance, used for idempotency.
    /// </summary>
    [JsonPropertyName("guid")]
    public Guid Guid { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Human‑readable description of the migration.
    /// </summary>
    [JsonPropertyName("description")]
    public required string Description { get; set; }

    /// <summary>
    /// UTC timestamp when the migration was applied.
    /// </summary>
    [JsonPropertyName("appliedAt")]
    public required DateTimeOffset AppliedAt { get; set; }

    /// <summary>
    /// Checksum of the migration (e.g., SHA‑256 hash of the migration source code).
    /// </summary>
    [JsonPropertyName("checksum")]
    public string? Checksum { get; set; }

    /// <summary>
    /// Environment or user that applied the migration (optional).
    /// </summary>
    [JsonPropertyName("appliedBy")]
    public string? AppliedBy { get; set; }
}

/// <summary>
/// Migration history stored as a JSON file.
/// </summary>
public sealed class MigrationHistory
{
    /// <summary>
    /// Schema version of the history file.
    /// </summary>
    [JsonPropertyName("version")]
    public int Version { get; set; } = 1;

    /// <summary>
    /// List of applied migrations, in order of application.
    /// </summary>
    [JsonPropertyName("appliedMigrations")]
    public List<AppliedMigration> AppliedMigrations { get; set; } = new();

    /// <summary>
    /// ID of the last applied migration (for quick reference).
    /// </summary>
    [JsonPropertyName("lastApplied")]
    public string? LastApplied { get; set; }
}