using System.Text.Json.Serialization;

namespace SimpleORMDotNet.Core.Migrations;

[JsonSerializable(typeof(MigrationHistory))]
[JsonSerializable(typeof(AppliedMigration))]
[JsonSerializable(typeof(List<AppliedMigration>))]
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    GenerationMode = JsonSourceGenerationMode.Metadata)]
internal partial class MigrationJsonContext : JsonSerializerContext
{
}
