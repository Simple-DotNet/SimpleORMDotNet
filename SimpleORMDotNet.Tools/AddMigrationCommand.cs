using System.Text;

namespace SimpleORMDotNet.Tools;

internal static class AddMigrationCommand
{
    public static Task<int> Execute(string[] args)
    {
        if (args.Length < 2)
        {
            Console.WriteLine("Error: Migration name required");
            Console.WriteLine("Usage: sorm-migration add <MigrationName>");
            return Task.FromResult(1);
        }

        var migrationName = args[1];
        var outputDir = GetOutputDirectory(args);

        // Validate migration name
        if (!IsValidMigrationName(migrationName))
        {
            Console.WriteLine($"Error: Invalid migration name '{migrationName}'");
            Console.WriteLine("Migration name must be alphanumeric (PascalCase recommended)");
            return Task.FromResult(1);
        }

        // Generate timestamp
        var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        var fullName = $"{timestamp}_{migrationName}";
        var className = $"Migration_{fullName}";
        var fileName = $"{fullName}.cs";
        var filePath = Path.Combine(outputDir, fileName);

        // Create directory if needed
        Directory.CreateDirectory(outputDir);

        // Check if file already exists
        if (File.Exists(filePath))
        {
            Console.WriteLine($"Error: Migration file already exists: {filePath}");
            return Task.FromResult(1);
        }

        // Generate migration file
        var content = GenerateMigrationFile(className, fullName, migrationName);
        File.WriteAllText(filePath, content);

        Console.WriteLine($"Migration created successfully:");
        Console.WriteLine($"  File: {filePath}");
        Console.WriteLine($"  Class: {className}");
        Console.WriteLine($"  ID: {fullName}");
        Console.WriteLine();
        Console.WriteLine("Next steps:");
        Console.WriteLine("  1. Edit the migration file to define Up and Down operations");
        Console.WriteLine("  2. Build your project to register the migration");
        Console.WriteLine("  3. Apply with: sorm-migration apply --connection \"<connection-string>\"");

        return Task.FromResult(0);
    }

    private static string GetOutputDirectory(string[] args)
    {
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "--output" || args[i] == "-o")
            {
                return args[i + 1];
            }
        }
        return "Migrations";
    }

    private static bool IsValidMigrationName(string name)
    {
        return !string.IsNullOrWhiteSpace(name) &&
               name.All(c => char.IsLetterOrDigit(c) || c == '_');
    }

    private static string GenerateMigrationFile(string className, string id, string description)
    {
        var sb = new StringBuilder();
        sb.AppendLine("using SimpleORMDotNet.Core.Migrations;");
        sb.AppendLine("using System.Threading;");
        sb.AppendLine("using System.Threading.Tasks;");
        sb.AppendLine();
        sb.AppendLine("namespace Migrations;");
        sb.AppendLine();
        sb.AppendLine($"public sealed class {className} : Migration");
        sb.AppendLine("{");
        sb.AppendLine($"    public override string Id => \"{id}\";");
        sb.AppendLine();
        sb.AppendLine($"    public override string Description => \"{description}\";");
        sb.AppendLine();
        sb.AppendLine("    public override async Task UpAsync(CancellationToken ct = default)");
        sb.AppendLine("    {");
        sb.AppendLine("        // TODO: Implement migration forward");
        sb.AppendLine("        await ExecuteSqlAsync(\"-- Your SQL here\", ct);");
        sb.AppendLine("    }");
        sb.AppendLine();
        sb.AppendLine("    public override async Task DownAsync(CancellationToken ct = default)");
        sb.AppendLine("    {");
        sb.AppendLine("        // TODO: Implement migration rollback");
        sb.AppendLine("        await ExecuteSqlAsync(\"-- Your SQL here\", ct);");
        sb.AppendLine("    }");
        sb.AppendLine("}");
        return sb.ToString();
    }
}
