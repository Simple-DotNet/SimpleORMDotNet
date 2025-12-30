using System.Text.Json;

namespace SimpleORMDotNet.Core.Migrations;

/// <summary>
/// Service that manages migration history stored in a JSON file.
/// </summary>
internal sealed class MigrationHistoryService
{
    private readonly string _filePath;
    private readonly JsonSerializerOptions _jsonOptions;

    /// <summary>
    /// Creates a new instance of <see cref="MigrationHistoryService"/>.
    /// </summary>
    /// <param name="filePath">Full path to the JSON history file.</param>
    public MigrationHistoryService(string filePath)
    {
        _filePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    /// <summary>
    /// Loads the migration history from the JSON file.
    /// If the file does not exist, returns a new empty history.
    /// </summary>
    public async Task<MigrationHistory> LoadAsync(CancellationToken ct = default)
    {
        if (!File.Exists(_filePath))
        {
            return new MigrationHistory();
        }

        await using var stream = File.OpenRead(_filePath);
        return await JsonSerializer.DeserializeAsync(stream, MigrationJsonContext.Default.MigrationHistory, ct)
               ?? new MigrationHistory();
    }

    /// <summary>
    /// Saves the migration history to the JSON file.
    /// </summary>
    public async Task SaveAsync(MigrationHistory history, CancellationToken ct = default)
    {
        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var stream = File.Create(_filePath);
        await JsonSerializer.SerializeAsync(stream, history, MigrationJsonContext.Default.MigrationHistory, ct);
    }

    /// <summary>
    /// Adds a migration to the history and saves the file.
    /// </summary>
    /// <param name="migration">The migration that was applied.</param>
    /// <param name="appliedBy">Optional identifier of who applied the migration.</param>
    /// <param name="checksum">Optional checksum of the migration.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task AddMigrationAsync(
        Migration migration,
        string? appliedBy = null,
        string? checksum = null,
        CancellationToken ct = default)
    {
        var history = await LoadAsync(ct);
        var appliedMigration = new AppliedMigration
        {
            Id = migration.Id,
            Description = migration.Description,
            AppliedAt = DateTimeOffset.UtcNow,
            AppliedBy = appliedBy,
            Checksum = checksum
        };

        history.AppliedMigrations.Add(appliedMigration);
        history.LastApplied = migration.Id;
        await SaveAsync(history, ct);
    }

    /// <summary>
    /// Returns the IDs of all applied migrations, in order of application.
    /// </summary>
    public async Task<IReadOnlyList<string>> GetAppliedMigrationIdsAsync(CancellationToken ct = default)
    {
        var history = await LoadAsync(ct);
        return history.AppliedMigrations.Select(m => m.Id).ToList();
    }

    /// <summary>
    /// Returns the last applied migration ID, or <c>null</c> if none have been applied.
    /// </summary>
    public async Task<string?> GetLastAppliedMigrationIdAsync(CancellationToken ct = default)
    {
        var history = await LoadAsync(ct);
        return history.LastApplied;
    }

    /// <summary>
    /// Removes the specified migration from the history (e.g., during a rollback).
    /// </summary>
    public async Task RemoveMigrationAsync(string migrationId, CancellationToken ct = default)
    {
        var history = await LoadAsync(ct);
        var removed = history.AppliedMigrations.RemoveAll(m => m.Id == migrationId);
        if (removed > 0)
        {
            // Update last applied if the removed migration was the last one
            if (history.LastApplied == migrationId)
            {
                history.LastApplied = history.AppliedMigrations.LastOrDefault()?.Id;
            }
            await SaveAsync(history, ct);
        }
    }
}