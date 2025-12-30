namespace SimpleORMDotNet.Tools;

internal static class ListMigrationsCommand
{
    public static Task<int> Execute(string[] args)
    {
        var migrationsDir = GetMigrationsDirectory(args);

        if (!Directory.Exists(migrationsDir))
        {
            Console.WriteLine($"Error: Migrations directory not found: {migrationsDir}");
            Console.WriteLine("Create your first migration with: sorm-migration add InitialCreate");
            return Task.FromResult(1);
        }

        var migrationFiles = Directory.GetFiles(migrationsDir, "*.cs")
            .Select(Path.GetFileName)
            .Where(name => name != null && IsMigrationFile(name))
            .OrderBy(name => name)
            .ToList();

        if (migrationFiles.Count == 0)
        {
            Console.WriteLine("No migrations found.");
            Console.WriteLine("Create your first migration with: sorm-migration add InitialCreate");
            return Task.FromResult(0);
        }

        Console.WriteLine($"Found {migrationFiles.Count} migration(s) in {migrationsDir}:");
        Console.WriteLine();

        foreach (var file in migrationFiles)
        {
            var parts = file!.Replace(".cs", "").Split('_', 2);
            if (parts.Length == 2)
            {
                Console.WriteLine($"  {parts[0]} - {parts[1]}");
            }
            else
            {
                Console.WriteLine($"  {file}");
            }
        }

        return Task.FromResult(0);
    }

    private static string GetMigrationsDirectory(string[] args)
    {
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "--migrations-dir" || args[i] == "-m")
            {
                return args[i + 1];
            }
        }
        return "Migrations";
    }

    private static bool IsMigrationFile(string fileName)
    {
        // Check if filename matches pattern: {timestamp}_{description}.cs
        // where timestamp is 14 digits (yyyyMMddHHmmss)
        var nameWithoutExtension = fileName.Replace(".cs", "");
        var parts = nameWithoutExtension.Split('_', 2);

        return parts.Length >= 2 &&
               parts[0].Length == 14 &&
               parts[0].All(char.IsDigit);
    }
}
