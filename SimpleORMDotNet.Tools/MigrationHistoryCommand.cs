namespace SimpleORMDotNet.Tools;

internal static class MigrationHistoryCommand
{
    public static async Task<int> Execute(string[] args)
    {
        var connectionString = GetConnectionString(args);
        if (connectionString == null)
        {
            Console.WriteLine("Error: --connection parameter required");
            Console.WriteLine("Usage: sorm-migration history --connection \"<connection-string>\"");
            return 1;
        }

        Console.WriteLine("Migration history:");
        Console.WriteLine();
        Console.WriteLine("Note: Direct history query requires application context.");
        Console.WriteLine("Please use your application to view migration history:");
        Console.WriteLine();
        Console.WriteLine("  var history = await db.Database.GetMigrationHistoryAsync();");
        Console.WriteLine("  foreach (var m in history)");
        Console.WriteLine("      Console.WriteLine($\"{m.Id} - {m.AppliedAt}\");");

        return 0;
    }

    private static string? GetConnectionString(string[] args)
    {
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "--connection" || args[i] == "-c")
            {
                return args[i + 1];
            }
        }
        return null;
    }
}
