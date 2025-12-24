using System.Reflection;

namespace SimpleORMDotNet.Core.Migrations;

/// <summary>
/// Discovers migration classes in one or more assemblies.
/// </summary>
internal sealed class MigrationScanner
{
    private readonly Assembly[] _assemblies;

    /// <summary>
    /// Creates a scanner that searches the entry assembly.
    /// </summary>
    public MigrationScanner() : this(new[] { Assembly.GetEntryAssembly()! })
    {
    }

    /// <summary>
    /// Creates a scanner that searches the specified assemblies.
    /// </summary>
    public MigrationScanner(params Assembly[] assemblies)
    {
        _assemblies = assemblies ?? throw new ArgumentNullException(nameof(assemblies));
    }

    /// <summary>
    /// Discovers all migration classes that inherit from <see cref="Migration"/>.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Migration instances, ordered by their ID.</returns>
    public async Task<IReadOnlyList<Migration>> DiscoverMigrationsAsync(CancellationToken ct = default)
    {
        var migrations = new List<Migration>();

        foreach (var assembly in _assemblies.Where(a => a != null))
        {
            var types = await GetMigrationTypesAsync(assembly, ct);
            foreach (var type in types)
            {
                if (Activator.CreateInstance(type) is Migration migration)
                {
                    migrations.Add(migration);
                }
            }
        }

        // Order by migration ID (assuming lexicographic ordering matches chronological order)
        return migrations.OrderBy(m => m.Id).ToList();
    }

    private static async Task<IEnumerable<Type>> GetMigrationTypesAsync(Assembly assembly, CancellationToken ct)
    {
        await Task.CompletedTask; // Keep async signature for future enhancements

        var migrationBase = typeof(Migration);
        var attributeType = typeof(SimpleORMDotNet.Attributes.MigrationAttribute);

        var types = assembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && migrationBase.IsAssignableFrom(t))
            .ToList();

        // If a type has the MigrationAttribute, we respect its ID; otherwise we infer from class name.
        return types;
    }

    /// <summary>
    /// Extracts the migration ID from a type, using the <see cref="MigrationAttribute"/> if present,
    /// otherwise falling back to the class name (stripping the "Migration" suffix).
    /// </summary>
    public static string GetMigrationId(Type migrationType)
    {
        var attr = migrationType.GetCustomAttribute<SimpleORMDotNet.Attributes.MigrationAttribute>();
        if (attr != null)
        {
            return attr.Id;
        }

        var typeName = migrationType.Name;
        if (typeName.EndsWith("Migration", StringComparison.OrdinalIgnoreCase))
        {
            typeName = typeName.Substring(0, typeName.Length - "Migration".Length);
        }
        return typeName;
    }

    /// <summary>
    /// Extracts the migration description from a type, using the <see cref="MigrationAttribute"/> if present,
    /// otherwise falling back to the class name.
    /// </summary>
    public static string GetMigrationDescription(Type migrationType)
    {
        var attr = migrationType.GetCustomAttribute<SimpleORMDotNet.Attributes.MigrationAttribute>();
        if (attr != null && !string.IsNullOrWhiteSpace(attr.Description))
        {
            return attr.Description;
        }

        return migrationType.Name;
    }
}