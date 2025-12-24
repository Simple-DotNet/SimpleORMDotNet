using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using SimpleORMDotNet.Core;
using SimpleORMDotNet.Core.Protocol;

namespace SimpleORMDotNet.Core.Infrastructure;

/// <summary>
/// Provides a global registry for database providers, allowing external packages to register
/// custom implementations for specific database types.
/// </summary>
public static class DatabaseProviderRegistry
{
    private static readonly ConcurrentDictionary<DatabaseType, IDatabaseProvider> _providers = new();

    /// <summary>
    /// Registers a provider for a specific database type.
    /// If a provider already exists for that type, it will be replaced.
    /// </summary>
    /// <param name="type">The database type.</param>
    /// <param name="provider">The provider instance.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="provider"/> is null.</exception>
    public static void Register(DatabaseType type, IDatabaseProvider provider)
    {
        if (provider == null)
            throw new ArgumentNullException(nameof(provider));

        _providers[type] = provider;
    }

    /// <summary>
    /// Unregisters the provider for the specified database type, if any.
    /// </summary>
    /// <param name="type">The database type.</param>
    /// <returns><c>true</c> if a provider was removed; otherwise, <c>false</c>.</returns>
    public static bool Unregister(DatabaseType type)
    {
        return _providers.TryRemove(type, out _);
    }

    /// <summary>
    /// Retrieves the provider registered for the given database type.
    /// </summary>
    /// <param name="type">The database type.</param>
    /// <returns>The registered provider, or <c>null</c> if none is registered.</returns>
    public static IDatabaseProvider? GetProvider(DatabaseType type)
    {
        _providers.TryGetValue(type, out var provider);
        return provider;
    }

    /// <summary>
    /// Clears all registered providers (mainly for testing).
    /// </summary>
    public static void Clear()
    {
        _providers.Clear();
    }
}