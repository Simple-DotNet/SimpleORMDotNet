namespace SimpleORMDotNet.Tools;

internal static class RevertMigrationCommand
{
    public static async Task<int> Execute(string[] args)
    {
        var connectionString = GetConnectionString(args);
        if (connectionString == null)
        {
            Console.WriteLine("Error: --connection parameter required");
            Console.WriteLine("Usage: sorm-migration revert --connection \"<connection-string>\"");
            return 1;
        }

        Console.WriteLine("Reverting last migration...");
        Console.WriteLine();
        Console.WriteLine("Note: Direct migration revert requires application context.");
        Console.WriteLine("Please use your application to revert migrations:");
        Console.WriteLine();
        Console.WriteLine("  await db.Database.RevertLastMigrationAsync();");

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
