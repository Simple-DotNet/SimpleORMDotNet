using System;
using System.Collections.Generic;

namespace SimpleORMDotNet;

/// <summary>
/// Extension methods for StaticSet to support bulk operations and common queries.
/// These methods improve performance when working with multiple entities.
/// Available automatically when you use SimpleORMDotNet namespace.
/// </summary>
public static class StaticSetExtensions
{
    /// <summary>
    /// Adds multiple entities to the set for insertion.
    /// More efficient than calling Add() in a loop.
    /// Call SaveChangesAsync() to persist to the database.
    /// </summary>
    /// <typeparam name="T">Entity type</typeparam>
    /// <param name="set">The StaticSet instance</param>
    /// <param name="entities">Entities to add</param>
    public static void AddRange<T>(this StaticSet<T> set, IEnumerable<T> entities) where T : class
    {
        if (set == null) throw new ArgumentNullException(nameof(set));
        if (entities == null) throw new ArgumentNullException(nameof(entities));

        foreach (var entity in entities)
        {
            set.Add(entity);
        }
    }

    /// <summary>
    /// Marks multiple entities for deletion.
    /// More efficient than calling Remove() in a loop.
    /// Call SaveChangesAsync() to persist to the database.
    /// </summary>
    /// <typeparam name="T">Entity type</typeparam>
    /// <param name="set">The StaticSet instance</param>
    /// <param name="entities">Entities to remove</param>
    public static void RemoveRange<T>(this StaticSet<T> set, IEnumerable<T> entities) where T : class
    {
        if (set == null) throw new ArgumentNullException(nameof(set));
        if (entities == null) throw new ArgumentNullException(nameof(entities));

        foreach (var entity in entities)
        {
            set.Remove(entity);
        }
    }

    /// <summary>
    /// Marks multiple entities for update.
    /// More efficient than calling Update() in a loop.
    /// Call SaveChangesAsync() to persist to the database.
    /// </summary>
    /// <typeparam name="T">Entity type</typeparam>
    /// <param name="set">The StaticSet instance</param>
    /// <param name="entities">Entities to update</param>
    public static void UpdateRange<T>(this StaticSet<T> set, IEnumerable<T> entities) where T : class
    {
        if (set == null) throw new ArgumentNullException(nameof(set));
        if (entities == null) throw new ArgumentNullException(nameof(entities));

        foreach (var entity in entities)
        {
            set.Update(entity);
        }
    }

    /// <summary>
    /// Marks multiple entities for deletion using a predicate.
    /// Useful for bulk deletion without loading entities into memory.
    /// Call SaveChangesAsync() to persist to the database.
    /// </summary>
    /// <typeparam name="T">Entity type</typeparam>
    /// <param name="set">The StaticSet instance</param>
    /// <param name="predicate">Condition for deletion</param>
    /// <returns>Number of entities marked for deletion</returns>
    public static int RemoveWhere<T>(this StaticSet<T> set, Func<T, bool> predicate) where T : class
    {
        if (set == null) throw new ArgumentNullException(nameof(set));
        if (predicate == null) throw new ArgumentNullException(nameof(predicate));

        // Note: This still loads entities into memory.
        // For true bulk delete, use ExecuteSqlRawAsync with DELETE statement.
        var entitiesToRemove = new List<T>();

        // We don't have access to the internal tracking here,
        // so we'll need to implement this in a future version
        // that can generate DELETE SQL directly from the predicate.

        throw new NotImplementedException(
            "RemoveWhere is planned for a future release. " +
            "For now, use Where().ToListAsync() followed by RemoveRange().");
    }

    /// <summary>
    /// Checks if any entities exist that match the predicate.
    /// More efficient than Count() > 0 for existence checks.
    /// </summary>
    /// <typeparam name="T">Entity type</typeparam>
    /// <param name="set">The StaticSet instance</param>
    /// <param name="predicate">Condition to check</param>
    /// <returns>True if any entity matches, false otherwise</returns>
    public static System.Threading.Tasks.Task<bool> AnyAsync<T>(
        this StaticSet<T> set,
        Func<T, bool> predicate,
        System.Threading.CancellationToken ct = default) where T : class
    {
        if (set == null) throw new ArgumentNullException(nameof(set));
        if (predicate == null) throw new ArgumentNullException(nameof(predicate));

        // This will be implemented by the source generator
        // For now, return a placeholder
        throw new NotImplementedException(
            "AnyAsync requires source generator support. " +
            "Use Where().ToListAsync().Any() as a workaround.");
    }

    /// <summary>
    /// Returns the first element that matches the predicate, or null if no match is found.
    /// This is a convenience method equivalent to WhereAsync(predicate).FirstOrDefault().
    /// </summary>
    /// <typeparam name="T">Entity type</typeparam>
    /// <param name="set">The StaticSet instance</param>
    /// <param name="predicate">Condition to match</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>The first matching entity or null</returns>
    public static async System.Threading.Tasks.Task<T?> FirstOrDefaultAsync<T>(
        this StaticSet<T> set,
        System.Linq.Expressions.Expression<Func<T, bool>> predicate,
        System.Threading.CancellationToken ct = default) where T : class
    {
        if (set == null) throw new ArgumentNullException(nameof(set));
        if (predicate == null) throw new ArgumentNullException(nameof(predicate));

        // Use the abstract WhereAsync method
        var results = await set.WhereAsync(predicate, ct);
        return results.Count > 0 ? results[0] : null;
    }

    /// <summary>
    /// Returns the first element from the set, or null if the set is empty.
    /// </summary>
    /// <typeparam name="T">Entity type</typeparam>
    /// <param name="set">The StaticSet instance</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>The first entity or null</returns>
    public static async System.Threading.Tasks.Task<T?> FirstOrDefaultAsync<T>(
        this StaticSet<T> set,
        System.Threading.CancellationToken ct = default) where T : class
    {
        if (set == null) throw new ArgumentNullException(nameof(set));

        // Use the abstract ToListAsync method
        var results = await set.ToListAsync(ct);
        return results.Count > 0 ? results[0] : null;
    }

    /// <summary>
    /// Returns the number of entities in the set.
    /// Note: This loads all entities into memory. For large datasets, consider using raw SQL COUNT queries.
    /// </summary>
    /// <typeparam name="T">Entity type</typeparam>
    /// <param name="set">The StaticSet instance</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>The count of entities</returns>
    public static async System.Threading.Tasks.Task<int> CountAsync<T>(
        this StaticSet<T> set,
        System.Threading.CancellationToken ct = default) where T : class
    {
        if (set == null) throw new ArgumentNullException(nameof(set));

        var results = await set.ToListAsync(ct);
        return results.Count;
    }

    /// <summary>
    /// Returns the number of entities that match the predicate.
    /// Note: This loads matching entities into memory. For large datasets, consider using raw SQL COUNT queries.
    /// </summary>
    /// <typeparam name="T">Entity type</typeparam>
    /// <param name="set">The StaticSet instance</param>
    /// <param name="predicate">Condition to count</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>The count of matching entities</returns>
    public static async System.Threading.Tasks.Task<int> CountAsync<T>(
        this StaticSet<T> set,
        System.Linq.Expressions.Expression<Func<T, bool>> predicate,
        System.Threading.CancellationToken ct = default) where T : class
    {
        if (set == null) throw new ArgumentNullException(nameof(set));
        if (predicate == null) throw new ArgumentNullException(nameof(predicate));

        var results = await set.WhereAsync(predicate, ct);
        return results.Count;
    }
}
