using SimpleORMDotNet.Tools;

if (args.Length == 0)
{
    ShowHelp();
    return 1;
}

var command = args[0].ToLowerInvariant();

return command switch
{
    "add" => await AddMigrationCommand.Execute(args),
    "list" => await ListMigrationsCommand.Execute(args),
    "pending" => await PendingMigrationsCommand.Execute(args),
    "apply" => await ApplyMigrationsCommand.Execute(args),
    "revert" => await RevertMigrationCommand.Execute(args),
    "history" => await MigrationHistoryCommand.Execute(args),
    "help" or "--help" or "-h" => ShowHelp(),
    _ => ShowUnknownCommand(command)
};

static int ShowHelp()
{
    Console.WriteLine("SimpleORMDotNet Migration Tool");
    Console.WriteLine();
    Console.WriteLine("Usage: sorm-migration <command> [options]");
    Console.WriteLine();
    Console.WriteLine("Commands:");
    Console.WriteLine("  add <name>              Create a new migration file");
    Console.WriteLine("  list                    List all migration files in project");
    Console.WriteLine("  pending --connection    Show pending migrations");
    Console.WriteLine("  apply --connection      Apply all pending migrations");
    Console.WriteLine("  revert --connection     Revert last migration");
    Console.WriteLine("  history --connection    Show migration history");
    Console.WriteLine("  help                    Show this help message");
    Console.WriteLine();
    Console.WriteLine("Options:");
    Console.WriteLine("  --connection <string>   Database connection string");
    Console.WriteLine("  --output <path>         Output directory for new migration (default: Migrations/)");
    Console.WriteLine();
    Console.WriteLine("Examples:");
    Console.WriteLine("  sorm-migration add InitialCreate");
    Console.WriteLine("  sorm-migration list");
    Console.WriteLine("  sorm-migration pending --connection \"Data Source=app.db\"");
    Console.WriteLine("  sorm-migration apply --connection \"Data Source=app.db\"");
    return 0;
}

static int ShowUnknownCommand(string command)
{
    Console.WriteLine($"Error: Unknown command '{command}'");
    Console.WriteLine();
    Console.WriteLine("Run 'sorm-migration help' to see available commands.");
    return 1;
}
