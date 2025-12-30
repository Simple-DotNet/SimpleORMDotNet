namespace SimpleORMDotNet.Tools;

internal static class ApplyMigrationsCommand
{
    public static async Task<int> Execute(string[] args)
    {
        var connectionString = GetConnectionString(args);
        if (connectionString == null)
        {
            Console.WriteLine("Error: --connection parameter required");
            Console.WriteLine("Usage: sorm-migration apply --connection \"<connection-string>\"");
            return 1;
        }

        Console.WriteLine("Applying migrations...");
        Console.WriteLine();
        Console.WriteLine("Note: Direct migration application requires application context.");
        Console.WriteLine("Please use your application to apply migrations:");
        Console.WriteLine();
        Console.WriteLine("  await db.Database.MigrateAsync();");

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
